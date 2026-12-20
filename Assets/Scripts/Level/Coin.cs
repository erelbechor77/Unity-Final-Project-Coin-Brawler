using UnityEngine;

// A coin: adds its value to the player's health when touched.
// It only raises the Collected event - the Player, ScoreTracker and EffectsManager react to it.
public class Coin : MonoBehaviour
{
    public delegate void CoinCollectedHandler(Coin coin, int value);

    public static event CoinCollectedHandler Collected;

    [SerializeField] private int value = 10;   // replaced by Initialize when the level is built

    private bool isCollected;

    public int Value => value;

    // Called by the LevelBuilder right after the coin is created.
    public void Initialize(int coinValue)
    {
        value = UtilityFunctions.NotNegative(coinValue, "Value", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected || !other.CompareTag(Tags.Player) || !GameManager.IsPlayable())
            return;

        isCollected = true;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.Coin);

        Collected?.Invoke(this, value);
        Destroy(gameObject);
    }
}
