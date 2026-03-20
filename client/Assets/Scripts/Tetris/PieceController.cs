using UnityEngine;

/// <summary>
/// 역할:
/// - 현재 떨어지는 테트로미노의 이동/회전/드롭/홀드 직전 상태를 관리한다.
/// - 보드 충돌 검사를 통해 유효한 동작만 반영한다.
/// </summary>
public class PieceController : MonoBehaviour
{
    [Header("Fall Settings")]
    [SerializeField] private float fallInterval = 1.0f;
    [SerializeField] private float softDropMultiplier = 0.08f;

    [Header("Horizontal Repeat (DAS/ARR 유사)")]
    [SerializeField] private float dasDelay = 0.16f;
    [SerializeField] private float arrInterval = 0.04f;

    [Header("Input")]
    [SerializeField] private KeyCode moveLeftKey = KeyCode.LeftArrow;
    [SerializeField] private KeyCode moveRightKey = KeyCode.RightArrow;
    [SerializeField] private KeyCode softDropKey = KeyCode.DownArrow;
    [SerializeField] private KeyCode hardDropKey = KeyCode.Space;
    [SerializeField] private KeyCode rotateCwKey = KeyCode.UpArrow;

    [Header("Rendering")]
    [SerializeField] private Transform activeBlockPrefab;
    [SerializeField] private Transform activeBlockRoot;

