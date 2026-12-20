using UnityEngine;

// The spiked wall that chases the player while collecting coins.
// It stops during fights (the arena gate blocks the way back) and is placed behind the player again
// after each fight. It never falls too far behind, so it is always a threat. Touching it = game over.
public class ChasingWall : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float startDelay = 3f;    // seconds before the wall starts moving (start / after a fight)

    private float waitTimeLeft;

    private Rigidbody2D rb;
    private float speed = 2.5f;
    private float startDistance = 14f;
    private float maxDistance = 22f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null || player == null)
        {
            Debug.LogError("ChasingWall: Rigidbody2D or Player is missing.", this);
            enabled = false;
        }
    }

    // Called by the LevelBuilder with the values of the chosen difficulty.
    public void Configure(float wallSpeed, float wallStartDistance, float wallMaxDistance)
    {
        speed = UtilityFunctions.NotNegative(wallSpeed, "Wall Speed", this);
        startDistance = wallStartDistance;
        maxDistance = Mathf.Max(wallStartDistance, wallMaxDistance);
        PlaceBehindPlayer();
    }

    // Puts the wall back at its start distance behind the player (start of the level / after a fight).
    public void PlaceBehindPlayer()
    {
        if (!enabled)
            return;

        Vector2 position = new Vector2(player.position.x - startDistance, rb.position.y);
        rb.position = position;
        transform.position = position;
        waitTimeLeft = startDelay;   // give the player a moment before the chase starts again
    }

    // The wall moves only while the player is running (not in a fight, not paused, not over).
    private void FixedUpdate()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Running)
            return;

        if (waitTimeLeft > 0f)
        {
            waitTimeLeft -= Time.fixedDeltaTime;
            return;
        }

        float newX = rb.position.x + speed * Time.fixedDeltaTime;
        newX = Mathf.Max(newX, player.position.x - maxDistance);   // catch up when far behind
        rb.MovePosition(new Vector2(newX, rb.position.y));
    }

    // Distance from the wall's front to the player (used by the HUD warning).
    public float GetDistanceToPlayer()
    {
        return player.position.x - transform.position.x;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(Tags.Player) || GameManager.Instance == null)
            return;

        GameManager.Instance.Lose(LoseReason.CaughtByWall);
    }
}
