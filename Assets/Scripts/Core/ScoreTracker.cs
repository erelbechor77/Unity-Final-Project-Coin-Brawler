using UnityEngine;

// Counts the run's statistics (coins, health collected, enemies defeated, time).
// It only listens to events - coins and enemies don't know it exists.
public class ScoreTracker : MonoBehaviour
{
    public delegate void StatsChangedHandler();

    public event StatsChangedHandler StatsChanged;

    [SerializeField] private Health playerHealth;

    public int CoinsCollected { get; private set; }
    public int HealthCollected { get; private set; }
    public int EnemiesDefeated { get; private set; }
    public float ElapsedTime { get; private set; }
    public bool IsNewRecord { get; private set; }

    private void Awake()
    {
        if (playerHealth == null)
        {
            Debug.LogError("ScoreTracker: Player Health is not assigned in the Inspector.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        Coin.Collected += OnCoinCollected;
        Enemy.Defeated += OnEnemyDefeated;
    }

    private void OnDisable()
    {
        Coin.Collected -= OnCoinCollected;
        Enemy.Defeated -= OnEnemyDefeated;
    }

    // The GameManager is created in its own Awake, so we subscribe in Start (after every Awake).
    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.GameStateChanged += OnGameStateChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.GameStateChanged -= OnGameStateChanged;
    }

    private void Update()
    {
        if (GameManager.IsPlayable())
            ElapsedTime += Time.deltaTime;
    }

    // Final score = health left when the last enemy falls.
    public int GetFinalScore()
    {
        return playerHealth != null ? playerHealth.GetCurrentHealth() : 0;
    }

    private void OnCoinCollected(Coin coin, int value)
    {
        CoinsCollected++;
        HealthCollected += value;
        StatsChanged?.Invoke();
    }

    private void OnEnemyDefeated(Enemy enemy)
    {
        EnemiesDefeated++;
        StatsChanged?.Invoke();
    }

    // Saves a new record when the player wins.
    private void OnGameStateChanged(GameState state)
    {
        if (state != GameState.Won || GameManager.Instance.Difficulty == null)
            return;

        IsNewRecord = SaveData.TrySaveBestScore(GameManager.Instance.Difficulty.SaveKey, GetFinalScore());
    }
}
