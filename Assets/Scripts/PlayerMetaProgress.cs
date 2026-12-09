using UnityEngine;

/// <summary>Persistent profile stats, collection discoveries, achievements, and fair-play menu upgrades.</summary>
public static class PlayerMetaProgress
{
    public const int UpgradeCount = 7;
    public const int RareGemCoinBonus = 50;

    private const string CoinsCollectedKey = "CoinCollector_MetaCoinsCollected";
    private const string MonstersDefeatedKey = "CoinCollector_MetaMonstersDefeated";
    private const string PowerUpsCollectedKey = "CoinCollector_MetaPowerUpsCollected";
    private const string NoDamageClearsKey = "CoinCollector_MetaNoDamageClears";
    private const string TreasuresFoundKey = "CoinCollector_MetaTreasuresFound";
    private const string RareGemsCollectedKey = "CoinCollector_MetaRareGemsCollected";
    private const string PowerUpMaskKey = "CoinCollector_MetaPowerUpMask";
    private const string BossMaskKey = "CoinCollector_MetaBossMask";
    private const string EnemyMaskKey = "CoinCollector_MetaEnemyMask";

    private static readonly string[] UpgradeKeys =
    {
        "CoinCollector_Upgrade_SpeedBoots",
        "CoinCollector_Upgrade_WeaponCore",
        "CoinCollector_Upgrade_PowerupDuration",
        "CoinCollector_Upgrade_RapidTrigger",
        "CoinCollector_Upgrade_LongRangeBarrel",
        "CoinCollector_Upgrade_TwinVolley",
        "CoinCollector_Upgrade_HeartReserve"
    };

    private static readonly string[] AchievementKeys =
    {
        "CoinCollector_Achievement_FirstCoin",
        "CoinCollector_Achievement_CoinCollector",
        "CoinCollector_Achievement_MonsterBreaker",
        "CoinCollector_Achievement_Survivor",
        "CoinCollector_Achievement_BossSlayer",
        "CoinCollector_Achievement_TreasureHunter",
        "CoinCollector_Achievement_CampaignChampion"
    };

    private static readonly string[] AchievementNames =
    {
        "FIRST BLOOD",
        "COIN COLLECTOR",
        "MONSTER HUNTER",
        "SURVIVOR",
        "BOSS SLAYER",
        "TREASURE HUNTER",
        "CAMPAIGN CHAMPION"
    };

    private static readonly string[] AchievementDescriptions =
    {
        "Defeat your first monster.",
        "Collect 100 coins over all runs.",
        "Defeat 50 monsters over all runs.",
        "Complete a campaign level without losing a life.",
        "Defeat your first world boss.",
        "Find a hidden treasure chest.",
        "Complete all 15 campaign levels."
    };

    private static readonly int[] AchievementRewards = { 25, 100, 150, 75, 150, 100, 500 };
    private static readonly int[] UpgradeBaseCosts = { 100, 150, 125, 175, 150, 250, 200 };
    private static bool lifeLostThisLevel;

    public static int CoinsCollected => PlayerPrefs.GetInt(CoinsCollectedKey, 0);
    public static int MonstersDefeated => PlayerPrefs.GetInt(MonstersDefeatedKey, 0);
    public static int PowerUpsCollected => PlayerPrefs.GetInt(PowerUpsCollectedKey, 0);
    public static int RareGemsCollected => PlayerPrefs.GetInt(RareGemsCollectedKey, 0);
    public static float MovementSpeedBonus => UpgradeLevel(0) * 0.25f;
    public static float ProjectileForceBonus => UpgradeLevel(1) * 2f;
    public static float ProjectileDamageBonus => UpgradeLevel(1) * 2f;
    public static float PowerUpDuration => 8f + UpgradeLevel(2);
    public static float RapidFireIntervalReduction => UpgradeLevel(3) * 0.025f;
    public static float ProjectileLifetimeBonus => UpgradeLevel(4) * 0.5f;
    public static int TwinVolleyRank => UpgradeLevel(5);
    public static int StartingLivesBonus => Mathf.Min(2, UpgradeLevel(6));

