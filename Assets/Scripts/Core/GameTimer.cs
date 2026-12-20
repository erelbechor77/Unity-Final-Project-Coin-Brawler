using UnityEngine;

// Count-down timer for the Hard difficulty: when it reaches 0 the run is lost.
// Uses Time.deltaTime, so it stops while the game is paused (Time.timeScale = 0).
public class GameTimer : MonoBehaviour
{
    public delegate void TimeChangedHandler(float secondsLeft);

    public event TimeChangedHandler TimeChanged;

    [SerializeField] private int warningSeconds = 10;   // the last seconds tick every second

    private float secondsLeft;
    private bool isRunning;
    private int lastTickSecond = -1;

    public bool HasTimeLimit => isRunning || secondsLeft > 0f;

    private void Start()
    {
        DifficultySettings difficulty = GameManager.Instance != null ? GameManager.Instance.Difficulty : null;
        if (difficulty == null || !difficulty.HasTimeLimit)
        {
            enabled = false;   // no timer on Easy / Medium
            return;
        }

        secondsLeft = difficulty.TimeLimitMinutes * 60f;
        isRunning = true;
        TimeChanged?.Invoke(secondsLeft);
    }

    private void Update()
    {
        if (!isRunning || !GameManager.IsPlayable())
            return;

        secondsLeft -= Time.deltaTime;
        TimeChanged?.Invoke(Mathf.Max(secondsLeft, 0f));
        PlayWarningTick();

        if (secondsLeft <= 0f)
        {
            isRunning = false;
            GameManager.Instance.Lose(LoseReason.TimeUp);
        }
    }

    public float GetSecondsLeft()
    {
        return Mathf.Max(secondsLeft, 0f);
    }

    // One tick per second during the last seconds.
    private void PlayWarningTick()
    {
        int second = Mathf.CeilToInt(secondsLeft);
        if (second > warningSeconds || second == lastTickSecond || second <= 0)
            return;

        lastTickSecond = second;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.Tick);
    }
}
