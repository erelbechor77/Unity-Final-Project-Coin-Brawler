using UnityEngine;
using UnityEngine.SceneManagement;

// The game states. Running = collecting coins, Fighting = inside an arena.
public enum GameState
{
    Running,
    Fighting,
    Paused,
    Won,
    Lost
}

// Why the player lost (shown on the result screen).
public enum LoseReason
{
    None,
    Defeated,
    CaughtByWall,
    TimeUp
}

// Singleton that owns the game state only. Other scripts report to it (StartFight, Win, Lose)
// and listen to GameStateChanged instead of holding their own copy of the state.
// Runs before the other scripts so Instance and Difficulty are ready in their Awake / Start.
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public delegate void GameStateChangedHandler(GameState newState);

    public static GameManager Instance { get; private set; }

    public event GameStateChangedHandler GameStateChanged;

    [SerializeField] private DifficultySettings defaultDifficulty;   // used when the Game scene is played directly

    private GameState state = GameState.Running;
    private GameState stateBeforePause = GameState.Running;
    private LoseReason loseReason = LoseReason.None;

    public GameState State => state;
    public LoseReason LastLoseReason => loseReason;
    public DifficultySettings Difficulty { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;   // a scene loaded from the pause menu starts unpaused
        Difficulty = ChooseDifficulty();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }

    // The menu's choice, or the default one from the Inspector.
    private DifficultySettings ChooseDifficulty()
    {
        if (GameSession.SelectedDifficulty != null)
            return GameSession.SelectedDifficulty;

        if (defaultDifficulty == null)
            Debug.LogError("GameManager: no difficulty selected and Default Difficulty is not assigned.", this);

        return defaultDifficulty;
    }

    // ---------- Static helpers, safe even when there is no GameManager ----------

    public static bool IsGameOver()
    {
        return Instance != null && (Instance.state == GameState.Won || Instance.state == GameState.Lost);
    }

    // True while the player may move and fight (not paused and not over).
    public static bool IsPlayable()
    {
        return Instance == null || Instance.state == GameState.Running || Instance.state == GameState.Fighting;
    }

    // ---------- Reports from other scripts ----------

    public void StartFight()
    {
        if (state == GameState.Running)
            SetState(GameState.Fighting);
    }

    public void EndFight()
    {
        if (state == GameState.Fighting)
            SetState(GameState.Running);
    }

    public void Win()
    {
        if (!IsGameOver())
            SetState(GameState.Won);
    }

    public void Lose(LoseReason reason)
    {
        if (IsGameOver())
            return;

        loseReason = reason;
        SetState(GameState.Lost);
    }

    // ---------- Pause / scenes (used by the UI buttons and the Esc key) ----------

    public void TogglePause()
    {
        if (state == GameState.Paused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (!IsPlayable())
            return;

        stateBeforePause = state;
        Time.timeScale = 0f;
        SetState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (state != GameState.Paused)
            return;

        Time.timeScale = 1f;
        SetState(stateBeforePause);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneNames.Game);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneNames.MainMenu);
    }

    private void SetState(GameState newState)
    {
        state = newState;
        Debug.Log($"Game state: {state}");
        GameStateChanged?.Invoke(state);
    }
}
