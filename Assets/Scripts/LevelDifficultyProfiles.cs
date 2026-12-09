using UnityEngine;

public enum LevelDifficulty
{
    Easy,
    Normal,
    Hard,
    Nightmare
}

public struct LevelDifficultyProfile
{
    public LevelDifficulty Difficulty;
    public int CoinGoal;
    public float TimerSeconds;
    public float ObstacleSpeed;
    public float ObstacleDirectionInterval;
    public float ObstacleRespawnDelay;

    public LevelDifficultyProfile(LevelDifficulty difficulty, int coinGoal, float timerSeconds,
        float obstacleSpeed, float directionInterval, float respawnDelay)
    {
        Difficulty = difficulty;
        CoinGoal = coinGoal;
        TimerSeconds = timerSeconds;
        ObstacleSpeed = obstacleSpeed;
        ObstacleDirectionInterval = directionInterval;
        ObstacleRespawnDelay = respawnDelay;
    }
}

/// <summary>Central difficulty tuning shared by all 15 campaign scenes.</summary>
public static class LevelDifficultyProfiles
{
    public static LevelDifficultyProfile ForLevel(int level, LevelDifficulty selectedDifficulty)
    {
        int clampedLevel = CampaignLevelCatalog.ClampLevel(level);
        int coinGoal = BaseCoinGoal(clampedLevel);
        float speed = BaseObstacleSpeed(clampedLevel);
        float directionInterval = BaseDirectionInterval(clampedLevel);
        float respawnDelay = BaseRespawnDelay(clampedLevel);
        float timerSeconds = 60f;

        switch (selectedDifficulty)
        {
            case LevelDifficulty.Easy:
                speed *= 0.78f;
                directionInterval *= 1.12f;
                respawnDelay *= 1.2f;
                break;
            case LevelDifficulty.Hard:
                speed *= 1.22f;
                directionInterval *= 0.82f;
                respawnDelay *= 0.82f;
                break;
            case LevelDifficulty.Nightmare:
                speed *= 1.42f;
                directionInterval *= 0.68f;
                respawnDelay *= 0.68f;
                timerSeconds = 50f;
                break;
        }

        return new LevelDifficultyProfile(selectedDifficulty, coinGoal, timerSeconds,
            speed, directionInterval, respawnDelay);
    }

    public static void Apply(int level, LevelDifficulty selectedDifficulty, bool setTimer = true)
    {
        LevelDifficultyProfile profile = ForLevel(level, selectedDifficulty);

        ScoreManager score = Object.FindFirstObjectByType<ScoreManager>();
        if (score != null)
        {
            score.coinsToWin = profile.CoinGoal;
        }

        GameTimer timer = Object.FindFirstObjectByType<GameTimer>();
        if (timer != null && setTimer)
        {
            timer.timeRemaining = profile.TimerSeconds;
        }

        ObstacleMovement[] movingObstacles = Object.FindObjectsByType<ObstacleMovement>(FindObjectsSortMode.None);
        for (int i = 0; i < movingObstacles.Length; i++)
        {
            movingObstacles[i].moveSpeed = profile.ObstacleSpeed;
            movingObstacles[i].changeDirectionTime = profile.ObstacleDirectionInterval;
        }

        ObstacleRespawn[] respawningObstacles = Object.FindObjectsByType<ObstacleRespawn>(FindObjectsSortMode.None);
        for (int i = 0; i < respawningObstacles.Length; i++)
        {
            respawningObstacles[i].respawnDelay = profile.ObstacleRespawnDelay;
        }
    }

    private static int BaseCoinGoal(int level)
    {
        if (level == 1) return 10;
        if (level == 2) return 15;
        if (level == 3) return 20;
        return 20 + Mathf.CeilToInt((level - 3) * 0.9f);
    }

    private static float BaseObstacleSpeed(int level)
    {
        if (level == 1) return 0.72f;
        if (level == 2) return 1f;
        if (level == 3) return 1.25f;
        return Mathf.Lerp(1.05f, 1.45f, Mathf.InverseLerp(4f, CampaignLevelCatalog.LevelCount, level));
    }

    private static float BaseDirectionInterval(int level)
    {
        if (level == 1) return 3.5f;
        if (level == 2) return 3f;
        if (level == 3) return 2.4f;
        return Mathf.Lerp(2.3f, 1.7f, Mathf.InverseLerp(4f, CampaignLevelCatalog.LevelCount, level));
    }

    private static float BaseRespawnDelay(int level)
    {
        if (level == 1) return 2.5f;
        if (level == 2) return 2f;
        if (level == 3) return 1.7f;
        return Mathf.Lerp(1.65f, 1.2f, Mathf.InverseLerp(4f, CampaignLevelCatalog.LevelCount, level));
    }
}