    private readonly Vector2Int[] workingCells = new Vector2Int[4];
    private readonly Transform[] blockViews = new Transform[4];
    private readonly Vector2Int[] rotateKickTests =
    {
        new Vector2Int(0, 0),
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),
        new Vector2Int(2, 0),
        new Vector2Int(-2, 0),
    };

    private BoardManager board;
    private TetrominoDefinition definition;
    private float fallTimer;
    private bool active;

    private int horizontalDirection;
    private float horizontalHoldTimer;
    private float horizontalRepeatTimer;

    public Vector2Int Position { get; private set; }
    public TetrominoType Type => definition.type;
    public Color PieceColor => definition.color;

    public void Initialize(BoardManager targetBoard, TetrominoType type, Vector2Int spawnPosition)
    {
        board = targetBoard;
        definition = TetrominoData.Get(type);
        Position = spawnPosition;
        fallTimer = 0f;
        active = true;

        horizontalDirection = 0;
        horizontalHoldTimer = 0f;
        horizontalRepeatTimer = 0f;

        CopyCells(definition.cells, workingCells);
        EnsureViewBlocks();
        ApplyViewColor();
        RefreshView();
    }

    public void SetFallInterval(float interval)
    {
        fallInterval = Mathf.Max(0.02f, interval);
    }

    public void SetSoftDropMultiplier(float multiplier)
    {
        softDropMultiplier = Mathf.Max(0.01f, multiplier);
    }

    public PieceTickResult Tick(float deltaTime)
    {
        if (!active)
        {
            return PieceTickResult.None;
        }

        HandleHorizontalInput(deltaTime);

        if (Input.GetKeyDown(rotateCwKey))
        {
            TryRotateCW();
        }

        if (Input.GetKeyDown(hardDropKey))
        {
            HardDrop(); // 하드 드롭 시 즉시 고정
            return PieceTickResult.Locked;
        }

        float interval = Input.GetKey(softDropKey) ? fallInterval * softDropMultiplier : fallInterval;
        fallTimer += deltaTime;

        if (fallTimer >= interval)
        {
            fallTimer = 0f;
            if (!TryMove(Vector2Int.down))
            {
                Lock();
                return PieceTickResult.Locked;
            }
        }

        RefreshView();
        return PieceTickResult.None;
    }

    public bool TryMove(Vector2Int delta)
    {
        Vector2Int next = Position + delta;
        if (!board.IsValidPosition(workingCells, next))
        {
            return false;
        }

        Position = next;
        return true;
    }

    public bool TryRotateCW()
    {
        if (definition.type == TetrominoType.O)
        {
            return true;
        }

        Vector2Int[] rotated = new Vector2Int[4];
        for (int i = 0; i < workingCells.Length; i++)
        {
            // (x, y) -> (y, -x)
            rotated[i] = new Vector2Int(workingCells[i].y, -workingCells[i].x);
        }

        for (int i = 0; i < rotateKickTests.Length; i++)
        {
            Vector2Int testPosition = Position + rotateKickTests[i];
            if (!board.IsValidPosition(rotated, testPosition))
            {
                continue;
            }

            CopyCells(rotated, workingCells);
            Position = testPosition;
            return true;
        }

        return false;
    }

    public void HardDrop()
    {
        Position = board.FindDropPosition(workingCells, Position);
        RefreshView();
        Lock();
    }

    public void Lock()
    {
        active = false;
        board.PlacePiece(workingCells, Position, definition.color);
        HideView();
    }

    public void Deactivate()
    {
        active = false;
        HideView();
    }

    private void HandleHorizontalInput(float deltaTime)
    {
        if (Input.GetKeyDown(moveLeftKey))
        {
            SetHorizontalDirection(-1);
            TryMove(Vector2Int.left);
        }

        if (Input.GetKeyDown(moveRightKey))
        {
            SetHorizontalDirection(1);
            TryMove(Vector2Int.right);
        }

        if (Input.GetKeyUp(moveLeftKey) && horizontalDirection == -1)
        {
            horizontalDirection = Input.GetKey(moveRightKey) ? 1 : 0;
            horizontalHoldTimer = 0f;
            horizontalRepeatTimer = 0f;
        }

        if (Input.GetKeyUp(moveRightKey) && horizontalDirection == 1)
        {
            horizontalDirection = Input.GetKey(moveLeftKey) ? -1 : 0;
            horizontalHoldTimer = 0f;
            horizontalRepeatTimer = 0f;
        }

        if (horizontalDirection == 0)
        {
            return;
        }

        bool stillHeld = horizontalDirection < 0 ? Input.GetKey(moveLeftKey) : Input.GetKey(moveRightKey);
        if (!stillHeld)
        {
            horizontalDirection = 0;
            return;
        }

        horizontalHoldTimer += deltaTime;
        if (horizontalHoldTimer < dasDelay)
        {
            return;
        }

        if (arrInterval <= 0f)
        {
            TryMove(new Vector2Int(horizontalDirection, 0));
            return;
        }

        horizontalRepeatTimer += deltaTime;
        while (horizontalRepeatTimer >= arrInterval)
        {
            horizontalRepeatTimer -= arrInterval;
            TryMove(new Vector2Int(horizontalDirection, 0));
        }
    }

    private void SetHorizontalDirection(int direction)
    {
        horizontalDirection = direction;
        horizontalHoldTimer = 0f;
        horizontalRepeatTimer = 0f;
    }

    private void EnsureViewBlocks()
    {
        for (int i = 0; i < blockViews.Length; i++)
        {
            if (blockViews[i] != null)
            {
                continue;
            }

            blockViews[i] = Instantiate(activeBlockPrefab, Vector3.zero, Quaternion.identity, activeBlockRoot);
        }
    }

    private void ApplyViewColor()
    {
        for (int i = 0; i < blockViews.Length; i++)
        {
            SpriteRenderer renderer = blockViews[i].GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = definition.color;
            }
        }
    }

    private void RefreshView()
    {
        for (int i = 0; i < blockViews.Length; i++)
        {
            Vector2Int boardCell = workingCells[i] + Position;
            blockViews[i].position = new Vector3(boardCell.x, boardCell.y, 0f);
            blockViews[i].gameObject.SetActive(true);
        }

        board.DrawGhost(workingCells, Position, definition.color);
    }

    private void HideView()
    {
        for (int i = 0; i < blockViews.Length; i++)
        {
            if (blockViews[i] != null)
            {
                blockViews[i].gameObject.SetActive(false);
            }
        }

        board.ClearGhost();
    }

    private static void CopyCells(Vector2Int[] from, Vector2Int[] to)
    {
        for (int i = 0; i < from.Length; i++)
        {
            to[i] = from[i];
        }
    }
}

public enum PieceTickResult
{
    None,
    Locked
}
