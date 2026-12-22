using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The end screen (win or lose): the result, the reason, the run's statistics and the best score.
// It fades in a moment after the game ends, so the last animation can be seen.
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text reasonText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private ScoreTracker scoreTracker;
    [SerializeField] private FightController fightController;
    [SerializeField] private float showDelay = 1.2f;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private Color winColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color loseColor = new Color(1f, 0.3f, 0.3f);

    private void Awake()
    {
        bool uiOk = panel != null && titleText != null && reasonText != null && statsText != null;
        if (!uiOk || playAgainButton == null || mainMenuButton == null || scoreTracker == null || fightController == null)
        {
            Debug.LogError("ResultScreen: a UI element, Score Tracker or Fight Controller is not assigned.", this);
            enabled = false;
            return;
        }

        panel.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (!enabled || GameManager.Instance == null)
            return;

        GameManager.Instance.GameStateChanged += OnGameStateChanged;
        playAgainButton.onClick.AddListener(GameManager.Instance.RestartLevel);
        mainMenuButton.onClick.AddListener(GameManager.Instance.GoToMainMenu);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.GameStateChanged -= OnGameStateChanged;
    }

    private void OnGameStateChanged(GameState state)
    {
        if (state == GameState.Won || state == GameState.Lost)
            StartCoroutine(ShowAfterDelay(state == GameState.Won));
    }

    private IEnumerator ShowAfterDelay(bool won)
    {
        yield return new WaitForSeconds(showDelay);

        FillTexts(won);
        panel.alpha = 0f;
        panel.gameObject.SetActive(true);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            panel.alpha = elapsed / fadeDuration;
            yield return null;
        }

        panel.alpha = 1f;
    }

    private void FillTexts(bool won)
    {
        DifficultySettings difficulty = GameManager.Instance.Difficulty;

        titleText.text = won ? "VICTORY!" : "GAME OVER";
        titleText.color = won ? winColor : loseColor;
        reasonText.text = won ? "All enemies are knocked out!" : GetLoseReasonText(GameManager.Instance.LastLoseReason);

        string stats =
            $"Difficulty: {difficulty.DisplayName}\n" +
            $"Enemies defeated: {fightController.StagesCleared} / {fightController.TotalStages}\n" +
            $"Coins collected: {scoreTracker.CoinsCollected}  (+{scoreTracker.HealthCollected} health)\n" +
            $"Time: {UtilityFunctions.FormatTime(scoreTracker.ElapsedTime)}";

        if (won)
        {
            stats += $"\nHealth left (score): {scoreTracker.GetFinalScore()}";
            stats += scoreTracker.IsNewRecord ? "\n<color=#FFD633>NEW RECORD!</color>" :
                $"\nBest: {SaveData.GetBestScore(difficulty.SaveKey)}";
        }

        statsText.text = stats;
    }

    private static string GetLoseReasonText(LoseReason reason)
    {
        switch (reason)
        {
            case LoseReason.Defeated: return "You were knocked out.";
            case LoseReason.CaughtByWall: return "The spiked wall caught you.";
            case LoseReason.HitObstacle: return "You hit a spiked stick.";
            case LoseReason.TimeUp: return "Time is up!";
            default: return "";
        }
    }
}
