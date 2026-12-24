using UnityEngine;
using UnityEngine.InputSystem;

// Player: A / D walk, W jump, S duck, left mouse button punch.
// Collects coins (each coin adds health) and fights the enemies in the arenas.
// The ground check is a physics query (Raycast filtered by the Ground layer), as shown in class.
public class Player : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 5f;               // walking speed (units per second)
    [SerializeField] private float duckSpeedFactor = 0.8f;   // a bit slower while ducking
    [SerializeField] private float jumpVelocity = 12f;       // upward speed at the start of a jump
    [SerializeField] private float coyoteTime = 0.1f;        // can still jump this long after leaving the ground
    [SerializeField] private float jumpBufferTime = 0.15f;   // W pressed a moment before landing still jumps

    [Header("Ground check (Physics Query)")]
    [SerializeField] private LayerMask groundLayer;          // ground + obstacles
    [SerializeField] private float groundCheckDistance = 0.15f;

    [Header("Ducking")]
    [SerializeField] private float duckHeight = 1.3f;        // body collider height while ducking

    [Header("Getting hurt")]
    [SerializeField] private float hurtDuration = 0.35f;     // no control for this long after a hit
    [SerializeField] private Vector2 knockback = new Vector2(4f, 3f);

    [Header("References")]
    [SerializeField] private Animator animator;              // on the "Visual" child
    [SerializeField] private PunchHitbox punchHitbox;        // the fist (Visual / PunchHitbox)
    [SerializeField] private DamageFlash damageFlash;        // short flash when hit

    private Rigidbody2D rb;
    private BoxCollider2D bodyCollider;
    private Health health;
    private Collider2D punchHitboxCollider;

    private Vector2 standSize;          // the body collider when standing (from the prefab)
    private Vector2 standOffset;
    private ContactFilter2D groundFilter;
    private readonly RaycastHit2D[] castResults = new RaycastHit2D[4];

    private float moveInput;            // -1 / 0 / 1 from A and D
    private bool isGrounded;
    private float lastGroundedTime;
    private float lastJumpPressedTime = -1f;
    private bool isDucking;
    private bool isPunching;
    private bool punchStartedThisFrame;  // the animator enters Punch only on the next frame
    private float hurtTimeLeft;
    private bool isDead;

    public Health Health => health;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        health = GetComponent<Health>();

        ValidateReferences();
        if (!enabled)
            return;

        standSize = bodyCollider.size;
        standOffset = bodyCollider.offset;
        duckHeight = Mathf.Clamp(duckHeight, 0.3f, standSize.y);

        // Contact filter for the Collider Cast (stand-up check), using the Ground layer mask
        groundFilter = new ContactFilter2D();
        groundFilter.SetLayerMask(groundLayer);
        groundFilter.useLayerMask = true;
    }

    private void OnEnable()
    {
        Coin.Collected += OnCoinCollected;
    }

    private void OnDisable()
    {
        Coin.Collected -= OnCoinCollected;
    }

    // Null checks on the references and range checks on the values.
    private void ValidateReferences()
    {
        if (rb == null || bodyCollider == null || health == null || animator == null || punchHitbox == null)
        {
            Debug.LogError("Player: Rigidbody2D, BoxCollider2D, Health, Animator or Punch Hitbox is missing.", this);
            enabled = false;
            return;
        }

        punchHitboxCollider = punchHitbox.GetComponent<Collider2D>();
        if (punchHitboxCollider == null)
            Debug.LogError("Player: the Punch Hitbox has no Collider2D - the punch can't hit.", this);

        if (damageFlash == null)
            Debug.LogWarning("Player: Damage Flash is not assigned in the Inspector.", this);

        if (groundLayer.value == 0)
            Debug.LogWarning("Player: Ground Layer is empty - the player will never be grounded.", this);

        speed = UtilityFunctions.NotNegative(speed, "Speed", this);
        jumpVelocity = UtilityFunctions.NotNegative(jumpVelocity, "Jump Velocity", this);
        hurtDuration = UtilityFunctions.NotNegative(hurtDuration, "Hurt Duration", this);
    }

    // Input is read in Update, the velocity is applied in FixedUpdate (physics).
    private void Update()
    {
        moveInput = 0f;
        if (isDead || !GameManager.IsPlayable())
        {
            if (GameManager.IsGameOver() && !isDead)
                UtilityFunctions.PlayAnimation(animator, AnimationNames.IdleState);
            return;
        }

        isGrounded = CheckGround();
        if (isGrounded)
            lastGroundedTime = Time.time;

        if (hurtTimeLeft > 0f)
        {
            hurtTimeLeft -= Time.deltaTime;
            return;
        }

        if (isPunching)
        {
            UpdatePunch();
            return;
        }

        ReadMovementInput();
        UpdateDucking();
        if (HandleJumpAndPunch())
            return;   // a punch started - it plays its own animation

        UtilityFunctions.FaceDirection(transform, moveInput);
        UpdateAnimation();
    }

    // Jump (W, also when pressed a moment before landing) or punch (left mouse). Returns true when a punch started.
    private bool HandleJumpAndPunch()
    {
        if (IsJumpPressed())
            lastJumpPressedTime = Time.time;

        if (Time.time - lastJumpPressedTime <= jumpBufferTime)
        {
            TryJump();
            return false;
        }

        if (IsPunchPressed() && isGrounded && !isDucking)
        {
            StartPunch();
            return true;
        }

        return false;
    }

    private void FixedUpdate()
    {
        if (isDead || hurtTimeLeft > 0f)
            return;

        float currentSpeed = isDucking ? speed * duckSpeedFactor : speed;
        if (isPunching || !GameManager.IsPlayable())
            currentSpeed = 0f;

        rb.linearVelocity = new Vector2(moveInput * currentSpeed, rb.linearVelocity.y);
    }

    // ---------- Called by other scripts ----------

    // Called by the enemy's PunchHitbox when its fist lands.
    public void TakeHit(int damage)
    {
        if (!enabled || isDead || health.IsDead() || !GameManager.IsPlayable())
            return;

        health.TakeDamage(damage);

        if (damageFlash != null)
            damageFlash.Flash();

        CancelPunch();

        if (health.IsDead())
        {
            Die();
            return;
        }

        PlaySound(SoundEffect.PlayerHurt);
        hurtTimeLeft = hurtDuration;
        // knocked back, away from the direction the player faces
        rb.linearVelocity = new Vector2(-Mathf.Sign(transform.localScale.x) * knockback.x, knockback.y);
        UtilityFunctions.PlayAnimation(animator, AnimationNames.HurtState, true);
    }

    // Set by the FightController at the start of each fight.
    public void SetPunchDamage(int damage)
    {
        punchHitbox.SetDamage(damage);
    }

    // Every coin adds its value to the health (the Coin raises the event, the player reacts).
    private void OnCoinCollected(Coin coin, int value)
    {
        if (!isDead)
            health.Heal(value);
    }

    // ---------- Input (new Input System, as in class) ----------

    private void ReadMovementInput()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.dKey.isPressed)
            moveInput += 1f;
        if (Keyboard.current.aKey.isPressed)
            moveInput -= 1f;
    }

    private bool IsJumpPressed()
    {
        return Keyboard.current != null && Keyboard.current.wKey.wasPressedThisFrame;
    }

    private bool IsDuckHeld()
    {
        return Keyboard.current != null && Keyboard.current.sKey.isPressed;
    }

    private bool IsPunchPressed()
    {
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }

    // ---------- Jump / duck ----------

    // Jumps when on the ground (or just left it - coyote time).
    private void TryJump()
    {
        bool canJump = isGrounded || Time.time - lastGroundedTime <= coyoteTime;
        if (!canJump || isDucking)
            return;

        lastGroundedTime = -1f;   // no double jump from the coyote time
        lastJumpPressedTime = -1f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
        PlaySound(SoundEffect.Jump);
    }

    // Holding S on the ground makes the body collider short; releasing it stands up only if there is room.
    private void UpdateDucking()
    {
        bool wantsToDuck = IsDuckHeld() && isGrounded;

        if (wantsToDuck && !isDucking)
            SetDucking(true);
        else if (!wantsToDuck && isDucking && HasRoomToStand())
            SetDucking(false);
    }

    private void SetDucking(bool duck)
    {
        isDucking = duck;
        if (duck)
        {
            bodyCollider.size = new Vector2(standSize.x, duckHeight);
            bodyCollider.offset = new Vector2(standOffset.x, duckHeight / 2f);
        }
        else
        {
            bodyCollider.size = standSize;
            bodyCollider.offset = standOffset;
        }
    }

    // Collider Cast (Physics Query): moves the short body up and checks if it would hit the Ground layer.
    private bool HasRoomToStand()
    {
        float distance = standSize.y - duckHeight;
        int hitCount = bodyCollider.Cast(Vector2.up, groundFilter, castResults, distance);
        return hitCount == 0;
    }

    // Raycast down from both sides of the feet, filtered by the Ground layer.
    private bool CheckGround()
    {
        if (rb.linearVelocity.y > 0.1f)
            return false;   // going up - not standing on anything

        Bounds bounds = bodyCollider.bounds;
        float halfWidth = bounds.extents.x * 0.9f;
        Vector2 left = new Vector2(bounds.center.x - halfWidth, bounds.min.y + 0.05f);
        Vector2 right = new Vector2(bounds.center.x + halfWidth, bounds.min.y + 0.05f);

        RaycastHit2D leftHit = Physics2D.Raycast(left, Vector2.down, groundCheckDistance, groundLayer);
        RaycastHit2D rightHit = Physics2D.Raycast(right, Vector2.down, groundCheckDistance, groundLayer);

        Debug.DrawRay(left, Vector2.down * groundCheckDistance, leftHit.collider != null ? Color.green : Color.red);
        Debug.DrawRay(right, Vector2.down * groundCheckDistance, rightHit.collider != null ? Color.green : Color.red);

        return leftHit.collider != null || rightHit.collider != null;
    }

    // ---------- Punch ----------

    // Plays the Punch animation; the animation turns the PunchHitbox collider on during the hit frames
    // and an Animation Event plays the swing sound.
    private void StartPunch()
    {
        isPunching = true;
        punchStartedThisFrame = true;
        UtilityFunctions.PlayAnimation(animator, AnimationNames.PunchState, true);
    }

    private void UpdatePunch()
    {
        if (punchStartedThisFrame)
        {
            punchStartedThisFrame = false;
            return;
        }

        if (UtilityFunctions.IsAnimationFinished(animator, AnimationNames.PunchState))
            isPunching = false;
    }

    private void CancelPunch()
    {
        isPunching = false;
        punchStartedThisFrame = false;
        if (punchHitboxCollider != null)
            punchHitboxCollider.enabled = false;
    }

    // ---------- Animation / death ----------

    // Picks the animation from the current situation.
    private void UpdateAnimation()
    {
        string state;
        if (!isGrounded)
            state = AnimationNames.JumpState;
        else if (isDucking)
            state = AnimationNames.DuckState;
        else if (moveInput != 0f)
            state = AnimationNames.WalkState;
        else
            state = AnimationNames.IdleState;

        UtilityFunctions.PlayAnimation(animator, state);
    }

    // Knocked out at once (a spiked stick). Plays the hit sound and the Die animation.
    public void Defeat(LoseReason reason)
    {
        if (isDead || !GameManager.IsPlayable())
            return;

        if (damageFlash != null)
            damageFlash.Flash();

        PlaySound(SoundEffect.PlayerHurt);
        CancelPunch();
        Die(reason);
    }

    // Falls (Die animation) and reports the loss.
    private void Die(LoseReason reason = LoseReason.Defeated)
    {
        isDead = true;
        moveInput = 0f;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        SetDucking(false);
        UtilityFunctions.PlayAnimation(animator, AnimationNames.DieState, true);

        if (GameManager.Instance != null)
            GameManager.Instance.Lose(reason);
    }

    private void PlaySound(SoundEffect sound)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(sound);
    }
}
