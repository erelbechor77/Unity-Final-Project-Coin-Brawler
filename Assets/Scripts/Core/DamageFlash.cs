using System.Collections;
using UnityEngine;

// Short color flash when a character gets hit (a coroutine, as shown in class).
public class DamageFlash : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;            // on the "Visual" child
    [SerializeField] private Color flashColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private float flashDuration = 0.15f;              // seconds

    private Color originalColor;        // enemy variants are tinted - each keeps its own color
    private Coroutine flashCoroutine;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            Debug.LogError("DamageFlash: Sprite Renderer is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        originalColor = spriteRenderer.color;
        flashDuration = UtilityFunctions.NotNegative(flashDuration, "Flash Duration", this);
    }

    // Called by Player / Enemy when they take a hit. A new hit restarts the flash.
    public void Flash()
    {
        if (!enabled)
            return;

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(flashDuration);
        spriteRenderer.color = originalColor;
        flashCoroutine = null;
    }
}
