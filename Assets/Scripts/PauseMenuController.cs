using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Runtime pause overlay shared by all three gameplay levels.</summary>
[DisallowMultipleComponent]
public sealed class PauseMenuController : MonoBehaviour
{
    private GameObject overlay;
    private GameObject mainPage;
    private GameObject settingsPage;
    private TMP_Text musicLabel;
    private TMP_Text effectsLabel;
    private TMP_Text difficultyLabel;
    private TMP_Text movementLabel;
    private TMP_Text fullscreenLabel;
    private TMP_Text invertMouseYLabel;
    private TMP_Text sensitivityLabel;
    private Slider musicSlider;
    private Slider effectsSlider;
    private Slider sensitivitySlider;
    private TMP_Text enemyCountText;
    private ControlsGuidePanel controlsGuidePanel;
    private bool paused;
    private float previousTimeScale = 1f;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private float nextEnemyRefresh;

    private void Awake()
    {
        controlsGuidePanel = ControlsGuidePanel.GetOrCreate(GetComponent<Canvas>() ?? GetComponentInParent<Canvas>());
        BuildHudControls();
        BuildPauseOverlay();
        RefreshSettingsLabels();
        RefreshEnemyCount();
    }

    private void Update()
    {
        bool pauseKey = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        if (controlsGuidePanel != null && controlsGuidePanel.IsOpen)
        {
            return;
        }
        if (pauseKey)
        {
            if (paused)
            {
                if (settingsPage != null && settingsPage.activeSelf)
                {
                    ShowPausePage();
                }
                else
                {
                    ResumeGame();
                }
            }
            else if (Time.timeScale > 0f)
            {
                PauseGame();
            }
        }

        if (Time.unscaledTime >= nextEnemyRefresh)
        {
            nextEnemyRefresh = Time.unscaledTime + 0.5f;
            RefreshEnemyCount();
        }
    }

    private void BuildHudControls()
    {
        TMP_FontAsset font = RuntimeUI.FindFont();

        Button pauseButton = RuntimeUI.CreateButton(transform, "Pause Game Button", "PAUSE",
            new Vector2(-18f, -88f), new Vector2(112f, 46f), PauseGame, font);
        RectTransform pauseRect = pauseButton.GetComponent<RectTransform>();
        pauseRect.anchorMin = Vector2.one;
        pauseRect.anchorMax = Vector2.one;
        pauseRect.pivot = Vector2.one;
        pauseRect.anchoredPosition = new Vector2(-18f, -88f);
        pauseRect.sizeDelta = new Vector2(112f, 46f);
        PresentationStyler.StyleButton(pauseButton, new Color(0.58f, 0.2f, 0.16f));

        enemyCountText = RuntimeUI.CreateText(transform, "Enemy Count Text", "ENEMIES  0",
            Vector2.zero, new Vector2(350f, 28f), 16f, TextAlignmentOptions.Left, font);
        RectTransform enemyRect = enemyCountText.rectTransform;
        enemyRect.anchorMin = new Vector2(0f, 1f);
        enemyRect.anchorMax = new Vector2(0f, 1f);
        enemyRect.pivot = new Vector2(0f, 1f);
        enemyRect.anchoredPosition = new Vector2(32f, -122f);
        enemyRect.sizeDelta = new Vector2(330f, 24f);
        enemyCountText.fontStyle = FontStyles.Bold;
        enemyCountText.color = new Color(1f, 0.88f, 0.52f);
        enemyCountText.outlineWidth = 0.14f;
        enemyCountText.outlineColor = new Color(0.02f, 0.035f, 0.045f, 0.95f);
    }

