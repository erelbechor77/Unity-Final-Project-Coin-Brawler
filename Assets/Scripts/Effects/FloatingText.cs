using TMPro;
using UnityEngine;

// A number that floats up and fades out ("+15" for a coin, "-30" for a hit).
public class FloatingText : MonoBehaviour
{
    [SerializeField] private TextMeshPro text;
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 0.9f;

    private float age;
    private Color startColor;

    private void Awake()
    {
        if (text == null)
        {
            Debug.LogError("FloatingText: Text is not assigned in the Inspector.", this);
            enabled = false;
        }
    }

    // Called right after the text is created.
    public void Setup(string message, Color color)
    {
        if (!enabled)
            return;

        text.text = message;
        text.color = color;
        startColor = color;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;

        Color color = startColor;
        color.a = Mathf.Clamp01(1f - age / lifetime);
        text.color = color;
    }
}