    public static int AchievementCount => AchievementKeys.Length;

    public static string AchievementName(int index) => AchievementNames[Mathf.Clamp(index, 0, AchievementNames.Length - 1)];
    public static string AchievementDescription(int index) => AchievementDescriptions[Mathf.Clamp(index, 0, AchievementDescriptions.Length - 1)];
    public static int AchievementReward(int index) => AchievementRewards[Mathf.Clamp(index, 0, AchievementRewards.Length - 1)];

    public static bool IsAchievementUnlocked(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, AchievementKeys.Length - 1);
        EvaluateAchievements();
        return PlayerPrefs.GetInt(AchievementKeys[safeIndex], 0) == 1;
    }

    public static void RecordCoinCollected()
    {
        Increment(CoinsCollectedKey);
        EvaluateAchievements();
    }

    public static void RecordMonsterDefeated()
    {
        Increment(MonstersDefeatedKey);
        EvaluateAchievements();
    }

    public static void RecordMonsterDefeated(MonsterEnemyType type)
    {
        RecordMonsterDefeated();
        int mask = PlayerPrefs.GetInt(EnemyMaskKey, 0) | (1 << (int)type);
        PlayerPrefs.SetInt(EnemyMaskKey, mask);
        PlayerPrefs.Save();
    }

    public static bool HasDefeatedEnemy(int index)
    {
        int mask = PlayerPrefs.GetInt(EnemyMaskKey, 0);
        return (mask & (1 << Mathf.Clamp(index, 0, 5))) != 0;
    }

    public static void RecordBossDefeated(int level)
    {
        RecordMonsterDefeated();
        if (CampaignLevelCatalog.IsBossLevel(level))
        {
            int worldIndex = CampaignLevelCatalog.WorldIndex(level);
            int mask = PlayerPrefs.GetInt(BossMaskKey, 0) | (1 << worldIndex);
            PlayerPrefs.SetInt(BossMaskKey, mask);
            PlayerPrefs.Save();
            EvaluateAchievements();
        }
    }

    public static void RecordPowerUpCollected(PowerUpType type)
    {
        Increment(PowerUpsCollectedKey);
        int mask = PlayerPrefs.GetInt(PowerUpMaskKey, 0) | (1 << (int)type);
        PlayerPrefs.SetInt(PowerUpMaskKey, mask);
        PlayerPrefs.Save();
        EvaluateAchievements();
    }

    public static bool HasDiscoveredPowerUp(int index)
    {
        int mask = PlayerPrefs.GetInt(PowerUpMaskKey, 0);
        return (mask & (1 << Mathf.Clamp(index, 0, 5))) != 0;
    }

    public static bool HasDefeatedWorldBoss(int worldIndex)
    {
        int mask = PlayerPrefs.GetInt(BossMaskKey, 0);
        return (mask & (1 << Mathf.Clamp(worldIndex, 0, CampaignLevelCatalog.WorldCount - 1))) != 0;
    }

    public static void RecordLevelCleared(int level)
    {
        EvaluateAchievements();
    }

    public static void BeginLevelRun()
    {
        lifeLostThisLevel = false;
    }

    public static void RecordLifeLost()
    {
        lifeLostThisLevel = true;
    }

    public static void RecordNoDamageLevelClear()
    {
        if (!lifeLostThisLevel)
        {
            Increment(NoDamageClearsKey);
            EvaluateAchievements();
        }
    }

    public static bool TryFindTreasure(int level, int reward)
    {
        int safeLevel = CampaignLevelCatalog.ClampLevel(level);
        string key = "CoinCollector_TreasureClaimed_L" + safeLevel;
        if (PlayerPrefs.GetInt(key, 0) == 1)
        {
            return false;
        }

        PlayerPrefs.SetInt(key, 1);
        Increment(TreasuresFoundKey);
        Increment(RareGemsCollectedKey);
        PlayerWallet.AddCoins(Mathf.Max(0, reward) + RareGemCoinBonus);
        EvaluateAchievements();
        PlayerPrefs.Save();
        return true;
    }

    public static bool HasFoundTreasure(int level)
    {
        return PlayerPrefs.GetInt("CoinCollector_TreasureClaimed_L" + CampaignLevelCatalog.ClampLevel(level), 0) == 1;
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(CoinsCollectedKey);
        PlayerPrefs.DeleteKey(MonstersDefeatedKey);
        PlayerPrefs.DeleteKey(PowerUpsCollectedKey);
        PlayerPrefs.DeleteKey(NoDamageClearsKey);
        PlayerPrefs.DeleteKey(TreasuresFoundKey);
        PlayerPrefs.DeleteKey(RareGemsCollectedKey);
        PlayerPrefs.DeleteKey(PowerUpMaskKey);
        PlayerPrefs.DeleteKey(BossMaskKey);
        PlayerPrefs.DeleteKey(EnemyMaskKey);
        for (int i = 0; i < UpgradeKeys.Length; i++) PlayerPrefs.DeleteKey(UpgradeKeys[i]);
        for (int i = 0; i < AchievementKeys.Length; i++) PlayerPrefs.DeleteKey(AchievementKeys[i]);
        PlayerPrefs.DeleteKey("CoinCollector_TreasureClaimed_L3");
        PlayerPrefs.DeleteKey("CoinCollector_TreasureClaimed_L13");
        lifeLostThisLevel = false;
        PlayerPrefs.Save();
    }

    public static int UpgradeLevel(int index)
    {
        return PlayerPrefs.GetInt(UpgradeKeys[Mathf.Clamp(index, 0, UpgradeCount - 1)], 0);
    }

    public static int UpgradeCost(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, UpgradeCount - 1);
        int level = UpgradeLevel(safeIndex);
        return UpgradeBaseCosts[safeIndex] * (level + 1);
    }

    public static int UpgradeMaxRank(int index) => Mathf.Clamp(index, 0, UpgradeCount - 1) == 6 ? 2 : 3;

    public static bool IsUpgradeMaxed(int index) => UpgradeLevel(index) >= UpgradeMaxRank(index);

    public static bool TryPurchaseUpgrade(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, UpgradeCount - 1);
        if (IsUpgradeMaxed(safeIndex) || !PlayerWallet.TrySpendCoins(UpgradeCost(safeIndex)))
        {
            return false;
        }

        PlayerPrefs.SetInt(UpgradeKeys[safeIndex], UpgradeLevel(safeIndex) + 1);
        PlayerPrefs.Save();
        return true;
    }

    private static void Increment(string key)
    {
        int current = PlayerPrefs.GetInt(key, 0);
        PlayerPrefs.SetInt(key, current < int.MaxValue ? current + 1 : int.MaxValue);
        PlayerPrefs.Save();
    }

    private static void EvaluateAchievements()
    {
        bool[] reached =
        {
            MonstersDefeated >= 1,
            CoinsCollected >= 100,
            MonstersDefeated >= 50,
            PlayerPrefs.GetInt(NoDamageClearsKey, 0) >= 1,
            PlayerPrefs.GetInt(BossMaskKey, 0) != 0,
            PlayerPrefs.GetInt(TreasuresFoundKey, 0) >= 1,
            GameProgress.IsLevelCompleted(CampaignLevelCatalog.LevelCount)
        };

        for (int i = 0; i < reached.Length; i++)
        {
            if (!reached[i] || PlayerPrefs.GetInt(AchievementKeys[i], 0) == 1)
            {
                continue;
            }

            PlayerPrefs.SetInt(AchievementKeys[i], 1);
            PlayerWallet.AddCoins(AchievementRewards[i]);
            Debug.Log("Achievement unlocked: " + AchievementNames[i] + " (" + AchievementRewards[i] + " coins)");
        }
        PlayerPrefs.Save();
    }
}
