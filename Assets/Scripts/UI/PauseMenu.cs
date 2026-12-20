using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pause panel: opens with Esc or the Pause button (Time.timeScale = 0), with Resume / Restart / Main Menu.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    private void Awake()
    {
        if (pausePanel == null || resumeButton == null || restartButton == null || mainMenuButton == null)
        {
            Debug.LogError("PauseMenu: the panel or a button is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        pausePanel.SetActive(false);
    }

    private void Start()
    {
        if (!enabled || GameManager.Instance == null)
            return;

        GameManager.Instance.GameStateChanged += OnGameStateChanged;
        resumeButton.onClick.AddListener(GameManager.Instance.ResumeGame);
        restartButton.onClick.AddListener(GameManager.Instance.RestartLevel);
        mainMenuButton.onClick.AddListener(GameManager.Instance.GoToMainMenu);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.GameStateChanged -= OnGameStateChanged;
    }

    // Esc toggles the pause (works also while Time.timeScale = 0, because Update still runs).
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && GameManager.Instance != null)
            GameManager.Instance.TogglePause();
    }

    private void OnGameStateChanged(GameState state)
    {
        pausePanel.SetActive(state == GameState.Paused);
    }
}
