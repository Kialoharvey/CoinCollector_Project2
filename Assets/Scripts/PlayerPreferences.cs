using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads and applies preferences shared by the menu and gameplay scenes.
/// These keys are separate from the existing HighScore PlayerPrefs key.
/// </summary>
public static class PlayerPreferences
{
    private const string MusicVolumeKey = "CoinCollector_MusicVolume";
    private const string SoundVolumeKey = "CoinCollector_SoundVolume";
    private const string FullscreenKey = "CoinCollector_Fullscreen";
    private const string EasierControlsKey = "CoinCollector_EasierControls";
    private const string CharacterKey = "CoinCollector_SelectedCharacter";
    private const string UnlockedCharactersKey = "CoinCollector_UnlockedCharacters";
    private const string DifficultyKey = "CoinCollector_Difficulty";
    private const string MouseSensitivityKey = "CoinCollector_MouseSensitivity";
    private const string InvertMouseYKey = "CoinCollector_InvertMouseY";
    private const string ControlsGuideSeenKey = "CoinCollector_ControlsGuideSeen";
    private const string GraphicsQualityKey = "CoinCollector_GraphicsQuality";
    private const string SelectedSkinKey = "CoinCollector_SelectedSkin";
    private const string UnlockedSkinsKey = "CoinCollector_UnlockedSkins";

    public const int SkinCount = 4;
    public const int CharacterCount = 4;
    public const int GloomCyclopsUnlockCost = 400;
    private static readonly int[] SkinCosts = { 0, 150, 300, 450 };
    private static readonly string[] SkinNames = { "Classic", "Jungle Crown", "Lava Armor", "Moonlight Halo" };

    private static readonly Dictionary<AudioSource, float> OriginalMusicVolumes =
        new Dictionary<AudioSource, float>();

