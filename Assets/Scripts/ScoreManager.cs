using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{
    public static int totalScore = 0;
    public static bool ResumeCampaignOnLoad = false;

    public int score = 0;

    [Header("UI Settings")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI highScoreText;
    public GameObject winText;

    [Header("Level Settings")]
    public int coinsToWin = 10;

    private GameTimer gameTimer;
    private GameEndScreen endScreen;
    private TextMeshProUGUI coinProgressText;
    private int currentLevel;
    private int levelCoinsCollected;
    private int pendingBossScoreReward;
    private int pendingBossCoinReward;
    private bool bossRequired;
    private bool bossDefeated;
    private bool gameFinished;

    private void Awake()
    {
        Time.timeScale = 1f;
        PlayerPreferences.Apply();
    }

    private void Start()
    {
        currentLevel = SurvivalMode.IsActive ? 1 : SecretBonusLevelMode.IsActive
            ? SecretBonusLevelMode.ThemeLevel
            : GameProgress.LevelForScene(SceneManager.GetActiveScene().name);

        if (SurvivalMode.IsActive || SecretBonusLevelMode.IsActive)
        {
            totalScore = 0;
        }
        else if (ResumeCampaignOnLoad)
        {
            totalScore = GameProgress.CampaignScore;
        }
        else if (currentLevel == 1)
        {
            totalScore = 0;
            GameProgress.BeginNewCampaign();
        }
        else if (!GameProgress.HasCampaignInProgress)
        {
            GameProgress.BeginCampaignAtLevel(currentLevel, totalScore);
        }

        ResumeCampaignOnLoad = false;
        score = totalScore;
        levelCoinsCollected = 0;
        if (SecretBonusLevelMode.IsActive)
        {
            coinsToWin = SecretBonusLevelMode.CoinGoal;
        }
        bossRequired = CampaignLevelCatalog.IsBossLevel(currentLevel);
        bossDefeated = !bossRequired;
        gameFinished = false;
        PlayerMetaProgress.BeginLevelRun();
        gameTimer = GetComponent<GameTimer>();

        if (winText != null)
        {
            winText.SetActive(false);
        }

        if (gameTimer != null && gameTimer.gameOverText != null)
        {
            gameTimer.gameOverText.SetActive(false);
        }

        EnsureHighScoreText();
        EnsureCoinProgressText();
        InitializeEndScreen();
        if (!SurvivalMode.IsActive && !SecretBonusLevelMode.IsActive)
        {
            GameProgress.SaveCampaignProgress(currentLevel, score);
        }

        UpdateScore();
        UpdateHighScore();
    }

    public void AddScore()
    {
        if (gameFinished || (gameTimer != null && gameTimer.timeRemaining <= 0f))
        {
            return;
        }

        score++;
        levelCoinsCollected++;
        totalScore = score;
        PlayerWallet.AddCoins(1);
        PlayerMetaProgress.RecordCoinCollected();

        UpdateScore();
        if (SurvivalMode.IsActive)
        {
            SurvivalMode.SaveScore(score);
        }
        else if (SecretBonusLevelMode.IsActive)
        {
            SecretBonusLevelMode.SaveScore(score);
        }
        else
        {
            SaveHighScore();
        }
        UpdateHighScore();
        if (!SurvivalMode.IsActive && !SecretBonusLevelMode.IsActive)
        {
            GameProgress.SaveCampaignProgress(currentLevel, score);
        }

        TryCompleteLevel();
    }

    public void RegisterBossDefeated(int scoreReward, int coinReward, int defeatedBossLevel = 0)
    {
        if (gameFinished)
        {
            return;
        }

        if (SurvivalMode.IsActive)
        {
            int bossLevel = CampaignLevelCatalog.ClampLevel(defeatedBossLevel);
            PlayerMetaProgress.RecordBossDefeated(bossLevel);
            SurvivalMode.RecordKill();
            score += Mathf.Max(0, scoreReward);
            totalScore = score;
            PlayerWallet.AddCoins(Mathf.Max(0, coinReward));
            SurvivalMode.SaveScore(score);
            UpdateScore();
            UpdateHighScore();
            return;
        }

        if (!bossRequired || bossDefeated)
        {
            return;
        }

        bossDefeated = true;
        PlayerMetaProgress.RecordBossDefeated(currentLevel);
        pendingBossScoreReward = Mathf.Max(0, scoreReward);
        pendingBossCoinReward = Mathf.Max(0, coinReward);
        UpdateScore();
        TryCompleteLevel();
    }

    public void RegisterSurvivalKill()
    {
        if (!SurvivalMode.IsActive || gameFinished)
        {
            return;
        }

        SurvivalMode.RecordKill();
        score += 10;
        totalScore = score;
        SurvivalMode.SaveScore(score);
        UpdateScore();
        UpdateHighScore();
    }

    private void TryCompleteLevel()
    {
        if (SurvivalMode.IsActive || gameFinished || levelCoinsCollected < coinsToWin || (bossRequired && !bossDefeated))
        {
            return;
        }

        CompleteLevel();
    }

    private void GrantBossRewardOnce()
    {
        if (!bossRequired || !bossDefeated || GameProgress.IsLevelCompleted(currentLevel))
        {
            return;
        }

        score += pendingBossScoreReward;
        totalScore = score;
        PlayerWallet.AddCoins(pendingBossCoinReward);
        pendingBossScoreReward = 0;
        pendingBossCoinReward = 0;
        UpdateScore();
        SaveHighScore();
        UpdateHighScore();
    }

    private void CompleteLevel()
    {
        if (gameFinished)
        {
            return;
        }

        if (SecretBonusLevelMode.IsActive)
        {
            CompleteSecretBonusLevel();
            return;
        }

        if (gameTimer != null)
        {
            gameTimer.StopTimer();
        }

        GrantBossRewardOnce();
        if (!SurvivalMode.IsActive)
        {
            GameProgress.SaveCampaignProgress(currentLevel, score);
        }

        if (currentLevel >= CampaignLevelCatalog.LevelCount)
        {
            GameProgress.MarkLevelCompleted(currentLevel);
            PlayerMetaProgress.RecordNoDamageLevelClear();
            PlayerMetaProgress.RecordLevelCleared(currentLevel);
            EndGame(true);
            return;
        }

        GameAudioFeedback.PlayLevelComplete();
        gameFinished = true;
        int nextLevel = currentLevel + 1;
        GameProgress.UnlockNextLevel(currentLevel, score);
        PlayerMetaProgress.RecordNoDamageLevelClear();
        PlayerMetaProgress.RecordLevelCleared(currentLevel);
        GameObject player = GameObject.Find("Player");
        if (player != null) player.SetActive(false);
        Time.timeScale = 0f;
        if (endScreen != null)
        {
            endScreen.ShowLevelComplete(currentLevel, nextLevel, score, GetHighScore());
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameProgress.SceneForLevel(nextLevel));
        }
    }

    private void CompleteSecretBonusLevel()
    {
        if (gameFinished)
        {
            return;
        }

        if (gameTimer != null)
        {
            gameTimer.StopTimer();
        }

        gameFinished = true;
        SecretBonusLevelMode.SaveScore(score);
        PlayerMetaProgress.RecordNoDamageLevelClear();
        GameAudioFeedback.PlayLevelComplete();
        GameAudioFeedback.PlayVictory();
        UpdateHighScore();
        Time.timeScale = 0f;
        if (endScreen != null)
        {
            endScreen.ShowSecretBonusResults(true, score, SecretBonusLevelMode.HighScore, levelCoinsCollected);
        }
    }

    public void EndGame(bool victory)
    {
        if (gameFinished)
        {
            return;
        }

        gameFinished = true;
        if (victory)
        {
            GameAudioFeedback.PlayVictory();
        }
        else
        {
            GameAudioFeedback.PlayGameOver();
        }
        if (gameTimer != null)
        {
            gameTimer.StopTimer();
        }

        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            player.SetActive(false);
        }

        if (SurvivalMode.IsActive)
        {
            SurvivalMode.SaveScore(score);
        }
        else if (SecretBonusLevelMode.IsActive)
        {
            SecretBonusLevelMode.SaveScore(score);
        }
        else
        {
            GameProgress.EndCampaign();
        }
        Time.timeScale = 0f;
        if (!SurvivalMode.IsActive)
        {
            SaveHighScore();
        }
        UpdateHighScore();

        if (endScreen != null)
        {
            if (SecretBonusLevelMode.IsActive)
            {
                endScreen.ShowSecretBonusResults(victory, score, SecretBonusLevelMode.HighScore, levelCoinsCollected);
            }
            else if (victory)
            {
                endScreen.ShowVictory(score, GetHighScore());
            }
            else if (SurvivalMode.IsActive)
            {
                endScreen.ShowSurvivalResults(score, SurvivalMode.HighScore);
            }
            else
            {
                endScreen.ShowGameOver(score);
            }
        }
        else if (winText != null && victory)
        {
            winText.SetActive(true);
        }
    }

    private void EnsureHighScoreText()
    {
        if (highScoreText == null)
        {
            GameObject existing = GameObject.Find("HighScoreText");
            if (existing != null)
            {
                highScoreText = existing.GetComponent<TextMeshProUGUI>();
            }
        }

        if (highScoreText != null)
        {
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        highScoreText = RuntimeUI.CreateText(
            canvas.transform,
            "HighScoreText",
            string.Empty,
            Vector2.zero,
            new Vector2(320f, 48f),
            24f,
            TextAlignmentOptions.Right
        );

        RectTransform rect = highScoreText.rectTransform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(40f, 20f);
    }

    private void EnsureCoinProgressText()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        Transform existing = canvas.transform.Find("CoinProgressText");
        if (existing != null)
        {
            coinProgressText = existing.GetComponent<TextMeshProUGUI>();
        }
        else
        {
            coinProgressText = RuntimeUI.CreateText(canvas.transform, "CoinProgressText", string.Empty,
                Vector2.zero, new Vector2(315f, 25f), 16f, TextAlignmentOptions.Left);
        }

        if (coinProgressText == null)
        {
            return;
        }

        RectTransform rect = coinProgressText.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(55f, -96f);
        rect.sizeDelta = new Vector2(315f, 25f);
        coinProgressText.fontSize = 16f;
        coinProgressText.enableAutoSizing = true;
        coinProgressText.fontSizeMin = 13f;
        coinProgressText.fontSizeMax = 16f;
        coinProgressText.fontStyle = FontStyles.Bold;
        coinProgressText.color = new Color(0.98f, 0.91f, 0.69f);
        coinProgressText.outlineWidth = 0.14f;
        coinProgressText.outlineColor = new Color(0.02f, 0.035f, 0.045f, 0.95f);
        coinProgressText.raycastTarget = false;
    }

    private void InitializeEndScreen()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("ScoreManager could not find a Canvas for the end screen.");
            return;
        }

        endScreen = canvas.GetComponent<GameEndScreen>();
        if (endScreen == null)
        {
            endScreen = canvas.gameObject.AddComponent<GameEndScreen>();
        }

        endScreen.Initialize(this);
    }

    private void UpdateScore()
    {
        if (scoreText != null)
        {
            scoreText.text = "SCORE  " + score;
        }

        if (coinProgressText != null)
        {
            int collectedThisLevel = Mathf.Clamp(levelCoinsCollected, 0, Mathf.Max(1, coinsToWin));
            string objectiveLabel = SecretBonusLevelMode.IsActive ? "BONUS COINS  " : "LEVEL COINS  ";
            coinProgressText.text = objectiveLabel + collectedThisLevel + " / " + coinsToWin;
        }
    }

    private void SaveHighScore()
    {
        if (SecretBonusLevelMode.IsActive)
        {
            SecretBonusLevelMode.SaveScore(score);
            return;
        }

        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (score > highScore)
        {
            PlayerPrefs.SetInt("HighScore", score);
            PlayerPrefs.Save();
        }
    }

    private void UpdateHighScore()
    {
        if (highScoreText != null)
        {
            highScoreText.text = "BEST  " + GetHighScore();
        }
    }

    public int GetHighScore()
    {
        if (SurvivalMode.IsActive) return SurvivalMode.HighScore;
        if (SecretBonusLevelMode.IsActive) return SecretBonusLevelMode.HighScore;
        return PlayerPrefs.GetInt("HighScore", 0);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        totalScore = 0;
        ResumeCampaignOnLoad = false;
        if (SecretBonusLevelMode.IsActive)
        {
            SecretBonusLevelMode.Begin();
            SceneManager.LoadScene(SecretBonusLevelMode.SceneName);
            return;
        }
        if (SurvivalMode.IsActive)
        {
            SurvivalMode.Begin();
            SceneManager.LoadScene("Level 1");
            return;
        }
        GameProgress.BeginNewCampaign();
        SceneManager.LoadScene("Level 1");
    }

    public void ContinueToNextLevel()
    {
        if (!gameFinished || currentLevel >= CampaignLevelCatalog.LevelCount || SecretBonusLevelMode.IsActive)
        {
            return;
        }

        Time.timeScale = 1f;
        totalScore = score;
        ResumeCampaignOnLoad = true;
        SceneManager.LoadScene(GameProgress.SceneForLevel(currentLevel + 1));
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SurvivalMode.Exit();
        SecretBonusLevelMode.Exit();
        SceneManager.LoadScene("MainMenu");
    }
}
