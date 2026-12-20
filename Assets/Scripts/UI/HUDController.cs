using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The in-game HUD: health, coins, enemy counter, timer (Hard), and the Pause / Menu buttons
// in the top-right corner. It only listens to events and shows the values.
public class HUDController : MonoBehaviour
{
    [Header("Sources")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private ScoreTracker scoreTracker;
    [SerializeField] private FightController fightController;
    [SerializeField] private GameTimer gameTimer;

    [Header("Texts")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Image healthFill;              // big health bar (Filled image)
    [SerializeField] private Color healthHighColor = new Color(0.3f, 0.9f, 0.35f);
    [SerializeField] private Color healthLowColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private GameObject timerGroup;          // hidden on Easy / Medium

    [Header("Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button menuButton;

    [SerializeField] private Color timerNormalColor = Color.white;
    [SerializeField] private Color timerWarningColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private float timerWarningSeconds = 60f;   // the timer turns red in the last minute

    private void Awake()
    {
        bool sourcesOk = playerHealth != null && scoreTracker != null && fightController != null && gameTimer != null;
        bool textsOk = healthText != null && healthFill != null && coinsText != null && stageText != null && timerText != null &&
                       difficultyText != null && timerGroup != null;

        if (!sourcesOk || !textsOk || pauseButton == null || menuButton == null)
        {
            Debug.LogError("HUDController: a source, text or button is not assigned in the Inspector.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (!enabled)
            return;

        playerHealth.HealthChanged += OnHealthChanged;
        scoreTracker.StatsChanged += OnStatsChanged;
        fightController.FightStarted += OnFightStarted;
        fightController.FightWon += OnFightWon;
        gameTimer.TimeChanged += OnTimeChanged;
        pauseButton.onClick.AddListener(OnPauseClicked);
        menuButton.onClick.AddListener(OnMenuClicked);
    }

    private void OnDisable()
    {
        if (playerHealth == null || scoreTracker == null || fightController == null || gameTimer == null)
            return;

        playerHealth.HealthChanged -= OnHealthChanged;
        scoreTracker.StatsChanged -= OnStatsChanged;
        fightController.FightStarted -= OnFightStarted;
        fightController.FightWon -= OnFightWon;
        gameTimer.TimeChanged -= OnTimeChanged;
        pauseButton.onClick.RemoveListener(OnPauseClicked);
        menuButton.onClick.RemoveListener(OnMenuClicked);
    }

    // Runs after the LevelBuilder set the starting values (LevelBuilder runs first).
    private void Start()
    {
        DifficultySettings difficulty = GameManager.Instance != null ? GameManager.Instance.Difficulty : null;
        difficultyText.text = difficulty != null ? difficulty.DisplayName : "";
        timerGroup.SetActive(difficulty != null && difficulty.HasTimeLimit);

        OnHealthChanged(playerHealth.GetCurrentHealth(), playerHealth.GetMaxHealth());
        OnStatsChanged();
        ShowStage(fightController.StagesCleared, fightController.TotalStages);
    }

    // Shows "current / max" and fills the bar (green when full, red when low).
    private void OnHealthChanged(int current, int max)
    {
        healthText.text = $"{current} / {max}";
        float percent = max > 0 ? (float)current / max : 0f;
        healthFill.fillAmount = percent;
        healthFill.color = Color.Lerp(healthLowColor, healthHighColor, percent);
    }

    private void OnStatsChanged()
    {
        coinsText.text = scoreTracker.CoinsCollected.ToString();
    }

    private void OnFightStarted(int stageNumber, int totalStages)
    {
        stageText.text = $"Enemy {stageNumber} / {totalStages}";
    }

    private void OnFightWon(int stagesCleared, int totalStages)
    {
        ShowStage(stagesCleared, totalStages);
    }

    private void ShowStage(int cleared, int total)
    {
        stageText.text = $"Defeated {cleared} / {total}";
    }

    private void OnTimeChanged(float secondsLeft)
    {
        timerText.text = UtilityFunctions.FormatTime(secondsLeft);
        timerText.color = secondsLeft <= timerWarningSeconds ? timerWarningColor : timerNormalColor;
    }

    private void OnPauseClicked()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.TogglePause();
    }

    private void OnMenuClicked()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.GoToMainMenu();
    }
}
