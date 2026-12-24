using System.Collections;
using UnityEngine;

// The enemy's attack: waits for the cooldown, shows the "!" warning, punches, and repeats
// while the player is in range. The damage itself comes from the fist PunchHitbox,
// which the Punch animation turns on.
public class EnemyAttack : MonoBehaviour
{
    [SerializeField] private float timeBetweenAttacks = 2f;    // seconds between two attacks
    [SerializeField] private float warningTime = 0.7f;         // the "!" shows this long before the punch
    [SerializeField] private Animator animator;                // on the "Visual" child
    [SerializeField] private PunchHitbox punchHitbox;          // the fist (Visual / PunchHitbox)
    [SerializeField] private AttackWarning attackWarning;      // the "!" above the head

    private Collider2D punchHitboxCollider;
    private Coroutine attackCoroutine;   // the running AttackLoop, so it can be stopped
    private float attackCooldown;        // seconds left until the enemy may attack again
    private bool isWarning;              // true while the "!" is shown
    private bool isPunching;             // true while the Punch animation plays
    private int punchDamage;

    public int PunchDamage => punchDamage;

    private void Awake()
    {
        if (animator == null || punchHitbox == null)
        {
            Debug.LogError("EnemyAttack: Animator or Punch Hitbox is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        punchHitboxCollider = punchHitbox.GetComponent<Collider2D>();
        if (punchHitboxCollider == null)
            Debug.LogError("EnemyAttack: the Punch Hitbox has no Collider2D - the punch can't hit.", this);

        if (attackWarning == null)
            Debug.LogWarning("EnemyAttack: Attack Warning is not assigned - the enemy punches without a warning.", this);

        timeBetweenAttacks = UtilityFunctions.NotNegative(timeBetweenAttacks, "Time Between Attacks", this);
        warningTime = UtilityFunctions.NotNegative(warningTime, "Warning Time", this);
        attackCooldown = timeBetweenAttacks;   // the player gets a full cooldown to attack first
    }

    // Called once when the enemy is spawned (values from the difficulty settings).
    public void Configure(int punchDamage, float cooldown, float warning)
    {
        this.punchDamage = punchDamage;
        punchHitbox.SetDamage(punchDamage);
        timeBetweenAttacks = UtilityFunctions.NotNegative(cooldown, "Time Between Attacks", this);
        warningTime = UtilityFunctions.NotNegative(warning, "Warning Time", this);
        attackCooldown = timeBetweenAttacks;
    }

    // Counts the cooldown down (a timer with Time.deltaTime, as shown in class).
    private void Update()
    {
        if (attackCooldown > 0f)
            attackCooldown -= Time.deltaTime;
    }

    // True while a punch is playing.
    public bool IsPunching()
    {
        return isPunching;
    }

    // True from the "!" until the punch ends - the enemy finishes what it started.
    public bool IsCommitted()
    {
        return isWarning || isPunching;
    }

    // Starts the attack coroutine once (it keeps running while the player is in range).
    public void StartAttacking()
    {
        if (enabled && attackCoroutine == null)
            attackCoroutine = StartCoroutine(AttackLoop());
    }

    // Cancels the attack coroutine (player left the range, enemy got hurt or died, or game over).
    public void StopAttacking()
    {
        isPunching = false;
        isWarning = false;
        if (punchHitboxCollider != null)
            punchHitboxCollider.enabled = false;
        if (attackWarning != null)
            attackWarning.Hide();

        if (attackCoroutine == null)
            return;

        StopCoroutine(attackCoroutine);
        attackCoroutine = null;
    }

    // Waits the cooldown, warns, punches, and repeats.
    private IEnumerator AttackLoop()
    {
        while (true)
        {
            UtilityFunctions.PlayAnimation(animator, AnimationNames.IdleState);
            while (attackCooldown > 0f)
                yield return null;

            // wind-up: the "!" gives the player time to jump away or step back
            isWarning = true;
            if (attackWarning != null)
                yield return attackWarning.ShowWarning(warningTime);
            else
                yield return new WaitForSeconds(warningTime);
            isWarning = false;

            isPunching = true;
            UtilityFunctions.PlayAnimation(animator, AnimationNames.PunchState, true);
            yield return null;   // wait one frame so the animator enters the Punch state

            while (!UtilityFunctions.IsAnimationFinished(animator, AnimationNames.PunchState))
                yield return null;

            isPunching = false;
            if (punchHitboxCollider != null)
                punchHitboxCollider.enabled = false;
            attackCooldown = timeBetweenAttacks;
        }
    }
}
