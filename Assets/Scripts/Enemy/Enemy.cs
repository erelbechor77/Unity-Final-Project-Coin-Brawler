using System.Collections;
using UnityEngine;

// Enemy: chases the player inside its arena, attacks while the player is in range (EnemyAttack),
// gets hurt, dies and stays on the ground, then blinks and disappears.
// Its health and punch damage are set by the FightController when it is spawned (Initialize).
// The Weak / Normal / Strong / Boss types are Prefab Variants of Enemy_Base.
public class Enemy : MonoBehaviour
{
    public delegate void EnemyDefeatedHandler(Enemy enemy);

    // Raised when any enemy is knocked out (FightController, ScoreTracker).
    public static event EnemyDefeatedHandler Defeated;

    [SerializeField] private string displayName = "Star Boy";  // shown in the fight panel
    [SerializeField] private float moveSpeed = 2.5f;          // chasing speed (replaced by Initialize)

    [SerializeField] private EnemyAttack attack;              // the attack (on this GameObject)
    [SerializeField] private Animator animator;               // on the "Visual" child
    [SerializeField] private SpriteRenderer spriteRenderer;   // on the "Visual" child
    [SerializeField] private GameObject healthBarObject;      // hidden when the enemy dies
    [SerializeField] private DamageFlash damageFlash;         // short flash when hit

    // After dying: stay on the ground, then blink and disappear
    [SerializeField] private float timeOnGroundBeforeBlink = 0.8f;
    [SerializeField] private float blinkDuration = 1f;
    [SerializeField] private float blinkInterval = 0.1f;

    private Rigidbody2D rb;
    private Health health;
    private Transform playerTransform;

    private bool isPlayerInRange;        // set by EnemyAttackRange
    private bool isHurt;                 // true while the Hurt animation plays - no attacking
    private bool isCasting;              // the Boss's special attack (BossSpecialAttack)
    private bool hurtStartedThisFrame;   // the animator switches to Hurt only on the next frame
    private Vector2 moveDirection = Vector2.zero;   // read in Update, applied in FixedUpdate

    public Health Health => health;
    public bool IsHurt => isHurt;
    public string DisplayName => displayName;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();

