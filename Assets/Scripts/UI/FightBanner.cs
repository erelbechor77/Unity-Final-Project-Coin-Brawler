using System.Collections;
using TMPro;
using UnityEngine;

// Big text in the middle of the screen: "ENEMY 3 / 10 - FIGHT!" and "KNOCKOUT!".
// It pops in (scale animation) and disappears after a moment.
public class FightBanner : MonoBehaviour
{
    [SerializeField] private FightController fightController;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private float showTime = 1.4f;
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private Color fightColor = new Color(1f, 0.4f, 0.2f);
    [SerializeField] private Color knockoutColor = new Color(1f, 0.85f, 0.2f);

    private Coroutine showCoroutine;

    private void Awake()
    {
        if (fightController == null || bannerText == null)
        {
            Debug.LogError("FightBanner: Fight Controller or Banner Text is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        bannerText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (fightController == null)
            return;

        fightController.FightStarted += OnFightStarted;
        fightController.FightWon += OnFightWon;
    }

    private void OnDisable()
    {
        if (fightController == null)
            return;

        fightController.FightStarted -= OnFightStarted;
        fightController.FightWon -= OnFightWon;
    }

    private void OnFightStarted(int stageNumber, int totalStages)
    {
        string title = stageNumber == totalStages ? "FINAL BOSS" : $"ENEMY {stageNumber} / {totalStages}";
        Show($"{title}\nFIGHT!\n<size=50%>Enemy hit -{fightController.CurrentEnemyPunchDamage}  -  you can take {fightController.CurrentHitsToKnockout}</size>", fightColor);
    }

    private void OnFightWon(int stagesCleared, int totalStages)
    {
        Show("KNOCKOUT!", knockoutColor);
    }

    private void Show(string message, Color color)
    {
        if (showCoroutine != null)
            StopCoroutine(showCoroutine);

        showCoroutine = StartCoroutine(ShowRoutine(message, color));
    }

    private IEnumerator ShowRoutine(string message, Color color)
    {
        bannerText.text = message;
        bannerText.color = color;
        bannerText.gameObject.SetActive(true);

        // pop: grows from 0 to a bit over full size, then settles
        float elapsed = 0f;
        while (elapsed < popDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / popDuration;
            float scale = t < 0.7f ? Mathf.Lerp(0f, 1.2f, t / 0.7f) : Mathf.Lerp(1.2f, 1f, (t - 0.7f) / 0.3f);
            bannerText.transform.localScale = Vector3.one * scale;
            yield return null;
        }

        bannerText.transform.localScale = Vector3.one;
        yield return new WaitForSeconds(showTime);
        bannerText.gameObject.SetActive(false);
        showCoroutine = null;
    }
}
