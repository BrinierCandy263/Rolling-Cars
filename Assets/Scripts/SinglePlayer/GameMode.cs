/// <summary>
/// How good the computer drivers are
/// </summary>
public enum AiDifficulty
{
    Easy,
    Medium,
    Hard
}

/// <summary>
/// GameMode // Remembers what was chosen in the menus:
/// two players on one screen, or one player against the computer
/// </summary>
public static class GameMode
{
    public const int MaxOpponents = 5;

    public static bool IsSinglePlayer { get; set; } = false;
    public static int Opponents { get; set; } = 3;
    public static AiDifficulty Difficulty { get; set; } = AiDifficulty.Medium;

    /// <summary>
    /// Place of the player in the last finished race against the computer
    /// </summary>
    public static int PlayerPlace { get; set; } = 0;

    public static string Ordinal(int number)
    {
        switch (number)
        {
            case 1: return "1st";
            case 2: return "2nd";
            case 3: return "3rd";
            default: return number + "th";
        }
    }
}
