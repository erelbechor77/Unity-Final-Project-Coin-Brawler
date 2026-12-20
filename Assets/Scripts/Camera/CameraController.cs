using System.Collections;
using UnityEngine;

// Side-scrolling camera: follows the player on the X axis, locks on the arena during a fight
// ("the picture freezes"), and shakes when the player gets hit.
public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform target;           // the player
    [SerializeField] private float lookAhead = 3f;       // the player is shown left of the center
    [SerializeField] private float smoothTime = 0.25f;

    private float baseY;
    private float baseZ;
    private float currentX;
    private float velocityX;
    private bool isLocked;
    private float lockedX;
    private Vector2 shakeOffset;
    private Coroutine shakeCoroutine;

    private void Awake()
    {
        if (target == null)
        {
            Debug.LogError("CameraController: Target is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        baseY = transform.position.y;
        baseZ = transform.position.z;
        currentX = target.position.x + lookAhead;
    }

    private void LateUpdate()
    {
        float desiredX = isLocked ? lockedX : target.position.x + lookAhead;
        currentX = Mathf.SmoothDamp(currentX, desiredX, ref velocityX, smoothTime);
        transform.position = new Vector3(currentX + shakeOffset.x, baseY + shakeOffset.y, baseZ);
    }

    // Fight started: the camera stays on the arena.
    public void LockAt(float x)
    {
        isLocked = true;
        lockedX = x;
    }

    public void Unlock()
    {
        isLocked = false;
    }

    // Shakes for a short time (a new shake replaces the old one).
    public void Shake(float duration, float magnitude)
    {
        if (!enabled)
            return;

        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);

        shakeCoroutine = StartCoroutine(ShakeRoutine(duration, magnitude));
    }

    private IEnumerator ShakeRoutine(float duration, float magnitude)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float strength = magnitude * (1f - elapsed / duration);   // fades out
            shakeOffset = Random.insideUnitCircle * strength;
            elapsed += Time.deltaTime;
            yield return null;
        }

        shakeOffset = Vector2.zero;
        shakeCoroutine = null;
    }
}
