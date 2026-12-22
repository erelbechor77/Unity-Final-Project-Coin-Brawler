using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fades the screen from black when a scene starts, and to black before a scene loads.
// Other scripts call SceneFader.LoadScene instead of SceneManager.LoadScene.
public class SceneFader : MonoBehaviour
{
    private static SceneFader instance;

    [SerializeField] private CanvasGroup blackScreen;   // full-screen black image on top of the UI
    [SerializeField] private float fadeDuration = 0.4f;

    private bool isLoading;

    private void Awake()
    {
        instance = this;
        if (blackScreen == null)
        {
            Debug.LogError("SceneFader: Black Screen is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        blackScreen.alpha = 1f;
        blackScreen.blocksRaycasts = false;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Start()
    {
        if (enabled)
            StartCoroutine(Fade(1f, 0f));
    }

    // Fades out and loads the scene (loads at once if there is no fader in the scene).
    public static void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        if (instance == null || !instance.enabled)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        if (!instance.isLoading)
            instance.StartCoroutine(instance.FadeAndLoad(sceneName));
    }

    private IEnumerator FadeAndLoad(string sceneName)
    {
        isLoading = true;
        blackScreen.blocksRaycasts = true;   // no more clicks while fading
        yield return Fade(blackScreen.alpha, 1f);
        SceneManager.LoadScene(sceneName);
    }

    // Uses real time, so it works also while the game is paused.
    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            blackScreen.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            yield return null;
        }

        blackScreen.alpha = to;
    }
}
