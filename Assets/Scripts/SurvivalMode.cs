using UnityEngine;

/// <summary>Ephemeral run state for Survival. It deliberately never edits campaign progress.</summary>
public static class SurvivalMode
{
    private const string HighScoreKey = "CoinCollector_SurvivalHighScore";

    public static bool IsActive { get; private set; }
    public static float ElapsedSeconds { get; private set; }
    public static int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);
    public static int WaveNumber { get; private set; }
    public static int KillsThisRun { get; private set; }

    public static void Begin()
    {
        IsActive = true;
        ElapsedSeconds = 0f;
        WaveNumber = 1;
        KillsThisRun = 0;
    }

    public static void Advance(float deltaTime)
    {
        if (IsActive && deltaTime > 0f)
        {
            ElapsedSeconds += deltaTime;
        }
    }

    public static void SetWave(int wave) => WaveNumber = Mathf.Max(1, wave);

    public static void RecordKill() => KillsThisRun++;

    public static void SaveScore(int score)
    {
        if (score > HighScore)
        {
            PlayerPrefs.SetInt(HighScoreKey, score);
            PlayerPrefs.Save();
        }
    }

    public static void ResetRecord()
    {
        PlayerPrefs.DeleteKey(HighScoreKey);
        PlayerPrefs.Save();
    }

    public static void Exit()
    {
        IsActive = false;
        ElapsedSeconds = 0f;
        WaveNumber = 0;
        KillsThisRun = 0;
    }
}
