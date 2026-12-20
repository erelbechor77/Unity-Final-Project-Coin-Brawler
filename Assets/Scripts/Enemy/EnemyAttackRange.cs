using UnityEngine;

// Trigger collider around the enemy that tells it when the player is close enough to attack.
// It only detects the range - the damage comes from the fist collider (PunchHitbox).
public class EnemyAttackRange : MonoBehaviour
{
    [SerializeField] private Enemy enemy;

    private void Awake()
    {
        if (enemy == null)
        {
            Debug.LogError("EnemyAttackRange: Enemy is not assigned in the Inspector.", this);
            enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (enemy != null && other.CompareTag(Tags.Player))
            enemy.SetPlayerInRange(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (enemy != null && other.CompareTag(Tags.Player))
            enemy.SetPlayerInRange(false);
    }
}
