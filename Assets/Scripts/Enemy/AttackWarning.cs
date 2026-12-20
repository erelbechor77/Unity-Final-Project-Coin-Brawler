using System.Collections;
using UnityEngine;

// The "!" above the enemy's head that appears right before it punches.
// It pulses (grows and shrinks) during the warning and plays a short beep.
public class AttackWarning : MonoBehaviour
{
    [SerializeField] private GameObject warningIcon;      // child object with the "!" sprite
    [SerializeField] private float pulseSpeed = 18f;      // pulses per second (radians)
    [SerializeField] private float pulseAmount = 0.25f;   // how much it grows

    private Vector3 iconStartScale;

    private void Awake()
    {
        if (warningIcon == null)
        {
            Debug.LogError("AttackWarning: Warning Icon is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        iconStartScale = warningIcon.transform.localScale;
        warningIcon.SetActive(false);
    }

    // Shows the "!" for the given time. EnemyAttack waits for it with "yield return".
    public IEnumerator ShowWarning(float duration)
    {
        if (!enabled)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        warningIcon.SetActive(true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.Warning);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float pulse = 1f + Mathf.Abs(Mathf.Sin(elapsed * pulseSpeed)) * pulseAmount;
            warningIcon.transform.localScale = iconStartScale * pulse;
            elapsed += Time.deltaTime;
            yield return null;
        }

        Hide();
    }

    public void Hide()
    {
        if (warningIcon == null)
            return;

        warningIcon.transform.localScale = iconStartScale;
        warningIcon.SetActive(false);
    }
}