        ValidateReferences();
        ValidateValues();
    }

    private void Start()
    {
        FindPlayer();
    }

    // Called by the FightController right after the enemy is spawned.
    public void Initialize(int maxHealth, int punchDamage, float attackCooldown, float warningTime, float speed)
    {
        if (!enabled)
            return;

        health.SetHealth(maxHealth);
        attack.Configure(punchDamage, attackCooldown, warningTime);
        moveSpeed = UtilityFunctions.NotNegative(speed, "Move Speed", this);
    }

    // Null checks on the references.
    private void ValidateReferences()
    {
        if (rb == null || health == null || attack == null || animator == null || spriteRenderer == null)
        {
            Debug.LogError("Enemy: Rigidbody2D, Health, Enemy Attack, Animator or Sprite Renderer is missing.", this);
            enabled = false;
            return;
        }

        if (healthBarObject == null || damageFlash == null)
            Debug.LogWarning("Enemy: Health Bar Object or Damage Flash is not assigned in the Inspector.", this);
    }

    // Range checks on the values from the Inspector.
    private void ValidateValues()
    {
        moveSpeed = UtilityFunctions.NotNegative(moveSpeed, "Move Speed", this);
        timeOnGroundBeforeBlink = UtilityFunctions.NotNegative(timeOnGroundBeforeBlink, "Time On Ground Before Blink", this);
        blinkDuration = UtilityFunctions.NotNegative(blinkDuration, "Blink Duration", this);

        if (blinkInterval <= 0f)
        {
            Debug.LogWarning("Enemy: Blink Interval must be above 0. Using 0.1.", this);
            blinkInterval = 0.1f;
        }
    }

    // The enemy is spawned from a prefab, so it finds the player by tag once.
    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag(Tags.Player);
        if (playerObject == null)
        {
            Debug.LogError("Enemy: no GameObject with the Player tag in the scene.", this);
            enabled = false;
            return;
        }

        playerTransform = playerObject.transform;
    }

    // Decides what the enemy does this frame:
    // nothing (dead / paused / game over), wait (hurt / attacking), attack (player in range) or chase.
    private void Update()
    {
        moveDirection = Vector2.zero;

        if (health.IsDead() || playerTransform == null || !GameManager.IsPlayable())
        {
            if (GameManager.IsGameOver() && !health.IsDead())
                StandIdle();
            return;
        }

        if (isHurt)
        {
            UpdateHurt();
            return;
        }

        if (isCasting)
            return;

        if (attack.IsCommitted())
            return;

        if (isPlayerInRange)
        {
            FacePlayer();
            attack.StartAttacking();
        }
        else
        {
            attack.StopAttacking();
            ChasePlayer();
        }
    }

    private void FixedUpdate()
    {
        if (moveDirection != Vector2.zero)
            rb.MovePosition(rb.position + Time.fixedDeltaTime * moveSpeed * moveDirection);
    }

    // Called by BossSpecialAttack: the enemy stands still while it casts.
    public void SetCasting(bool casting)
    {
        isCasting = casting;
    }

    // Called by EnemyAttackRange (OnTriggerEnter2D / OnTriggerExit2D).
    public void SetPlayerInRange(bool inRange)
    {
        isPlayerInRange = inRange;
    }

    // Called by the player's PunchHitbox.
    // While the enemy is winding up or punching it does not flinch (it takes the damage but keeps
    // attacking) - so the player must step back when the "!" appears instead of just spamming punches.
    public void TakeHit(int damage)
    {
        if (!enabled || health.IsDead() || !GameManager.IsPlayable())
            return;

        health.TakeDamage(damage);

        if (damageFlash != null)
            damageFlash.Flash();

        if (health.IsDead())
        {
            Die();
            return;
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.EnemyHurt);

        if (attack.IsCommitted())
            return;

        attack.StopAttacking();
        isHurt = true;
        hurtStartedThisFrame = true;
        UtilityFunctions.PlayAnimation(animator, AnimationNames.HurtState, true);
    }

    // Moves toward the player on the X axis with the Walk animation.
    private void ChasePlayer()
    {
        moveDirection = new Vector2(GetDirectionToPlayer(), 0f);

        FacePlayer();
        UtilityFunctions.PlayAnimation(animator, AnimationNames.WalkState);
    }

    private void StandIdle()
    {
        if (attack.IsPunching())
            return;   // let a punch that already started finish

        attack.StopAttacking();
        UtilityFunctions.PlayAnimation(animator, AnimationNames.IdleState);
    }

    // -1 when the player is on the left, 1 when on the right.
    private float GetDirectionToPlayer()
    {
        return Mathf.Sign(playerTransform.position.x - transform.position.x);
    }

    // Turns the enemy (and its fist hitbox) toward the player.
    private void FacePlayer()
    {
        UtilityFunctions.FaceDirection(transform, GetDirectionToPlayer());
    }

    // The enemy stays hurt until the Hurt animation ends.
    private void UpdateHurt()
    {
        if (hurtStartedThisFrame)
        {
            hurtStartedThisFrame = false;
            return;
        }

        if (UtilityFunctions.IsAnimationFinished(animator, AnimationNames.HurtState))
            isHurt = false;
    }

    // Plays the Die animation (falls and stays on the ground) and reports it.
    private void Die()
    {
        isHurt = false;
        moveDirection = Vector2.zero;
        attack.StopAttacking();

        if (healthBarObject != null)
            healthBarObject.SetActive(false);

        UtilityFunctions.PlayAnimation(animator, AnimationNames.DieState, true);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.EnemyDie);

        Defeated?.Invoke(this);
        StartCoroutine(BlinkAndDisappear());
    }

    // After the die animation: stay on the ground for a moment, blink and disappear.
    private IEnumerator BlinkAndDisappear()
    {
        // wait until the animator is really in the Die state, then until the animation ends
        yield return null;
        yield return null;

        while (!UtilityFunctions.IsAnimationFinished(animator, AnimationNames.DieState))
            yield return null;

        yield return new WaitForSeconds(timeOnGroundBeforeBlink);

        float elapsed = 0f;
        while (elapsed < blinkDuration)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        Destroy(gameObject);
    }
}
