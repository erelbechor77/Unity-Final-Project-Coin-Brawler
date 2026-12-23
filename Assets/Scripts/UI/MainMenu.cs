using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main menu: choose a difficulty (Hard asks for 5 / 6 / 7 minutes), How to Play, Settings (volume), Quit.
// The chosen DifficultySettings asset is passed to the Game scene through GameSession.
public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject hardTimePanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Difficulties")]
    [SerializeField] private DifficultySettings easy;
    [SerializeField] private DifficultySettings medium;
    [SerializeField] private DifficultySettings hard5Minutes;
    [SerializeField] private DifficultySettings hard6Minutes;
    [SerializeField] private DifficultySettings hard7Minutes;

    [Header("Main panel buttons")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button mediumButton;
    [SerializeField] private Button hardButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TMP_Text bestScoresText;       // Easy + Medium
    [SerializeField] private TMP_Text bestScoresHardText;   // Hard 5 / 6 / 7 minutes

    [Header("Hard time buttons")]
    [SerializeField] private Button hard5Button;
    [SerializeField] private Button hard6Button;
    [SerializeField] private Button hard7Button;

    [Header("Settings")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button resetScoresButton;   // first click asks, second click resets
    [SerializeField] private TMP_Text resetScoresLabel;

    [Header("Back buttons (one per sub-panel)")]
    [SerializeField] private Button[] backButtons;

    private const string ResetText = "RESET BEST SCORES";
    private const string ResetConfirmText = "SURE? CLICK AGAIN";
    private bool resetArmed;

    private void Awake()
    {
        if (!HasValidReferences())
        {
            enabled = false;
            return;
        }

        AddButtonListeners();
        ShowPanel(mainPanel);
    }

    private void Start()
    {
        if (!enabled)
            return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusic(MusicTrack.Menu);
            musicSlider.SetValueWithoutNotify(AudioManager.Instance.GetMusicVolume());
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.GetSfxVolume());
        }

        ShowBestScores();
    }

    private bool HasValidReferences()
    {
        bool panelsOk = mainPanel != null && hardTimePanel != null && howToPlayPanel != null && settingsPanel != null;
        bool assetsOk = easy != null && medium != null && hard5Minutes != null && hard6Minutes != null && hard7Minutes != null;
        bool buttonsOk = easyButton != null && mediumButton != null && hardButton != null && howToPlayButton != null &&
                         settingsButton != null && quitButton != null && hard5Button != null && hard6Button != null &&
                         hard7Button != null && bestScoresText != null && bestScoresHardText != null && musicSlider != null && sfxSlider != null &&
                         resetScoresButton != null && resetScoresLabel != null;

        if (!panelsOk || !assetsOk || !buttonsOk)
        {
            Debug.LogError("MainMenu: a panel, difficulty asset, button or slider is not assigned in the Inspector.", this);
            return false;
        }

        if (backButtons == null || backButtons.Length == 0)
            Debug.LogWarning("MainMenu: the Back Buttons array is empty.", this);

        return true;
    }

    // Connects every button to its method (onClick is a UnityEvent - we subscribe to it).
    private void AddButtonListeners()
    {
        easyButton.onClick.AddListener(() => StartGame(easy));
        mediumButton.onClick.AddListener(() => StartGame(medium));
        hardButton.onClick.AddListener(() => ShowPanel(hardTimePanel));
        hard5Button.onClick.AddListener(() => StartGame(hard5Minutes));
        hard6Button.onClick.AddListener(() => StartGame(hard6Minutes));
        hard7Button.onClick.AddListener(() => StartGame(hard7Minutes));
        howToPlayButton.onClick.AddListener(() => ShowPanel(howToPlayPanel));
        settingsButton.onClick.AddListener(() => ShowPanel(settingsPanel));
        quitButton.onClick.AddListener(QuitGame);

        if (backButtons != null)
        {
            foreach (Button back in backButtons)
            {
                if (back != null)
                    back.onClick.AddListener(() => ShowPanel(mainPanel));
            }
        }

        resetScoresButton.onClick.AddListener(OnResetScoresClicked);
        musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
    }

    // Only one panel is visible at a time.
    private void ShowPanel(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        hardTimePanel.SetActive(panel == hardTimePanel);
        howToPlayPanel.SetActive(panel == howToPlayPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        DisarmReset();
    }

    // Two clicks so the records are not deleted by mistake.
    private void OnResetScoresClicked()
    {
        if (!resetArmed)
        {
            resetArmed = true;
            resetScoresLabel.text = ResetConfirmText;
            return;
        }

        foreach (DifficultySettings difficulty in new[] { easy, medium, hard5Minutes, hard6Minutes, hard7Minutes })
            SaveData.ResetBestScore(difficulty.SaveKey);

        ShowBestScores();
        DisarmReset();
    }

    private void DisarmReset()
    {
        resetArmed = false;
        if (resetScoresLabel != null)
            resetScoresLabel.text = ResetText;
    }

    private void StartGame(DifficultySettings difficulty)
    {
        GameSession.SelectedDifficulty = difficulty;
        SceneFader.LoadScene(SceneNames.Game);
    }

    // Application.Quit works only in the built game - in the Editor we stop Play mode instead.
    private void QuitGame()
    {
        Debug.Log("Quit");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowBestScores()
    {
        bestScoresText.text =
            "<b><color=#FFD633>BEST SCORES</color></b>\n" +
            "<size=75%>(health left)</size>\n" +
            $"Easy:  {FormatBest(easy)}\n" +
            $"Medium:  {FormatBest(medium)}";
        bestScoresHardText.text =
            "<b><color=#FFD633>BEST SCORES - HARD</color></b>\n" +
            $"5 minutes:  {FormatBest(hard5Minutes)}\n" +
            $"6 minutes:  {FormatBest(hard6Minutes)}\n" +
            $"7 minutes:  {FormatBest(hard7Minutes)}";
    }

    private static string FormatBest(DifficultySettings difficulty)
    {
        int best = SaveData.GetBestScore(difficulty.SaveKey);
        return best > 0 ? best.ToString() : "-";
    }

    private void OnMusicVolumeChanged(float value)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetMusicVolume(value);
    }

    private void OnSfxVolumeChanged(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSfxVolume(value);
            AudioManager.Instance.PlaySFX(SoundEffect.Coin);   // preview
        }
    }
}
