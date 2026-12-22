using UnityEngine;

// Every sound effect in the game (the clip for each one is set in the AudioManager's Inspector).
public enum SoundEffect
{
    Coin,
    Jump,
    PunchSwing,
    PunchHit,
    PlayerHurt,
    EnemyHurt,
    EnemyDie,
    Warning,
    Click,
    Tick,
    FightStart,
    GateOpen,
    Victory,
    GameOver,
    Step,
    Heartbeat,
    Spell,
    Combo
}

// Every music track.
public enum MusicTrack
{
    None,
    Menu,
    Run,
    Fight,
    Boss
}

[System.Serializable]
public class SoundEntry
{
    public SoundEffect sound;
    public AudioClip clip;
}

[System.Serializable]
public class MusicEntry
{
    public MusicTrack track;
    public AudioClip clip;
}

// Audio Manager singleton (as shown in class): survives scene loads, plays the music on one
// Audio Source and the sound effects with PlayOneShot on a second one.
// The volumes are saved, so the settings in the main menu are kept.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private SoundEntry[] soundEffects;
    [SerializeField] private MusicEntry[] musicTracks;

    private MusicTrack currentTrack = MusicTrack.None;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;                    // assign this instance to the static property
            DontDestroyOnLoad(gameObject);      // keep this object alive between scene loads
        }
        else if (Instance != this)
        {
            Destroy(gameObject);                // destroy duplicate instances
            return;
        }

        Setup();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // Checks the references and loads the saved volumes.
    private void Setup()
    {
        if (musicSource == null || sfxSource == null)
        {
            Debug.LogError("AudioManager: Music Source or SFX Source is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        if (soundEffects == null || soundEffects.Length == 0)
            Debug.LogWarning("AudioManager: the Sound Effects array is empty.", this);

        musicSource.loop = true;
        musicSource.playOnAwake = false;
        sfxSource.playOnAwake = false;

        musicSource.volume = SaveData.GetMusicVolume();
        sfxSource.volume = SaveData.GetSfxVolume();
    }

    // Plays a sound effect by name (enum).
    public void PlaySFX(SoundEffect sound)
    {
        PlaySFX(GetClip(sound));
    }

    // Plays a clip directly - used by Animation Events that pass an AudioClip.
    public void PlaySFX(AudioClip clip)
    {
        if (!enabled || clip == null)
            return;

        sfxSource.PlayOneShot(clip);
    }

    // Switches the music. The same track is not restarted.
    public void PlayMusic(MusicTrack track)
    {
        if (!enabled || track == currentTrack)
            return;

        currentTrack = track;
        AudioClip clip = GetMusicClip(track);
        if (clip == null)
        {
            musicSource.Stop();
            return;
        }

        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        currentTrack = MusicTrack.None;
        if (musicSource != null)
            musicSource.Stop();
    }

    // ---------- Audio settings (sliders in the main menu) ----------

    public float GetMusicVolume() => musicSource != null ? musicSource.volume : 0f;
    public float GetSfxVolume() => sfxSource != null ? sfxSource.volume : 0f;

    public void SetMusicVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (musicSource != null)
            musicSource.volume = volume;
        SaveData.SetMusicVolume(volume);
    }

    public void SetSfxVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (sfxSource != null)
            sfxSource.volume = volume;
        SaveData.SetSfxVolume(volume);
    }

    private AudioClip GetClip(SoundEffect sound)
    {
        if (soundEffects == null)
            return null;

        foreach (SoundEntry entry in soundEffects)
        {
            if (entry != null && entry.sound == sound)
                return entry.clip;
        }

        Debug.LogWarning($"AudioManager: no clip for sound {sound}.", this);
        return null;
    }

    private AudioClip GetMusicClip(MusicTrack track)
    {
        if (musicTracks == null)
            return null;

        foreach (MusicEntry entry in musicTracks)
        {
            if (entry != null && entry.track == track)
                return entry.clip;
        }

        return null;
    }
}
