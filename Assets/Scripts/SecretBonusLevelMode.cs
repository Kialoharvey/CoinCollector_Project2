using UnityEngine;

/// <summary>
/// Separate, treasure-unlocked challenge state. It never changes campaign checkpoints or lives.
/// </summary>
public static class SecretBonusLevelMode
{
    public const string SceneName = "Secret Bonus";
    public const int ThemeLevel = 3;
    public const int CoinGoal = 12;
    public const float DurationSeconds = 90f;

    private const string HighScoreKey = "CoinCollector_SecretBonusHighScore";

    public static bool IsActive { get; private set; }
    public static bool IsUnlocked => PlayerMetaProgress.RareGemsCollected > 0;
    public static float TimeRemaining { get; private set; }
    public static int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);

    public static void Begin()
    {
        IsActive = true;
        TimeRemaining = DurationSeconds;
    }

    public static void Advance(float deltaTime)
    {
        if (IsActive)
        {
            TimeRemaining = Mathf.Max(0f, TimeRemaining - Mathf.Max(0f, deltaTime));
        }
    }

    public static void SaveScore(int score)
    {
        int safeScore = Mathf.Max(0, score);
        if (safeScore > HighScore)
        {
            PlayerPrefs.SetInt(HighScoreKey, safeScore);
            PlayerPrefs.Save();
        }
    }

    public static void Exit()
    {
        IsActive = false;
        TimeRemaining = 0f;
    }

    public static void ResetRecord()
    {
        PlayerPrefs.DeleteKey(HighScoreKey);
        PlayerPrefs.Save();
    }
}