    private void BuildPauseOverlay()
    {
        GameObject overlayObject = new GameObject("Pause Menu Overlay", typeof(RectTransform), typeof(Image));
        overlayObject.transform.SetParent(transform, false);
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlayImage = overlayObject.GetComponent<Image>();
        overlayImage.color = new Color(0.012f, 0.025f, 0.04f, 0.78f);
        overlayImage.raycastTarget = true;

        GameObject card = new GameObject("Pause Menu Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlayObject.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(cardRect, Vector2.zero, new Vector2(700f, 430f));
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = RuntimeUI.GetButtonSprite();
        cardImage.type = Image.Type.Sliced;
        cardImage.color = new Color(0.035f, 0.085f, 0.12f, 0.98f);
        cardImage.raycastTarget = true;
        Outline cardOutline = card.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.18f, 0.82f, 0.79f, 0.9f);
        cardOutline.effectDistance = new Vector2(3f, -3f);

        mainPage = CreateStretchChild(card.transform, "Pause Main Page");
        settingsPage = CreateStretchChild(card.transform, "Pause Settings Page");
        BuildMainPage(mainPage.transform);
        BuildSettingsPage(settingsPage.transform);
        settingsPage.SetActive(false);

        overlay = overlayObject;
        overlay.SetActive(false);
        GameAudioFeedback.BindButtons(overlay.transform);
    }

    private void BuildMainPage(Transform parent)
    {
        TMP_FontAsset font = RuntimeUI.FindFont();
        TMP_Text title = RuntimeUI.CreateText(parent, "Pause Title", "PAUSED",
            new Vector2(0f, 155f), new Vector2(620f, 58f), 44f, TextAlignmentOptions.Center, font);
        title.fontStyle = FontStyles.Bold;
        title.fontWeight = FontWeight.Black;
        title.color = new Color(1f, 0.88f, 0.52f);
        title.outlineWidth = 0.18f;
        title.outlineColor = new Color(0.01f, 0.025f, 0.035f, 1f);

        CreatePauseButton(parent, "Resume Button", "RESUME", new Vector2(0f, 82f), ResumeGame,
            new Color(0.18f, 0.72f, 0.16f), font);
        CreatePauseButton(parent, "Restart Level Button", "RESTART LEVEL", new Vector2(0f, 18f), RestartCurrentLevel,
            new Color(0.12f, 0.43f, 0.77f), font);
        CreatePauseButton(parent, "Pause Settings Button", "SETTINGS", new Vector2(0f, -46f), ShowSettingsPage,
            new Color(0.48f, 0.2f, 0.72f), font);
        CreatePauseButton(parent, "Pause Main Menu Button", "MAIN MENU", new Vector2(0f, -110f), ReturnToMainMenu,
            new Color(0.75f, 0.17f, 0.12f), font);
    }

    private void BuildSettingsPage(Transform parent)
    {
        TMP_FontAsset font = RuntimeUI.FindFont();
        TMP_Text title = RuntimeUI.CreateText(parent, "Pause Settings Title", "SETTINGS",
            new Vector2(0f, 181f), new Vector2(620f, 50f), 40f, TextAlignmentOptions.Center, font);
        title.fontStyle = FontStyles.Bold;
        title.fontWeight = FontWeight.Black;
        title.color = new Color(1f, 0.88f, 0.52f);

        musicLabel = RuntimeUI.CreateText(parent, "Pause Music Label", string.Empty,
            new Vector2(0f, 139f), new Vector2(500f, 26f), 18f, TextAlignmentOptions.Center, font);
        musicSlider = RuntimeUI.CreateSlider(parent, "Pause Music Slider", new Vector2(0f, 117f),
            new Vector2(420f, 20f), PlayerPreferences.MusicVolume, OnMusicChanged);

        effectsLabel = RuntimeUI.CreateText(parent, "Pause Effects Label", string.Empty,
            new Vector2(0f, 84f), new Vector2(500f, 26f), 18f, TextAlignmentOptions.Center, font);
        effectsSlider = RuntimeUI.CreateSlider(parent, "Pause Effects Slider", new Vector2(0f, 62f),
            new Vector2(420f, 20f), PlayerPreferences.SoundVolume, OnEffectsChanged);

        sensitivityLabel = RuntimeUI.CreateText(parent, "Pause Sensitivity Label", string.Empty,
            new Vector2(0f, 29f), new Vector2(500f, 26f), 18f, TextAlignmentOptions.Center, font);
        sensitivitySlider = RuntimeUI.CreateSlider(parent, "Pause Sensitivity Slider", new Vector2(0f, 7f),
            new Vector2(420f, 20f), SensitivityToSlider(PlayerPreferences.MouseSensitivity), OnSensitivityChanged);

        difficultyLabel = CreateSettingsButton(parent, "Pause Difficulty Button", new Vector2(-130f, -38f),
            CycleDifficulty, font);
        movementLabel = CreateSettingsButton(parent, "Pause Movement Assist Button", new Vector2(130f, -38f),
            ToggleMovementAssist, font);
        invertMouseYLabel = CreateSettingsButton(parent, "Pause Invert Mouse Y Button", new Vector2(-130f, -84f),
            ToggleInvertMouseY, font);
        fullscreenLabel = CreateSettingsButton(parent, "Pause Fullscreen Button", new Vector2(130f, -84f),
            ToggleFullscreen, font);
        CreatePauseButton(parent, "Pause Controls Guide Button", "CONTROLS GUIDE",
            new Vector2(0f, -131f), () => controlsGuidePanel?.Open(ShowSettingsPage),
            new Color(0.12f, 0.43f, 0.48f), font, new Vector2(300f, 42f));
        CreatePauseButton(parent, "Pause Settings Back Button", "BACK TO PAUSE MENU",
            new Vector2(0f, -180f), ShowPausePage, new Color(0.12f, 0.43f, 0.48f), font,
            new Vector2(320f, 42f));
    }

