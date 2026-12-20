using UnityEngine;

// Shared health script for the player and the enemies.
// The player's health grows with every coin (Heal); an enemy gets its health when it is spawned (SetHealth).
// Other scripts listen to the events instead of checking the health every frame.
public class Health : MonoBehaviour
{
    public delegate void HealthChangedHandler(int current, int max);
    public delegate void DamageTakenHandler(Health health, int amount);

    // Raised on this object whenever the value changes (health bars, HUD).
    public event HealthChangedHandler HealthChanged;

    // Raised for ANY character that takes damage (floating numbers, camera shake).
    public static event DamageTakenHandler AnyDamageTaken;

    [SerializeField] private int maxHealth = 100;   // starting value until SetHealth is called

    private int currentHealth;

    private void Awake()
    {
        if (maxHealth <= 0)
        {
            Debug.LogWarning($"{name}: Max Health must be above 0. Using 1 instead.", this);
            maxHealth = 1;
        }

        currentHealth = maxHealth;
    }

    // Sets both the current and the max health (new enemy, or the player's starting health).
    public void SetHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        currentHealth = maxHealth;
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // Adds health (a coin). The bar's max grows with it, so a full bar means "the most I ever had".
    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead())
            return;

        currentHealth += amount;
        maxHealth = Mathf.Max(maxHealth, currentHealth);
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // Lowers the health by the given amount (never below 0).
    public void TakeDamage(int amount)
    {
        if (amount < 0)
        {
            Debug.LogWarning($"{name}: damage can't be negative ({amount}).", this);
            return;
        }

        if (amount == 0 || IsDead())
            return;

        int damageDone = Mathf.Min(amount, currentHealth);
        currentHealth -= damageDone;
        Debug.Log($"{name} health: {currentHealth}");

        HealthChanged?.Invoke(currentHealth, maxHealth);
        AnyDamageTaken?.Invoke(this, damageDone);
    }

    // True when the health reached 0.
    public bool IsDead()
    {
        return currentHealth <= 0;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }
}
