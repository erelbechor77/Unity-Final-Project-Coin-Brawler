using UnityEngine;

// Background layer that moves slower than the camera (mountains far away, hills closer),
// which gives the side-scroller a feeling of depth.
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [Range(0f, 1f)]
    [SerializeField] private float followFactor = 0.5f;   // 1 = moves with the camera (looks infinitely far)

    private float startX;
    private float cameraStartX;

    private void Awake()
    {
        if (cameraTransform == null)
        {
            Debug.LogError("ParallaxLayer: Camera Transform is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        startX = transform.position.x;
        cameraStartX = cameraTransform.position.x;
    }

    private void LateUpdate()
    {
        float cameraMoved = cameraTransform.position.x - cameraStartX;
        Vector3 position = transform.position;
        position.x = startX + cameraMoved * followFactor;
        transform.position = position;
    }
}
