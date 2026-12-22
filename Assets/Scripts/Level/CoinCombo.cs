using UnityEngine;

// Coin combo: coins collected quickly one after another give bonus health.
// 2nd coin in a row +25%, 3rd +50% ... up to +100% (x2). Stopping for too long resets the combo.
public class CoinCombo : MonoBehaviour
{
    public delegate void ComboHandler(int combo, int bonus, Vector3 position);

    public event ComboHandler ComboBonus;

    [SerializeField] private Health playerHealth;
    [SerializeField] private float comboWindow = 1.6f;       // seconds allowed between two coins
    [SerializeField] private float bonusPerStep = 0.25f;     // +25% of the coin's value per combo step
    [SerializeField] private int maxComboSteps = 4;          // up to +100%

    private int combo;
    private float lastCoinTime = -100f;

    public int Combo => combo;

    private void Awake()
    {
        if (playerHealth == null)
        {
            Debug.LogError("CoinCombo: Player Health is not assigned in the Inspector.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        Coin.Collected += OnCoinCollected;
    }

    private void OnDisable()
    {
        Coin.Collected -= OnCoinCollected;
    }

    private void OnCoinCollected(Coin coin, int value)
    {
        DifficultySettings difficulty = GameManager.Instance != null ? GameManager.Instance.Difficulty : null;
        if (difficulty != null && !difficulty.CoinComboEnabled)
            return;   // no combo on Easy

        combo = Time.time - lastCoinTime <= comboWindow ? combo + 1 : 1;
        lastCoinTime = Time.time;

        int steps = Mathf.Min(combo - 1, maxComboSteps);
        if (steps <= 0)
            return;

        int bonus = Mathf.RoundToInt(value * bonusPerStep * steps);
        playerHealth.Heal(bonus);
        ComboBonus?.Invoke(combo, bonus, coin.transform.position);
    }
}
