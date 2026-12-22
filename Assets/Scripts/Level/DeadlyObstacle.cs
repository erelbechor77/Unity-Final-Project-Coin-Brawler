using UnityEngine;

// A spiked stick: touching it knocks the player out at once (game over).
// It is a trigger, so the player passes only by jumping cleanly over it.
public class DeadlyObstacle : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(Tags.Player) || !GameManager.IsPlayable())
            return;

        Player player = other.GetComponent<Player>();
        if (player == null)
        {
            Debug.LogWarning($"DeadlyObstacle: {other.name} is tagged Player but has no Player script.", this);
            return;
        }

        player.Defeat(LoseReason.HitObstacle);
    }
}
