using UnityEngine;

// A red arrow on the left side of the screen that blinks faster as the chasing wall gets closer.
public class WallWarning : MonoBehaviour
{
    [SerializeField] private ChasingWall chasingWall;
    [SerializeField] private CanvasGroup warningGroup;
    [SerializeField] private float warningDistance = 8f;   // starts showing below this distance
    [SerializeField] private float blinkSpeed = 10f;

    private void Awake()
    {
        if (chasingWall == null || warningGroup == null)
        {
            Debug.LogError("WallWarning: Chasing Wall or Warning Group is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        warningGroup.alpha = 0f;
    }

    private void Update()
    {
        bool running = GameManager.Instance != null && GameManager.Instance.State == GameState.Running;
        float distance = chasingWall.GetDistanceToPlayer();

        if (!running || distance > warningDistance)
        {
            warningGroup.alpha = 0f;
            return;
        }

        float closeness = 1f - Mathf.Clamp01(distance / warningDistance);   // 0 far .. 1 touching
        float blink = Mathf.Abs(Mathf.Sin(Time.time * blinkSpeed * (0.5f + closeness)));
        warningGroup.alpha = Mathf.Lerp(0.3f, 1f, closeness) * blink;
    }
}
