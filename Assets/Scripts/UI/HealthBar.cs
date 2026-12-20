using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Health bar above a character's head (World Space Canvas).
// The Fill image is a "Filled" image (fillAmount 1 = full health), and the text shows "current / max".
// It listens to the Health's HealthChanged event instead of checking every frame.
// With Color By Health on (the player's bar), the fill turns from green to yellow to red.
public class HealthBar : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text valueText;

    [SerializeField] private bool colorByHealth;                       // change the fill color with the health
    [SerializeField] private Color highHealthColor = Color.green;
    [SerializeField] private Color mediumHealthColor = Color.yellow;
    [SerializeField] private Color lowHealthColor = Color.red;
    [SerializeField] private float mediumHealthPercent = 0.5f;         // at or below this part of the health: medium color
    [SerializeField] private float lowHealthPercent = 0.25f;           // at or below this part of the health: low color

    private void Awake()
    {
        if (health == null || fillImage == null || valueText == null)
        {
            Debug.LogError("HealthBar: Health, Fill Image or Value Text is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        // range check: the percents must be between 0 and 1
        mediumHealthPercent = Mathf.Clamp01(mediumHealthPercent);
        lowHealthPercent = Mathf.Clamp01(lowHealthPercent);

        if (lowHealthPercent > mediumHealthPercent)
            Debug.LogWarning("HealthBar: Low Health Percent should not be above Medium Health Percent.", this);
    }

    private void OnEnable()
    {
        if (health != null)
            health.HealthChanged += UpdateBar;
    }

    private void OnDisable()
    {
        if (health != null)
            health.HealthChanged -= UpdateBar;
    }

    private void Start()
    {
        UpdateBar(health.GetCurrentHealth(), health.GetMaxHealth());
    }

    private void LateUpdate()
    {
        KeepFacingForward();
    }

    private void UpdateBar(int current, int max)
    {
        if (max <= 0)
            return;

        float percent = (float)current / max;
        fillImage.fillAmount = percent;
        valueText.text = $"{current} / {max}";

        if (colorByHealth)
            fillImage.color = GetHealthColor(percent);
    }

    // Green while healthy, yellow from the medium threshold, red from the low threshold.
    private Color GetHealthColor(float percent)
    {
        if (percent <= lowHealthPercent)
            return lowHealthColor;

        if (percent <= mediumHealthPercent)
            return mediumHealthColor;

        return highHealthColor;
    }

    // The character flips its scale to turn around; flip the bar back so it never shows mirrored.
    private void KeepFacingForward()
    {
        if (transform.parent != null)
            UtilityFunctions.FaceDirection(transform, transform.parent.lossyScale.x);
    }
}
