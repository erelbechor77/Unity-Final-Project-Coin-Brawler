using UnityEngine;

// Chooses the music of the Game scene from the game state:
// run music while collecting coins, faster music in a fight, a jingle at the end.
public class GameMusic : MonoBehaviour
{
    [SerializeField] private FightController fightController;   // to know when the Boss fight starts

    private void Start()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMusic(MusicTrack.Run);

        if (GameManager.Instance != null)
            GameManager.Instance.GameStateChanged += OnGameStateChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.GameStateChanged -= OnGameStateChanged;
    }

    private void OnGameStateChanged(GameState state)
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null)
            return;

        switch (state)
        {
            case GameState.Running:
                audio.PlayMusic(MusicTrack.Run);
                break;
            case GameState.Fighting:
                bool isBoss = fightController != null && fightController.IsBossFight;
                audio.PlayMusic(isBoss ? MusicTrack.Boss : MusicTrack.Fight);
                break;
            case GameState.Won:
                audio.StopMusic();
                audio.PlaySFX(SoundEffect.Victory);
                break;
            case GameState.Lost:
                audio.StopMusic();
                audio.PlaySFX(SoundEffect.GameOver);
                break;
        }
    }
}
