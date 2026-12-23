using UnityEngine;

// Best results per difficulty, saved with PlayerPrefs (kept after the game closes).
public static class SaveData
{
    private const string BestScorePrefix = "BestScore_";
    private const string MusicVolumeKey = "MusicVolume";
    private const string SfxVolumeKey = "SfxVolume";

    // The score is the health left at the end of a won run. Returns true for a new record.
    public static bool TrySaveBestScore(string difficultyKey, int score)
    {
        if (score <= GetBestScore(difficultyKey))
            return false;

        PlayerPrefs.SetInt(BestScorePrefix + difficultyKey, score);
        PlayerPrefs.Save();
        return true;
    }

    // Removes the saved record of this difficulty (Settings > Reset Best Scores).
    public static void ResetBestScore(string difficultyKey)
    {
        PlayerPrefs.DeleteKey(BestScorePrefix + difficultyKey);
        PlayerPrefs.Save();
    }

    // 0 means "never won on this difficulty".
    public static int GetBestScore(string difficultyKey)
    {
        return PlayerPrefs.GetInt(BestScorePrefix + difficultyKey, 0);
    }

    public static float GetMusicVolume() => PlayerPrefs.GetFloat(MusicVolumeKey, 0.6f);
    public static float GetSfxVolume() => PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);

    public static void SetMusicVolume(float volume) => PlayerPrefs.SetFloat(MusicVolumeKey, volume);
    public static void SetSfxVolume(float volume) => PlayerPrefs.SetFloat(SfxVolumeKey, volume);
}
