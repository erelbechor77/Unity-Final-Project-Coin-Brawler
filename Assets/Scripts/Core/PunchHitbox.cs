using UnityEngine;

// Punch hitbox used by both characters: a trigger collider in front of the fist.
// The Punch animation turns the collider on only during the hit frames, so a hit counts
// only when the fist really reaches the target - and only once per punch.
// The damage is set at the start of every fight (it depends on the player's health).
public class PunchHitbox : MonoBehaviour
{
    [SerializeField] private int damage = 10;    // damage of one punch (replaced by SetDamage)
    [SerializeField] private bool hitsPlayer;    // off = hurts enemies, on = hurts the player

    private Collider2D hitboxCollider;
    private bool hasHit;   // true after this punch already hit, until the collider turns off again

    private void Awake()
    {
        hitboxCollider = GetComponent<Collider2D>();
        if (hitboxCollider == null)
        {
            Debug.LogError("PunchHitbox: Collider2D is missing.", this);
            enabled = false;
            return;
        }

        damage = UtilityFunctions.NotNegative(damage, "Damage", this);
    }

    // Called when a fight starts.
    public void SetDamage(int newDamage)
    {
        damage = UtilityFunctions.NotNegative(newDamage, "Damage", this);
    }

    // The collider turns off between punches - then the next punch may hit again.
    private void LateUpdate()
    {
        if (!hitboxCollider.enabled)
            hasHit = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!enabled || hasHit || GameManager.IsGameOver())
            return;

        if (hitsPlayer)
            hasHit = TryHitPlayer(other);
        else
            hasHit = TryHitEnemy(other);
    }

    // Hurts the player if the fist touched the player's body (tag Player).
    private bool TryHitPlayer(Collider2D other)
    {
        if (!other.CompareTag(Tags.Player))
            return false;

        Player player = other.GetComponent<Player>();
        if (player == null)
        {
            Debug.LogWarning($"PunchHitbox: {other.name} is tagged Player but has no Player script.", this);
            return false;
        }

        player.TakeHit(damage);
        return true;
    }

    // Hurts the enemy if the fist touched the enemy's body (tag Enemy).
    private bool TryHitEnemy(Collider2D other)
    {
        if (!other.CompareTag(Tags.Enemy))
            return false;

        Enemy enemy = other.GetComponent<Enemy>();
        if (enemy == null)
        {
            Debug.LogWarning($"PunchHitbox: {other.name} is tagged Enemy but has no Enemy script.", this);
            return false;
        }

        enemy.TakeHit(damage);
        return true;
    }
}
