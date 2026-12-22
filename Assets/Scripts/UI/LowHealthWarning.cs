using UnityEngine;

// When the player can take only one more hit in a fight: a red pulse on the screen edges
// and a heartbeat sound.
public class LowHealthWarning : MonoBehaviour
{
    [SerializeField] private Health playerHealth;
    [SerializeField] private FightController fightController;
    [SerializeField] private CanvasGroup redEdges;           // red frame image
    [SerializeField] private float heartbeatInterval = 0.9f;

    private float nextBeatTime;

    private void Awake()
    {
        if (playerHealth == null || fightController == null || redEdges == null)
        {
            Debug.LogError("LowHealthWarning: a reference is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        redEdges.alpha = 0f;
    }

    private void Update()
    {
        if (!IsInDanger())
        {
            redEdges.alpha = 0f;
            return;
        }

        redEdges.alpha = 0.35f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
        if (Time.time >= nextBeatTime)
        {
            nextBeatTime = Time.time + heartbeatInterval;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(SoundEffect.Heartbeat);
        }
    }

    // In a fight, alive, and the next enemy punch would knock the player out.
    private bool IsInDanger()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Fighting || playerHealth.IsDead())
            return false;

        return playerHealth.GetCurrentHealth() <= fightController.CurrentEnemyPunchDamage;
    }
}
