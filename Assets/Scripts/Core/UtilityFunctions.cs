using UnityEngine;

// Helper functions shared by several scripts.
// IsAnimationFinished is the function we wrote in class; the others replace code that was repeated.
public class UtilityFunctions : MonoBehaviour
{
    // Returns true when the given animation finished playing,
    // or when the animator is not playing that animation at all.
    public static bool IsAnimationFinished(Animator animator, string animationName)
    {
        if (animator == null) return true;

        // get current state
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(AnimationNames.BaseLayer);

        if (stateInfo.IsName(animationName))
        {
            // normalizedTime >= 1 means the animation reached its end
            return stateInfo.normalizedTime >= 1.0f;
        }

        return true;
    }

    // Jumps to an animator state with Animator.Play (as shown in class).
    // Without restart, a state that is already playing is not started again.
    public static void PlayAnimation(Animator animator, string stateName, bool restart = false)
    {
        if (animator == null)
            return;

        if (!restart && animator.GetCurrentAnimatorStateInfo(AnimationNames.BaseLayer).IsName(stateName))
            return;

        animator.Play(stateName, AnimationNames.BaseLayer, 0f);
    }

    // Turns an object left (direction < 0) or right (direction > 0) by flipping its X scale.
    // Flipping a character also flips its children (the fist hitbox stays in front of it).
    public static void FaceDirection(Transform target, float direction)
    {
        if (target == null || direction == 0f)
            return;

        Vector3 scale = target.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction);
        target.localScale = scale;
    }

    // Range check for a value from the Inspector: a negative value is logged and replaced by 0.
    public static float NotNegative(float value, string valueName, Object context)
    {
        if (value >= 0f)
            return value;

        string ownerName = context != null ? context.name : "Unknown";
        Debug.LogWarning($"{ownerName}: {valueName} can't be negative. Using 0 instead.", context);
        return 0f;
    }

    // Same range check for whole numbers.
    public static int NotNegative(int value, string valueName, Object context)
    {
        if (value >= 0)
            return value;

        string ownerName = context != null ? context.name : "Unknown";
        Debug.LogWarning($"{ownerName}: {valueName} can't be negative. Using 0 instead.", context);
        return 0;
    }

    // Damage of one hit so that "hits" hits take away the whole amount (rounded up, at least 1).
    public static int DamagePerHit(int totalHealth, int hits)
    {
        if (hits <= 0)
            hits = 1;

        return Mathf.Max(1, Mathf.CeilToInt((float)totalHealth / hits));
    }

    // Formats seconds as m:ss for the timer and the result screen.
    public static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{total / 60}:{total % 60:00}";
    }
}
