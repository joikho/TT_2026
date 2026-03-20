using TMPro;
using UnityEngine;

/// <summary>
/// 역할:
/// - GameManager의 상태 이벤트를 받아 UI(TextMeshPro)를 갱신한다.
/// - 점수/레벨/총 라인/Next/Hold 표시를 담당한다.
/// - GameManager가 직접 UI를 다루지 않도록 중간 바인더 역할을 수행한다.
/// </summary>
public class TetrisUIBinder : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [Header("TMP Texts")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text linesText;
    [SerializeField] private TMP_Text nextText;
    [SerializeField] private TMP_Text holdText;

    [Header("Label Format")]
    [SerializeField] private string scoreFormat = "Score: {0}";
    [SerializeField] private string levelFormat = "Level: {0}";
    [SerializeField] private string linesFormat = "Lines: {0}";
    [SerializeField] private string nextFormat = "Next: {0}";
    [SerializeField] private string holdFormat = "Hold: {0}";
    [SerializeField] private string emptyHoldLabel = "-";

    private void OnEnable()
    {
        if (gameManager == null)
        {
            return;
        }

        gameManager.OnStateChanged += HandleStateChanged;
        HandleStateChanged(gameManager.GetCurrentState());
    }

    private void OnDisable()
    {
        if (gameManager == null)
        {
            return;
        }

        gameManager.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(TetrisGameState state)
    {
        if (scoreText != null)
        {
            scoreText.text = string.Format(scoreFormat, state.score);
        }

        if (levelText != null)
        {
            levelText.text = string.Format(levelFormat, state.level);
        }

        if (linesText != null)
        {
            linesText.text = string.Format(linesFormat, state.totalLines);
        }

        if (nextText != null)
        {
            nextText.text = string.Format(nextFormat, state.nextType);
        }

        if (holdText != null)
        {
            string holdValue = state.hasHold ? state.holdType.ToString() : emptyHoldLabel;
            holdText.text = string.Format(holdFormat, holdValue);
        }
    }
}