    private TMP_Text CreateSettingsButton(Transform parent, string name, Vector2 position,
        UnityEngine.Events.UnityAction action, TMP_FontAsset font)
    {
        Button button = RuntimeUI.CreateButton(parent, name, string.Empty, position,
            new Vector2(255f, 38f), action, font);
        PresentationStyler.StyleButton(button, new Color(0.12f, 0.43f, 0.48f));
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.fontSize = 17f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 17f;
        }
        return label;
    }

    private void CreatePauseButton(Transform parent, string name, string label, Vector2 position,
        UnityEngine.Events.UnityAction action, Color color, TMP_FontAsset font, Vector2? size = null)
    {
        Button button = RuntimeUI.CreateButton(parent, name, label, position,
            size ?? new Vector2(410f, 60f), action, font);
        PresentationStyler.StyleButton(button, color);
    }

    private static GameObject CreateStretchChild(Transform parent, string name)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return child;
    }

    private void PauseGame()
    {
        if (paused || Time.timeScale <= 0f)
        {
            return;
        }

        paused = true;
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowPausePage();
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
    }

    private void ResumeGame()
    {
        if (!paused)
        {
            return;
        }

        paused = false;
        overlay.SetActive(false);
        Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        RestoreCursor();
    }

    private void ShowSettingsPage()
    {
        mainPage.SetActive(false);
        settingsPage.SetActive(true);
        RefreshSettingsLabels();
    }

    private void ShowPausePage()
    {
        if (mainPage != null) mainPage.SetActive(true);
        if (settingsPage != null) settingsPage.SetActive(false);
    }

    private void RestartCurrentLevel()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (SecretBonusLevelMode.IsActive)
        {
            SecretBonusLevelMode.Begin();
            ScoreManager.totalScore = 0;
            ScoreManager.ResumeCampaignOnLoad = false;
            paused = false;
            Time.timeScale = 1f;
            RestoreCursor();
            SceneManager.LoadScene(SecretBonusLevelMode.SceneName);
            return;
        }

        int level = GameProgress.LevelForScene(sceneName);
        int score = GameProgress.HasCampaignInProgress ? GameProgress.CampaignScore : ScoreManager.totalScore;
        if (!GameProgress.HasCampaignInProgress)
        {
            GameProgress.BeginCampaignAtLevel(level, score);
        }
        else
        {
            GameProgress.SaveCampaignProgress(level, score);
        }

        ScoreManager.totalScore = score;
        ScoreManager.ResumeCampaignOnLoad = true;
        paused = false;
        Time.timeScale = 1f;
        RestoreCursor();
        SceneManager.LoadScene(sceneName);
    }

    private void ReturnToMainMenu()
    {
        paused = false;
        Time.timeScale = 1f;
        RestoreCursor();
        SecretBonusLevelMode.Exit();
        SceneManager.LoadScene("MainMenu");
    }

    private void OnMusicChanged(float value)
    {
        PlayerPreferences.SetMusicVolume(value);
        RefreshSettingsLabels();
    }

    private void OnEffectsChanged(float value)
    {
        PlayerPreferences.SetSoundVolume(value);
        RefreshSettingsLabels();
    }

    private void OnSensitivityChanged(float value)
    {
        PlayerPreferences.SetMouseSensitivity(SliderToSensitivity(value));
        RefreshSettingsLabels();
    }

    private void CycleDifficulty()
    {
        int next = ((int)PlayerPreferences.Difficulty + 1) % 4;
        PlayerPreferences.SetDifficulty((LevelDifficulty)next);
        int level = SecretBonusLevelMode.IsActive
            ? SecretBonusLevelMode.ThemeLevel
            : GameProgress.LevelForScene(SceneManager.GetActiveScene().name);
        LevelDifficultyProfiles.Apply(level, PlayerPreferences.Difficulty, false);
        UpdateHudDifficulty(level);
        RefreshSettingsLabels();
    }

    private void ToggleMovementAssist()
    {
        PlayerPreferences.SetEasierControls(!PlayerPreferences.EasierControls);
        RefreshSettingsLabels();
    }

    private void ToggleInvertMouseY()
    {
        PlayerPreferences.SetInvertMouseY(!PlayerPreferences.InvertMouseY);
        RefreshSettingsLabels();
    }

    private void ToggleFullscreen()
    {
        PlayerPreferences.SetFullscreen(!PlayerPreferences.Fullscreen);
        RefreshSettingsLabels();
    }

    private void RefreshSettingsLabels()
    {
        if (musicLabel != null) musicLabel.text = "Music Volume: " + Mathf.RoundToInt(PlayerPreferences.MusicVolume * 100f) + "%";
        if (effectsLabel != null) effectsLabel.text = "Sound Effects: " + Mathf.RoundToInt(PlayerPreferences.SoundVolume * 100f) + "%";
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(PlayerPreferences.MusicVolume);
        if (effectsSlider != null) effectsSlider.SetValueWithoutNotify(PlayerPreferences.SoundVolume);
        if (sensitivityLabel != null) sensitivityLabel.text = "Mouse Sensitivity: " + PlayerPreferences.MouseSensitivity.ToString("0.0");
        if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(SensitivityToSlider(PlayerPreferences.MouseSensitivity));
        if (difficultyLabel != null) difficultyLabel.text = "Difficulty: " + PlayerPreferences.Difficulty;
        if (movementLabel != null) movementLabel.text = "Movement Assist: " + (PlayerPreferences.EasierControls ? "Easier" : "Normal");
        if (fullscreenLabel != null) fullscreenLabel.text = "Fullscreen: " + (PlayerPreferences.Fullscreen ? "On" : "Off");
        if (invertMouseYLabel != null) invertMouseYLabel.text = "Invert Mouse Y: " + (PlayerPreferences.InvertMouseY ? "On" : "Off");
    }

    private void UpdateHudDifficulty(int level)
    {
        TMP_Text levelText = transform.Find("LevelText")?.GetComponent<TMP_Text>();
        if (levelText == null)
        {
            return;
        }

        if (SecretBonusLevelMode.IsActive)
        {
            levelText.text = "SECRET BONUS  •  " + PlayerPreferences.Difficulty.ToString().ToUpperInvariant();
            return;
        }

        int world = CampaignLevelCatalog.WorldNumber(level);
        string title = CampaignLevelCatalog.WorldName(level);
        levelText.text = "WORLD " + world + "  •  " + title + "  •  " + PlayerPreferences.Difficulty.ToString().ToUpperInvariant();
    }

    private void RefreshEnemyCount()
    {
        if (enemyCountText == null)
        {
            return;
        }

        GameObject[] taggedEnemies = GameObject.FindGameObjectsWithTag("Obstacle");
        int active = 0;
        for (int i = 0; i < taggedEnemies.Length; i++)
        {
            Renderer renderer = taggedEnemies[i].GetComponent<Renderer>();
            if (taggedEnemies[i].activeInHierarchy && (renderer == null || renderer.enabled))
            {
                active++;
            }
        }
        enemyCountText.text = "ENEMIES  " + active;
    }

    private void RestoreCursor()
    {
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private static float SensitivityToSlider(float sensitivity)
    {
        return Mathf.InverseLerp(0.5f, 6f, sensitivity);
    }

    private static float SliderToSensitivity(float value)
    {
        return Mathf.Lerp(0.5f, 6f, Mathf.Clamp01(value));
    }

    private void OnDestroy()
    {
        if (paused)
        {
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            RestoreCursor();
        }
    }
}
