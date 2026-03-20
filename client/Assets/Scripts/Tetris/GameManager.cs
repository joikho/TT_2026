using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 역할:
/// - 게임의 전체 흐름(시작/스폰/홀드/라인 삭제/게임오버)을 제어한다.
/// - 7-bag 랜덤 큐를 관리하고 PieceController/BoardManager를 연결한다.
/// - 점수/레벨/라인 통계를 관리하고 상태 변경 이벤트를 발행한다.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoardManager boardManager;
    [SerializeField] private PieceController pieceController;

    [Header("Gameplay")]
    [SerializeField] private KeyCode holdKey = KeyCode.C;
    [SerializeField] private float lineClearDelay = 0.08f;

    [Header("Level/Fall Speed")]
    [SerializeField] private int linesPerLevel = 10;
    [SerializeField] private float baseFallInterval = 1.0f;
    [SerializeField] private float minFallInterval = 0.05f;
    [SerializeField] private float levelSpeedMultiplier = 0.88f;
    [SerializeField] private float softDropMultiplier = 0.08f;

    [Header("Scoring")]
    [SerializeField] private int singleLineScore = 100;
    [SerializeField] private int doubleLineScore = 300;
    [SerializeField] private int tripleLineScore = 500;
    [SerializeField] private int tetrisLineScore = 800;

    [Header("Debug")]
    [SerializeField] private bool autoStartOnAwake = true;

    private readonly Queue<TetrominoType> bagQueue = new Queue<TetrominoType>();
    private PieceController currentPiece;
    private bool isGameOver;
    private bool isResolvingLock;

    private bool hasHold;
    private TetrominoType heldType;
    private bool holdUsedThisTurn;

    private int score;
    private int totalClearedLines;
    private int currentLevel = 1;

    public event Action<TetrisGameState> OnStateChanged;

    public int Score => score;
    public int TotalClearedLines => totalClearedLines;
    public int CurrentLevel => currentLevel;

    private void Awake()
    {
        currentPiece = pieceController;
    }

    private void Start()
    {
        if (autoStartOnAwake)
        {
            StartGame();
        }
    }

    private void Update()
    {
        if (isGameOver || currentPiece == null || isResolvingLock)
        {
            return;
        }

        if (Input.GetKeyDown(holdKey))
        {
            TryHold();
        }

        PieceTickResult tickResult = currentPiece.Tick(Time.deltaTime);
        if (tickResult == PieceTickResult.Locked)
        {
            StartCoroutine(OnPieceLockedRoutine());
        }
    }

    public void StartGame()
    {
        isGameOver = false;
        isResolvingLock = false;
        hasHold = false;
        holdUsedThisTurn = false;
        bagQueue.Clear();

        score = 0;
        totalClearedLines = 0;
        currentLevel = 1;

        boardManager.ResetBoard();
        SpawnNextPiece();
        NotifyStateChanged();
    }

    public TetrisGameState GetCurrentState()
    {
        TetrominoType next = PeekNextFromBag();
        return new TetrisGameState(
            score,
            currentLevel,
            totalClearedLines,
            next,
            hasHold,
            heldType
        );
    }

    private IEnumerator OnPieceLockedRoutine()
    {
        isResolvingLock = true;

        int cleared = boardManager.ClearLines();
        if (cleared > 0)
        {
            totalClearedLines += cleared;
            score += GetLineClearScore(cleared, currentLevel);
            currentLevel = Mathf.Max(1, totalClearedLines / linesPerLevel + 1);
            yield return new WaitForSeconds(lineClearDelay);
        }

        holdUsedThisTurn = false;
        SpawnNextPiece();
        isResolvingLock = false;
        NotifyStateChanged();
    }

    private void SpawnNextPiece()
    {
        TetrominoType nextType = PopFromBag();
        SpawnPiece(nextType);
    }

    private void SpawnPiece(TetrominoType type)
    {
        Vector2Int spawn = boardManager.SpawnPosition;
        TetrominoDefinition definition = TetrominoData.Get(type);

        if (!boardManager.IsValidPosition(definition.cells, spawn))
        {
            SetGameOver();
            return;
        }

        currentPiece.Initialize(boardManager, type, spawn);
        currentPiece.SetFallInterval(GetFallIntervalForLevel(currentLevel));
        currentPiece.SetSoftDropMultiplier(softDropMultiplier);
        NotifyStateChanged();
    }

    private void TryHold()
    {
        if (holdUsedThisTurn || isGameOver)
        {
            return;
        }

        TetrominoType currentType = currentPiece.Type;
        currentPiece.Deactivate();

        if (!hasHold)
        {
            heldType = currentType;
            hasHold = true;
            SpawnNextPiece();
        }
        else
        {
            TetrominoType swap = heldType;
            heldType = currentType;
            SpawnPiece(swap);
        }

        holdUsedThisTurn = true;
        NotifyStateChanged();
    }

    private TetrominoType PopFromBag()
    {
        if (bagQueue.Count == 0)
        {
            RefillBag();
        }

        return bagQueue.Dequeue();
    }

    private TetrominoType PeekNextFromBag()
    {
        if (bagQueue.Count == 0)
        {
            RefillBag();
        }

        return bagQueue.Peek();
    }

    private void RefillBag()
    {
        List<TetrominoType> bag = new List<TetrominoType>
        {
            TetrominoType.I,
            TetrominoType.O,
            TetrominoType.T,
            TetrominoType.S,
            TetrominoType.Z,
            TetrominoType.J,
            TetrominoType.L
        };

        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (bag[i], bag[j]) = (bag[j], bag[i]);
        }

        for (int i = 0; i < bag.Count; i++)
        {
            bagQueue.Enqueue(bag[i]);
        }
    }

    private int GetLineClearScore(int clearedLines, int level)
    {
        int baseScore = clearedLines switch
        {
            1 => singleLineScore,
            2 => doubleLineScore,
            3 => tripleLineScore,
            4 => tetrisLineScore,
            _ => 0
        };

        return baseScore * Mathf.Max(1, level);
    }

    private float GetFallIntervalForLevel(int level)
    {
        float interval = baseFallInterval * Mathf.Pow(levelSpeedMultiplier, level - 1);
        return Mathf.Max(minFallInterval, interval);
    }

    private void SetGameOver()
    {
        isGameOver = true;
        boardManager.ClearGhost();
        NotifyStateChanged();
        Debug.Log($"Game Over (Level: {currentLevel}, Cleared: {totalClearedLines}, Score: {score})");
    }

    private void NotifyStateChanged()
    {
        OnStateChanged?.Invoke(GetCurrentState());
    }
}

[Serializable]
public struct TetrisGameState
{
    public int score;
    public int level;
    public int totalLines;
    public TetrominoType nextType;
    public bool hasHold;
    public TetrominoType holdType;

    public TetrisGameState(int score, int level, int totalLines, TetrominoType nextType, bool hasHold, TetrominoType holdType)
    {
        this.score = score;
        this.level = level;
        this.totalLines = totalLines;
        this.nextType = nextType;
        this.hasHold = hasHold;
        this.holdType = holdType;
    }
}
