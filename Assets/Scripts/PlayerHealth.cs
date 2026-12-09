using UnityEngine;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    [Header("Damage protection")]
    [SerializeField] private float spawnProtectionDuration = 2f;
    [SerializeField] private float damageCooldown = 1.2f;

    public int health = 3;
    public int maximumHealth = GameProgress.MaximumLives;
    public TextMeshProUGUI healthText;
    public GameObject gameOverText;

    private float damageAllowedAt;

    private void Awake()
    {
        damageAllowedAt = Time.time + Mathf.Max(0f, spawnProtectionDuration);
    }

    void Start()
    {
        PlayerPreferences.Apply();
        if (SecretBonusLevelMode.IsActive)
        {
            health = GameProgress.StartingLives;
        }
        else if (!SurvivalMode.IsActive && GameProgress.HasCampaignInProgress)
        {
            health = GameProgress.CampaignLives;
        }
        health = Mathf.Clamp(health, 0, maximumHealth);
        if (!SurvivalMode.IsActive && !SecretBonusLevelMode.IsActive)
        {
            GameProgress.SaveCampaignLives(health);
        }
        UpdateHealth();

        if (gameOverText != null)
        {
            gameOverText.SetActive(false);
        }
    }

    public void TakeDamage()
    {
        PlayerPowerUps activePowerUps = GetComponent<PlayerPowerUps>();
        if (activePowerUps != null && activePowerUps.ShieldActive)
        {
            return;
        }

        if (health > 0 && Time.time >= damageAllowedAt)
        {
            damageAllowedAt = Time.time + Mathf.Max(0f, damageCooldown);
            health--;
            if (!SecretBonusLevelMode.IsActive)
            {
                PlayerMetaProgress.RecordLifeLost();
            }
            if (!SurvivalMode.IsActive && !SecretBonusLevelMode.IsActive)
            {
                GameProgress.SaveCampaignLives(health);
            }
            UpdateHealth();
            GameAudioFeedback.PlayDamage();

            Debug.Log("Player took damage! Health: " + health);

            if (health == 0)
            {
                Debug.Log("GAME OVER!");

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

                    gameObject.SetActive(false);
                    Time.timeScale = 0f;
                }
            }
        }
    }

    public bool AddExtraLife()
    {
        if (health >= maximumHealth)
        {
            return false;
        }

        health++;
        if (!SurvivalMode.IsActive && !SecretBonusLevelMode.IsActive)
        {
            GameProgress.SaveCampaignLives(health);
        }
        UpdateHealth();
        return true;
    }

    void UpdateHealth()
    {
        if (healthText != null)
        {
            healthText.richText = true;
            healthText.text = "<color=#FF5964>" + new string('♥', Mathf.Clamp(health, 0, maximumHealth)) +
                "</color><color=#71808C>" + new string('♥', Mathf.Clamp(maximumHealth - health, 0, maximumHealth)) + "</color>";
        }
    }
}
