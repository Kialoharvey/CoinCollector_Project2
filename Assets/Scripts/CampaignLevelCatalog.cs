using UnityEngine;

/// <summary>
/// One source of truth for campaign level names, world grouping, and scene names.
/// </summary>
public static class CampaignLevelCatalog
{
    public const int LevelCount = 15;
    public const int WorldCount = 3;
    public const int LevelsPerWorld = 5;

    private static readonly string[] WorldNames =
    {
        "MONSTER JUNGLE",
        "LAVA KINGDOM",
        "DARK MONSTER CASTLE"
    };

    private static readonly string[] LevelNames =
    {
        "JUNGLE BEGINNING",
        "MONSTER FOREST",
        "HIDDEN TREASURE",
        "DANGEROUS JUNGLE",
        "JUNGLE BOSS BATTLE",
        "LAVA ENTRANCE",
        "FIRE VALLEY",
        "BURNING FORTRESS",
        "VOLCANO ESCAPE",
        "LAVA KING BOSS BATTLE",
        "CASTLE ENTRANCE",
        "HAUNTED GROUNDS",
        "MONSTER DUNGEON",
        "FINAL CHALLENGE",
        "ULTIMATE MONSTER BOSS"
    };

    public static int ClampLevel(int level) => Mathf.Clamp(level, 1, LevelCount);

    public static int WorldIndex(int level) => (ClampLevel(level) - 1) / LevelsPerWorld;

    public static int WorldNumber(int level) => WorldIndex(level) + 1;

    public static int LevelInWorld(int level) => ((ClampLevel(level) - 1) % LevelsPerWorld) + 1;

    public static bool IsBossLevel(int level) => LevelInWorld(level) == LevelsPerWorld;

    public static string WorldName(int level) => WorldNames[WorldIndex(level)];

    public static string LevelName(int level) => LevelNames[ClampLevel(level) - 1];

    public static string SceneName(int level) => "Level " + ClampLevel(level);

    public static int LevelForScene(string sceneName)
    {
        if (string.Equals(sceneName, "MainScene", System.StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        const string prefix = "Level ";
        if (!string.IsNullOrEmpty(sceneName) &&
            sceneName.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(sceneName.Substring(prefix.Length), out int level))
        {
            return ClampLevel(level);
        }

        return 1;
    }
}
