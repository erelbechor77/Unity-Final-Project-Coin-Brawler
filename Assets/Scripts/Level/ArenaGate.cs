using System.Collections;
using UnityEngine;

// A gate of an arena: iron bars that slide down to close the way and up to open it.
public class ArenaGate : MonoBehaviour
{
    [SerializeField] private Transform bars;            // the moving part
    [SerializeField] private Collider2D barsCollider;   // blocks the player while closed
    [SerializeField] private bool startsOpen;
    [SerializeField] private float openHeight = 5f;     // how far up the bars slide
    [SerializeField] private float moveDuration = 0.4f;

    private Vector3 closedPosition;
    private Coroutine moveCoroutine;

    private void Awake()
    {
        if (bars == null || barsCollider == null)
        {
            Debug.LogError("ArenaGate: Bars or Bars Collider is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        closedPosition = bars.localPosition;
        if (startsOpen)
        {
            bars.localPosition = GetOpenPosition();
            barsCollider.enabled = false;
        }
    }

    public void Open()
    {
        if (!enabled)
            return;

        barsCollider.enabled = false;
        MoveBars(GetOpenPosition());
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.GateOpen);
    }

    public void Close()
    {
        if (!enabled)
            return;

        barsCollider.enabled = true;
        MoveBars(closedPosition);
    }

    private Vector3 GetOpenPosition()
    {
        return closedPosition + Vector3.up * openHeight;
    }

    private void MoveBars(Vector3 target)
    {
        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        moveCoroutine = StartCoroutine(MoveRoutine(target));
    }

    // Slides the bars smoothly to the target position.
    private IEnumerator MoveRoutine(Vector3 target)
    {
        Vector3 start = bars.localPosition;
        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / moveDuration);
            bars.localPosition = Vector3.Lerp(start, target, t);
            yield return null;
        }

        bars.localPosition = target;
        moveCoroutine = null;
    }
}