    public static float MusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
    public static float SoundVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SoundVolumeKey, 1f));
    public static bool EasierControls => PlayerPrefs.GetInt(EasierControlsKey, 0) == 1;
    public static float MouseSensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(MouseSensitivityKey, 2.8f), 0.5f, 6f);
    public static bool InvertMouseY => PlayerPrefs.GetInt(InvertMouseYKey, 0) == 1;
    public static bool ControlsGuideSeen => PlayerPrefs.GetInt(ControlsGuideSeenKey, 0) == 1;
    public static int GraphicsQualityLevel => Mathf.Clamp(
        PlayerPrefs.GetInt(GraphicsQualityKey, QualitySettings.GetQualityLevel()),
        0, Mathf.Max(0, QualitySettings.names.Length - 1));
    public static string GraphicsQualityName => QualitySettings.names.Length > 0
        ? QualitySettings.names[GraphicsQualityLevel]
        : "Default";
    public static int SelectedCharacter
    {
        get
        {
            int selected = Mathf.Clamp(PlayerPrefs.GetInt(CharacterKey, 0), 0, CharacterCount - 1);
            return IsCharacterUnlocked(selected) ? selected : 0;
        }
    }
    public static int SelectedSkin => IsSkinUnlocked(PlayerPrefs.GetInt(SelectedSkinKey, 0))
        ? Mathf.Clamp(PlayerPrefs.GetInt(SelectedSkinKey, 0), 0, SkinCount - 1)
        : 0;
    public static LevelDifficulty Difficulty => (LevelDifficulty)Mathf.Clamp(
        PlayerPrefs.GetInt(DifficultyKey, (int)LevelDifficulty.Normal),
        (int)LevelDifficulty.Easy,
        (int)LevelDifficulty.Nightmare);

    public static bool Fullscreen
    {
        get
        {
            return PlayerPrefs.HasKey(FullscreenKey)
                ? PlayerPrefs.GetInt(FullscreenKey, 0) == 1
                : Screen.fullScreen;
        }
    }

    public static void Apply()
    {
        ApplyMusicVolume();

        if (QualitySettings.GetQualityLevel() != GraphicsQualityLevel)
        {
            QualitySettings.SetQualityLevel(GraphicsQualityLevel, true);
        }

        if (Screen.fullScreen != Fullscreen)
        {
            Screen.fullScreen = Fullscreen;
        }
    }

    public static void SetMusicVolume(float value)
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    public static void SetSoundVolume(float value)
    {
        PlayerPrefs.SetFloat(SoundVolumeKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
    }

    public static void SetFullscreen(bool value)
    {
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        PlayerPrefs.Save();

        if (Screen.fullScreen != value)
        {
            Screen.fullScreen = value;
        }
    }

    public static void SetEasierControls(bool value)
    {
        PlayerPrefs.SetInt(EasierControlsKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetMouseSensitivity(float value)
    {
        PlayerPrefs.SetFloat(MouseSensitivityKey, Mathf.Clamp(value, 0.5f, 6f));
        PlayerPrefs.Save();
    }

    public static void SetInvertMouseY(bool value)
    {
        PlayerPrefs.SetInt(InvertMouseYKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetControlsGuideSeen(bool value)
    {
        PlayerPrefs.SetInt(ControlsGuideSeenKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetGraphicsQualityLevel(int value)
    {
        int level = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        PlayerPrefs.SetInt(GraphicsQualityKey, level);
        PlayerPrefs.Save();
        QualitySettings.SetQualityLevel(level, true);
    }

    public static bool IsCharacterUnlocked(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, CharacterCount - 1);
        int mask = PlayerPrefs.GetInt(UnlockedCharactersKey, 0b0111);
        return (mask & (1 << safeIndex)) != 0;
    }

    public static bool TryUnlockCharacter(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, CharacterCount - 1);
        if (IsCharacterUnlocked(safeIndex)) return true;
        if (safeIndex != 3 || !PlayerWallet.TrySpendCoins(GloomCyclopsUnlockCost)) return false;
        int mask = PlayerPrefs.GetInt(UnlockedCharactersKey, 0b0111) | (1 << safeIndex);
        PlayerPrefs.SetInt(UnlockedCharactersKey, mask);
        PlayerPrefs.Save();
        return true;
    }

    public static bool SetSelectedCharacter(int characterIndex)
    {
        int safeIndex = Mathf.Clamp(characterIndex, 0, CharacterCount - 1);
        if (!IsCharacterUnlocked(safeIndex)) return false;
        PlayerPrefs.SetInt(CharacterKey, safeIndex);
        PlayerPrefs.Save();
        return true;
    }

    public static string SkinName(int index) => SkinNames[Mathf.Clamp(index, 0, SkinCount - 1)];
    public static int SkinCost(int index) => SkinCosts[Mathf.Clamp(index, 0, SkinCount - 1)];

    public static bool IsSkinUnlocked(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, SkinCount - 1);
        int mask = PlayerPrefs.GetInt(UnlockedSkinsKey, 1);
        return safeIndex == 0 || (mask & (1 << safeIndex)) != 0;
    }

    public static bool SetSelectedSkin(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, SkinCount - 1);
        if (!IsSkinUnlocked(safeIndex)) return false;
        PlayerPrefs.SetInt(SelectedSkinKey, safeIndex);
        PlayerPrefs.Save();
        return true;
    }

    public static bool TryUnlockSkin(int index)
    {
        int safeIndex = Mathf.Clamp(index, 0, SkinCount - 1);
        if (safeIndex == 0 || IsSkinUnlocked(safeIndex)) return safeIndex == 0 || IsSkinUnlocked(safeIndex);
        if (!PlayerWallet.TrySpendCoins(SkinCost(safeIndex))) return false;
        int mask = PlayerPrefs.GetInt(UnlockedSkinsKey, 1) | (1 << safeIndex);
        PlayerPrefs.SetInt(UnlockedSkinsKey, mask);
        PlayerPrefs.Save();
        return true;
    }

    public static void ResetCosmetics()
    {
        PlayerPrefs.SetInt(SelectedSkinKey, 0);
        PlayerPrefs.SetInt(UnlockedSkinsKey, 1);
        PlayerPrefs.SetInt(CharacterKey, 0);
        PlayerPrefs.SetInt(UnlockedCharactersKey, 0b0111);
        PlayerPrefs.Save();
    }

    public static void SetDifficulty(LevelDifficulty difficulty)
    {
        int value = Mathf.Clamp((int)difficulty, (int)LevelDifficulty.Easy, (int)LevelDifficulty.Nightmare);
        PlayerPrefs.SetInt(DifficultyKey, value);
        PlayerPrefs.Save();
    }

    public static void RefreshMusicVolume()
    {
        ApplyMusicVolume();
    }

    private static void ApplyMusicVolume()
    {
        AudioSource[] sources = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);

        foreach (AudioSource source in sources)
        {
            if (source == null || !IsMusicSource(source))
            {
                continue;
            }

            if (!OriginalMusicVolumes.TryGetValue(source, out float originalVolume))
            {
                originalVolume = source.volume;
                OriginalMusicVolumes.Add(source, originalVolume);
            }

            source.volume = originalVolume * MusicVolume;
        }

        RemoveDestroyedSources();
    }

    private static bool IsMusicSource(AudioSource source)
    {
        return source.gameObject.name == "BackgroundMusic";
    }

    private static void RemoveDestroyedSources()
    {
        List<AudioSource> destroyed = null;

        foreach (AudioSource source in OriginalMusicVolumes.Keys)
        {
            if (source == null)
            {
                if (destroyed == null)
                {
                    destroyed = new List<AudioSource>();
                }

                destroyed.Add(source);
            }
        }

        if (destroyed == null)
        {
            return;
        }

        foreach (AudioSource source in destroyed)
        {
            OriginalMusicVolumes.Remove(source);
        }
    }
}
