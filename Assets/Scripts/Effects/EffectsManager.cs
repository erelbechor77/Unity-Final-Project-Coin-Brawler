using UnityEngine;

// Visual feedback for the player: listens to game events and shows particles,
// floating numbers and camera shake. No gameplay script calls it directly.
public class EffectsManager : MonoBehaviour
{
    [SerializeField] private ParticleSpawner coinParticles;
    [SerializeField] private ParticleSpawner hitParticles;
    [SerializeField] private FloatingText floatingTextPrefab;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private CoinCombo coinCombo;
    [SerializeField] private Color comboTextColor = new Color(0.4f, 1f, 0.9f);

    [SerializeField] private Color coinTextColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color damageTextColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private float textHeightAboveCharacter = 3f;
    [SerializeField] private float shakeDuration = 0.25f;
    [SerializeField] private float shakeMagnitude = 0.25f;

    private void Awake()
    {
        if (coinParticles == null || hitParticles == null || floatingTextPrefab == null || cameraController == null)
        {
            Debug.LogError("EffectsManager: a particle spawner, the Floating Text prefab or the camera is not assigned.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        Coin.Collected += OnCoinCollected;
        Health.AnyDamageTaken += OnDamageTaken;
        if (coinCombo != null)
            coinCombo.ComboBonus += OnComboBonus;
    }

    private void OnDisable()
    {
        Coin.Collected -= OnCoinCollected;
        Health.AnyDamageTaken -= OnDamageTaken;
        if (coinCombo != null)
            coinCombo.ComboBonus -= OnComboBonus;
    }

    private void OnCoinCollected(Coin coin, int value)
    {
        Vector3 position = coin.transform.position;
        coinParticles.SpawnParticles(position);
        ShowText($"+{value}", position + Vector3.up * 0.5f, coinTextColor);
    }

    private void OnDamageTaken(Health health, int amount)
    {
        Vector3 position = health.transform.position + Vector3.up * textHeightAboveCharacter;
        hitParticles.SpawnParticles(position + Vector3.down * 1.2f);
        ShowText($"-{amount}", position, damageTextColor);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.PunchHit);

        // the screen shakes only when the player is the one who got hit
        if (health.CompareTag(Tags.Player))
            cameraController.Shake(shakeDuration, shakeMagnitude);
    }

    // "COMBO x3  +10" above the coin.
    private void OnComboBonus(int combo, int bonus, Vector3 position)
    {
        ShowText($"COMBO x{combo}  +{bonus}", position + Vector3.up * 1.3f, comboTextColor);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.Combo);
    }

    private void ShowText(string message, Vector3 position, Color color)
    {
        FloatingText text = Instantiate(floatingTextPrefab, position, Quaternion.identity);
        text.Setup(message, color);
    }
}
