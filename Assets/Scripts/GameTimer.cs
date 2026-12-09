using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    public float timeRemaining = 60f;
    public TextMeshProUGUI timerText;
    public GameObject gameOverText;
    public GameObject player;

    private bool timerRunning = true;

    void Start()
    {
        PlayerPreferences.Apply();
        UpdateTimerText();
    }

    void Update()
    {
        if (!timerRunning)
        {
            return;
        }

        if (SurvivalMode.IsActive)
        {
            SurvivalMode.Advance(Time.deltaTime);
            UpdateTimerText();
            return;
        }

        if (SecretBonusLevelMode.IsActive)
        {
            SecretBonusLevelMode.Advance(Time.deltaTime);
            if (SecretBonusLevelMode.TimeRemaining <= 0f)
            {
                ScoreManager scoreManager = FindFirstObjectByType<ScoreManager>();
                if (scoreManager != null)
                {
                    scoreManager.EndGame(false);
                }
                else
                {
                    timerRunning = false;
                    Time.timeScale = 0f;
                }
            }

            UpdateTimerText();
            return;
        }

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0)
        {
            timeRemaining = 0;
            timerRunning = false;

            ScoreManager scoreManager = FindFirstObjectByType<ScoreManager>();
            if (scoreManager != null)
            {
                scoreManager.EndGame(false);
            }
            else
            {
                if (gameOverText != null)
                {
                    gameOverText.SetActive(true);
                }

                if (player != null)
                {
                    player.SetActive(false);
                }

                Time.timeScale = 0f;
            }
        }

        UpdateTimerText();
    }

    void UpdateTimerText()
    {
        if (timerText != null)
        {
            if (SurvivalMode.IsActive)
            {
                int elapsed = Mathf.FloorToInt(SurvivalMode.ElapsedSeconds);
                timerText.text = "SURVIVAL  " + (elapsed / 60).ToString("00") + ":" + (elapsed % 60).ToString("00");
            }
            else if (SecretBonusLevelMode.IsActive)
            {
                int remaining = Mathf.CeilToInt(SecretBonusLevelMode.TimeRemaining);
                timerText.text = "BONUS  " + (remaining / 60).ToString("00") + ":" + (remaining % 60).ToString("00");
            }
            else
            {
                timerText.text = "TIME  " + Mathf.CeilToInt(timeRemaining) + " SEC";
            }
        }
    }

    public void StopTimer()
    {
        timerRunning = false;
    }
}
