// Remembers the difficulty chosen in the main menu while the Game scene loads
// (a static field keeps its value between scenes).
public static class GameSession
{
    public static DifficultySettings SelectedDifficulty { get; set; }
}
