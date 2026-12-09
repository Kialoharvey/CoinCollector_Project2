using UnityEngine;

/// <summary>
/// Stores the current campaign checkpoint, unlocked level, and completed-level set.
/// Existing PlayerPrefs keys are retained so previous three-level progress migrates as-is.
/// </summary>
public static class GameProgress
{
    private const string HighestUnlockedLevelKey = "CoinCollector_HighestUnlockedLevel";
    private const string CampaignLevelKey = "CoinCollector_CampaignLevel";
    private const string CampaignScoreKey = "CoinCollector_CampaignScore";
    private const string CampaignLivesKey = "CoinCollector_CampaignLives";
    private const string CampaignInProgressKey = "CoinCollector_CampaignInProgress";
    private const string CompletedLevelsKey = "CoinCollector_CompletedLevelsMask";

    public const int BaseStartingLives = 3;
    public const int MaximumLives = 5;
    public static int StartingLives => Mathf.Clamp(
        BaseStartingLives + PlayerMetaProgress.StartingLivesBonus, BaseStartingLives, MaximumLives);

    public static int HighestUnlockedLevel => CampaignLevelCatalog.ClampLevel(
        PlayerPrefs.GetInt(HighestUnlockedLevelKey, 1));

    public static int CampaignLevel => CampaignLevelCatalog.ClampLevel(
        PlayerPrefs.GetInt(CampaignLevelKey, 1));

    public static int CampaignScore => Mathf.Max(0, PlayerPrefs.GetInt(CampaignScoreKey, 0));

    public static int CampaignLives =>
        Mathf.Clamp(PlayerPrefs.GetInt(CampaignLivesKey, StartingLives), 0, MaximumLives);

    public static bool HasCampaignInProgress =>
        PlayerPrefs.GetInt(CampaignInProgressKey, 0) == 1;

    public static int ContinueLevel => HasCampaignInProgress ? CampaignLevel : HighestUnlockedLevel;

    public static int CompletedLevelsMask => PlayerPrefs.GetInt(CompletedLevelsKey, 0);

    public static bool IsLevelUnlocked(int level) => CampaignLevelCatalog.ClampLevel(level) <= HighestUnlockedLevel;

    public static bool IsLevelCompleted(int level)
    {
        int clamped = CampaignLevelCatalog.ClampLevel(level);
        if (!PlayerPrefs.HasKey(CompletedLevelsKey))
        {
            return clamped < HighestUnlockedLevel;
        }
        return (CompletedLevelsMask & (1 << (clamped - 1))) != 0;
    }

    public static void BeginNewCampaign()
    {
        BeginCampaignAtLevel(1, 0);
    }

    public static void BeginCampaignAtLevel(int level, int score)
    {
        PlayerPrefs.SetInt(CampaignLevelKey, CampaignLevelCatalog.ClampLevel(level));
        PlayerPrefs.SetInt(CampaignScoreKey, Mathf.Max(0, score));
        PlayerPrefs.SetInt(CampaignLivesKey, StartingLives);
        PlayerPrefs.SetInt(CampaignInProgressKey, 1);
        PlayerPrefs.Save();
    }

    public static void SaveCampaignProgress(int level, int score)
    {
        PlayerPrefs.SetInt(CampaignLevelKey, CampaignLevelCatalog.ClampLevel(level));
        PlayerPrefs.SetInt(CampaignScoreKey, Mathf.Max(0, score));
        PlayerPrefs.SetInt(CampaignInProgressKey, 1);
        PlayerPrefs.Save();
    }

    public static void SaveCampaignLives(int lives)
    {
        PlayerPrefs.SetInt(CampaignLivesKey, Mathf.Clamp(lives, 0, MaximumLives));
        PlayerPrefs.Save();
    }

    public static void MarkLevelCompleted(int level)
    {
        int clamped = CampaignLevelCatalog.ClampLevel(level);
        int completed = CompletedLevelsMask;
        if (!PlayerPrefs.HasKey(CompletedLevelsKey))
        {
            for (int previous = 1; previous < HighestUnlockedLevel; previous++)
            {
                completed |= 1 << (previous - 1);
            }
        }
        completed |= 1 << (clamped - 1);
        PlayerPrefs.SetInt(CompletedLevelsKey, completed);

        int nextUnlock = clamped < CampaignLevelCatalog.LevelCount ? clamped + 1 : clamped;
        PlayerPrefs.SetInt(HighestUnlockedLevelKey, Mathf.Max(HighestUnlockedLevel, nextUnlock));
        PlayerPrefs.Save();
    }

    public static void UnlockNextLevel(int completedLevel, int cumulativeScore)
    {
        int level = CampaignLevelCatalog.ClampLevel(completedLevel);
        MarkLevelCompleted(level);
        if (level < CampaignLevelCatalog.LevelCount)
        {
            SaveCampaignProgress(level + 1, cumulativeScore);
        }
    }

    public static void EndCampaign()
    {
        PlayerPrefs.SetInt(CampaignInProgressKey, 0);
        PlayerPrefs.Save();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.SetInt(HighestUnlockedLevelKey, 1);
        PlayerPrefs.SetInt(CampaignLevelKey, 1);
        PlayerPrefs.SetInt(CampaignScoreKey, 0);
        PlayerPrefs.SetInt(CampaignLivesKey, BaseStartingLives);
        PlayerPrefs.SetInt(CampaignInProgressKey, 0);
        PlayerPrefs.SetInt(CompletedLevelsKey, 0);
        PlayerPrefs.Save();
    }

    public static void PrepareContinue(out int level, out int score)
    {
        if (HasCampaignInProgress)
        {
            level = CampaignLevel;
            score = CampaignScore;
        }
        else
        {
            level = HighestUnlockedLevel;
            score = 0;
            BeginCampaignAtLevel(level, score);
        }
    }

    public static int LevelForScene(string sceneName) => CampaignLevelCatalog.LevelForScene(sceneName);

    public static string SceneForLevel(int level) => CampaignLevelCatalog.SceneName(level);
}
