using UnityEngine;

/// <summary>Plays the project's existing adventure loop while the main menu is open.</summary>
[DisallowMultipleComponent]
public sealed class MenuMusicController : MonoBehaviour
{
    private const string MenuTrackResource = "CoinCollectorAudio/MenuTheme";

    public static void EnsurePlaying()
    {
        MenuMusicController existing = Object.FindFirstObjectByType<MenuMusicController>();
        if (existing != null) return;

        GameObject musicObject = GameObject.Find("BackgroundMusic");
        if (musicObject == null) musicObject = new GameObject("BackgroundMusic");
        musicObject.AddComponent<MenuMusicController>();
    }

    private void Awake()
    {
        gameObject.name = "BackgroundMusic";
        AudioSource music = GetComponent<AudioSource>();
        if (music == null) music = gameObject.AddComponent<AudioSource>();

        if (music.clip == null)
        {
            music.clip = Resources.Load<AudioClip>(MenuTrackResource);
        }
        if (music.clip == null)
        {
            Debug.LogWarning("Menu music track was not found at Resources/" + MenuTrackResource + ".");
            return;
        }

        music.playOnAwake = false;
        music.loop = true;
        music.spatialBlend = 0f;
        music.volume = 1f;
        music.ignoreListenerPause = false;
        if (!music.isPlaying) music.Play();
        PlayerPreferences.RefreshMusicVolume();
    }
}
