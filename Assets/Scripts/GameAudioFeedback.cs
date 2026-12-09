using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared, volume-aware sound effects and UI click binding.</summary>
public static class GameAudioFeedback
{
    private static AudioSource source;
    private static AudioClip shot;
    private static AudioClip damage;
    private static AudioClip pickup;
    private static AudioClip powerUp;
    private static AudioClip levelComplete;
    private static AudioClip gameOver;
    private static AudioClip victory;
    private static AudioClip uiClick;

    public static void PlayShot() => Play(ref shot, "CoinCollectorAudio/Shot", 0.55f);
    public static void PlayDamage() => Play(ref damage, "CoinCollectorAudio/Damage", 0.8f);
    public static void PlayHeartPickup() => Play(ref pickup, "CoinCollectorAudio/HeartPickup", 0.85f);
    public static void PlayPowerUp() => Play(ref powerUp, "CoinCollectorAudio/PowerUp", 0.8f);
    public static void PlayLevelComplete() => Play(ref levelComplete, "CoinCollectorAudio/LevelComplete", 0.85f);
    public static void PlayGameOver() => Play(ref gameOver, "CoinCollectorAudio/GameOver", 0.85f);
    public static void PlayVictory() => Play(ref victory, "CoinCollectorAudio/Victory", 0.85f);
    public static void PlayUiClick() => Play(ref uiClick, "CoinCollectorAudio/UiClick", 0.5f);

    public static void BindButtons(Transform root)
    {
        if (root == null)
        {
            return;
        }

        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].GetComponent<GameAudioButtonHook>() == null)
            {
                buttons[i].gameObject.AddComponent<GameAudioButtonHook>();
            }
        }
    }

    private static void Play(ref AudioClip clip, string resourcePath, float relativeVolume)
    {
        if (clip == null)
        {
            clip = Resources.Load<AudioClip>(resourcePath);
        }
        if (clip == null || PlayerPreferences.SoundVolume <= 0.001f)
        {
            return;
        }

        EnsureSource();
        if (source != null)
        {
            source.PlayOneShot(clip, Mathf.Clamp01(PlayerPreferences.SoundVolume * relativeVolume));
        }
    }

    private static void EnsureSource()
    {
        if (source != null)
        {
            return;
        }

        GameObject audioObject = new GameObject("CoinCollector Audio Feedback");
        Object.DontDestroyOnLoad(audioObject);
        source = audioObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 1f;
    }
}
