using System.Collections;
using TMPro;
using UnityEngine;

// Shows a tutorial hint in the lower middle of the screen for a few seconds.
public class HintDisplay : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private float showTime = 2.5f;
    [SerializeField] private float fadeTime = 0.3f;

    private Coroutine showCoroutine;

    private void Awake()
    {
        if (group == null || hintText == null)
        {
            Debug.LogError("HintDisplay: Group or Hint Text is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        group.alpha = 0f;
    }

    private void OnEnable()
    {
        HintTrigger.HintReached += ShowHint;
    }

    private void OnDisable()
    {
        HintTrigger.HintReached -= ShowHint;
    }

    private void ShowHint(string message)
    {
        if (showCoroutine != null)
            StopCoroutine(showCoroutine);

        showCoroutine = StartCoroutine(ShowRoutine(message));
    }

    private IEnumerator ShowRoutine(string message)
    {
        hintText.text = message;
        yield return FadeTo(1f);
        yield return new WaitForSeconds(showTime);
        yield return FadeTo(0f);
        showCoroutine = null;
    }

    private IEnumerator FadeTo(float target)
    {
        float start = group.alpha;
        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(start, target, elapsed / fadeTime);
            yield return null;
        }

        group.alpha = target;
    }
}
