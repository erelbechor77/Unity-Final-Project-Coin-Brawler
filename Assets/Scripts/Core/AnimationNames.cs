// Animator state names in one place (no hard-coded strings in the scripts).
// Both characters switch states from code with Animator.Play (UtilityFunctions.PlayAnimation).
public static class AnimationNames
{
    // Animator layer used by every character (the default "Base Layer")
    public const int BaseLayer = 0;

    // Shared state names (player and enemy)
    public const string IdleState = "Idle";
    public const string PunchState = "Punch";
    public const string HurtState = "Hurt";
    public const string DieState = "Die";
    public const string CastState = "Cast";      // Boss special attack

    // Player-only states
    public const string WalkState = "Walk";
    public const string JumpState = "Jump";
    public const string DuckState = "Duck";

    // Coin
    public const string SpinState = "Spin";
}
