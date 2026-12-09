using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    private Slider musicSlider;
    private Slider soundSlider;
    private Slider mouseSensitivitySlider;
    private TMP_Text musicValueText;
    private TMP_Text soundValueText;
    private TMP_Text mouseSensitivityValueText;
    private Button fullscreenButton;
    private TMP_Text fullscreenButtonText;
    private Button easierControlsButton;
    private TMP_Text easierControlsButtonText;
    private Button difficultyButton;
    private TMP_Text difficultyButtonText;
    private Button invertMouseYButton;
    private TMP_Text invertMouseYButtonText;
    private Button graphicsQualityButton;
    private TMP_Text graphicsQualityButtonText;
    private GameObject resetConfirmationRoot;
    private TMP_Text menuStatusText;
    private TMP_Text characterSelectionText;
    private TMP_Text characterDescriptionText;
    private TMP_Text characterActionText;
    private TMP_Text skinSelectionText;
    private TMP_Text skinActionText;
    private TMP_Text menuCoinBalanceText;
    private TMP_Text menuProgressText;
    private TMP_FontAsset uiFont;
    private Canvas menuCanvas;
    private ControlsGuidePanel controlsGuidePanel;
    private GameObject characterSelectionRoot;
    private Button skinActionButton;
    private Button characterActionButton;
    private int previewSkinIndex;
    private int previewCharacterIndex;
    private GameObject menuFeatureButtons;
    private GameObject worldMapPanel;
    private GameObject progressionPanel;
    private GameObject survivalPanel;
    private TMP_Text survivalRecordText;
    private GameObject menuWorldStrip;
    private TMP_Text menuWorldNameText;
    private TMP_Text progressionTitleText;
    private TMP_Text progressionBodyText;
    private TMP_Text progressionWalletText;
    private TMP_Text progressionHintText;
    private readonly Button[] shopUpgradeButtons = new Button[PlayerMetaProgress.UpgradeCount];
    private readonly TMP_Text[] shopUpgradeLabels = new TMP_Text[PlayerMetaProgress.UpgradeCount];
    private int progressionPanelMode;
    private Button previousWorldButton;
    private Button nextWorldButton;
    private TMP_Text worldMapTitleText;
    private TMP_Text worldMapDetailText;
    private int worldMapWorldIndex;
    private Button secretBonusLevelButton;
    private TMP_Text secretBonusLevelLabel;
    private readonly Button[] worldLevelButtons = new Button[CampaignLevelCatalog.LevelsPerWorld];
    private readonly TMP_Text[] worldLevelLabels = new TMP_Text[CampaignLevelCatalog.LevelsPerWorld];
    private readonly Button[] menuWorldLevelButtons = new Button[CampaignLevelCatalog.LevelsPerWorld];
    private readonly TMP_Text[] menuWorldLevelLabels = new TMP_Text[CampaignLevelCatalog.LevelsPerWorld];

    private void Awake()
    {
        Time.timeScale = 1f;
        SurvivalMode.Exit();
        SecretBonusLevelMode.Exit();
        PlayerPreferences.Apply();
        MenuMusicController.EnsurePlaying();

        if (settingsPanel == null)
        {
            Transform[] allTransforms = Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
            foreach (Transform item in allTransforms)
            {
                if (item.name == "Settings Panel" && item.gameObject.scene.IsValid())
                {
                    settingsPanel = item.gameObject;
                    break;
                }
            }
        }
        uiFont = RuntimeUI.FindFont();

        if (settingsPanel != null)
        {
            BuildSettingsPanel();
            settingsPanel.SetActive(false);
        }

        BuildContinueButton();
        BuildMenuStatus();
        BuildCharacterSelector();
        menuCanvas = Object.FindFirstObjectByType<Canvas>();
        PresentationStyler.ApplyMainMenu(menuCanvas);
        PresentationStyler.ApplySettingsPanel(settingsPanel);
        controlsGuidePanel = ControlsGuidePanel.GetOrCreate(menuCanvas);
        BuildTopCornerStats();
        BuildFeatureNavigation();
        BuildWorldMapPanel();
        BuildMenuWorldStrip();
        BuildProgressionPanel();
        BuildSurvivalPanel();
        GameAudioFeedback.BindButtons(menuCanvas != null ? menuCanvas.transform : null);
        UpdateCharacterSelectionLabel();
        UpdateMenuStatus();

        if (!PlayerPreferences.ControlsGuideSeen)
        {
            controlsGuidePanel?.Open();
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }
        if (controlsGuidePanel != null && controlsGuidePanel.IsOpen)
        {
            return;
        }
        if (worldMapPanel != null && worldMapPanel.activeSelf)
        {
            CloseWorldMap();
            return;
        }
        if (progressionPanel != null && progressionPanel.activeSelf)
        {
            CloseProgressionPanel();
            return;
        }
        if (survivalPanel != null && survivalPanel.activeSelf)
        {
            CloseSurvivalPanel();
            return;
        }
        if (characterSelectionRoot != null && characterSelectionRoot.activeSelf)
        {
            CloseCharacterSelection();
            return;
        }
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            CloseSettings();
        }
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;
        PlayerPreferences.Apply();
        GameProgress.BeginNewCampaign();
        ScoreManager.totalScore = 0;
        ScoreManager.ResumeCampaignOnLoad = false;
        SceneManager.LoadScene("Level 1");
    }

    public void ContinueGame()
    {
        GameProgress.PrepareContinue(out int level, out int score);
        ScoreManager.totalScore = score;
        ScoreManager.ResumeCampaignOnLoad = true;
        Time.timeScale = 1f;
        PlayerPreferences.Apply();
        SceneManager.LoadScene(GameProgress.SceneForLevel(level));
    }

    private void StartCampaignAtLevel(int level)
    {
        if (!GameProgress.IsLevelUnlocked(level))
        {
            return;
        }
        GameProgress.BeginCampaignAtLevel(level, 0);
        ScoreManager.totalScore = 0;
        ScoreManager.ResumeCampaignOnLoad = true;
        Time.timeScale = 1f;
        PlayerPreferences.Apply();
        SceneManager.LoadScene(GameProgress.SceneForLevel(level));
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            settingsPanel.transform.SetAsLastSibling();
            UpdateSettingsLabels();
        }
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game button clicked!");
        Application.Quit();
    }

    private void BuildSettingsPanel()
    {
        Image panelImage = settingsPanel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = new Color(0.035f, 0.07f, 0.11f, 0.96f);
            panelImage.raycastTarget = true;
        }

        TMP_Text title = settingsPanel.transform
            .Find("SettingTitle")
            ?.GetComponent<TMP_Text>();

        if (title != null)
        {
            RuntimeUI.SetCenteredRect(
                title.rectTransform,
                new Vector2(0f, 190f),
                new Vector2(720f, 58f)
            );
            title.text = "Settings";
            title.fontSize = 36f;
            title.alignment = TextAlignmentOptions.Center;
            title.color = Color.white;
            title.raycastTarget = false;
        }

        if (settingsPanel.transform.Find("RuntimeSettingsControls") != null)
        {
            return;
        }

        GameObject controls = new GameObject("RuntimeSettingsControls", typeof(RectTransform));
        controls.transform.SetParent(settingsPanel.transform, false);
        RectTransform controlsRect = controls.GetComponent<RectTransform>();
        controlsRect.anchorMin = Vector2.zero;
        controlsRect.anchorMax = Vector2.one;
        controlsRect.offsetMin = Vector2.zero;
        controlsRect.offsetMax = Vector2.zero;

        musicValueText = RuntimeUI.CreateText(
            controls.transform,
            "Music Volume Label",
            string.Empty,
            new Vector2(0f, 78f),
            new Vector2(560f, 32f),
            20f,
            TextAlignmentOptions.Center,
            uiFont
        );
        musicSlider = RuntimeUI.CreateSlider(
            controls.transform,
            "Music Volume Slider",
            new Vector2(0f, 107f),
            new Vector2(420f, 22f),
            PlayerPreferences.MusicVolume,
            OnMusicVolumeChanged
        );

        soundValueText = RuntimeUI.CreateText(
            controls.transform,
            "Sound Effects Volume Label",
            string.Empty,
            new Vector2(0f, 70f),
            new Vector2(560f, 32f),
            20f,
            TextAlignmentOptions.Center,
            uiFont
        );
        soundSlider = RuntimeUI.CreateSlider(
            controls.transform,
            "Sound Effects Volume Slider",
            new Vector2(0f, 47f),
            new Vector2(420f, 22f),
            PlayerPreferences.SoundVolume,
            OnSoundVolumeChanged
        );

        mouseSensitivityValueText = RuntimeUI.CreateText(
            controls.transform,
            "Mouse Sensitivity Label",
            string.Empty,
            new Vector2(0f, 10f),
            new Vector2(560f, 32f),
            20f,
            TextAlignmentOptions.Center,
            uiFont
        );
        mouseSensitivitySlider = RuntimeUI.CreateSlider(
            controls.transform,
            "Mouse Sensitivity Slider",
            new Vector2(0f, -13f),
            new Vector2(420f, 22f),
            SensitivityToSlider(PlayerPreferences.MouseSensitivity),
            OnMouseSensitivityChanged
        );

        difficultyButton = RuntimeUI.CreateButton(
            controls.transform,
            "Difficulty Button",
            string.Empty,
            new Vector2(-145f, -60f),
            new Vector2(270f, 42f),
            CycleDifficulty,
            uiFont
        );
        difficultyButtonText = difficultyButton.GetComponentInChildren<TMP_Text>(true);

        easierControlsButton = RuntimeUI.CreateButton(
            controls.transform,
            "Movement Assist Button",
            string.Empty,
            new Vector2(145f, -60f),
            new Vector2(270f, 42f),
            ToggleEasierControls,
            uiFont
        );
        easierControlsButtonText = easierControlsButton.GetComponentInChildren<TMP_Text>(true);

        invertMouseYButton = RuntimeUI.CreateButton(
            controls.transform,
            "Invert Mouse Y Button",
            string.Empty,
            new Vector2(-145f, -108f),
            new Vector2(270f, 42f),
            ToggleInvertMouseY,
            uiFont
        );
        invertMouseYButtonText = invertMouseYButton.GetComponentInChildren<TMP_Text>(true);

        fullscreenButton = RuntimeUI.CreateButton(
            controls.transform,
            "Fullscreen Button",
            string.Empty,
            new Vector2(145f, -108f),
            new Vector2(270f, 42f),
            ToggleFullscreen,
            uiFont
        );
        fullscreenButtonText = fullscreenButton.GetComponentInChildren<TMP_Text>(true);

        Button controlsGuideButton = RuntimeUI.CreateButton(
            controls.transform,
            "Controls Guide Button",
            "CONTROLS GUIDE",
            new Vector2(0f, -202f),
            new Vector2(310f, 42f),
            () => controlsGuidePanel?.Open(),
            uiFont
        );
        controlsGuideButton.GetComponentInChildren<TMP_Text>(true).fontSize = 19f;

        graphicsQualityButton = RuntimeUI.CreateButton(
            controls.transform,
            "Graphics Quality Button",
            string.Empty,
            new Vector2(0f, -158f),
            new Vector2(310f, 42f),
            CycleGraphicsQuality,
            uiFont
        );
        graphicsQualityButtonText = graphicsQualityButton.GetComponentInChildren<TMP_Text>(true);

        Button resetProgressButton = RuntimeUI.CreateButton(
            controls.transform,
            "Reset Progress Button",
            "RESET SAVED PROGRESS",
            new Vector2(0f, -250f),
            new Vector2(310f, 42f),
            ShowResetConfirmation,
            uiFont
        );
        PresentationStyler.StyleButton(resetProgressButton, new Color(0.67f, 0.16f, 0.18f));

        RuntimeUI.CreateButton(
            controls.transform,
            "Settings Back Button",
            "Back",
            new Vector2(0f, -298f),
            new Vector2(210f, 42f),
            CloseSettings,
            uiFont
        );

        BuildResetConfirmation();

        UpdateSettingsLabels();

        TMP_Text[] optionLabels = controls.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < optionLabels.Length; i++)
        {
            optionLabels[i].enableAutoSizing = true;
            optionLabels[i].fontSizeMin = 15f;
            optionLabels[i].fontSizeMax = optionLabels[i].fontSize;
        }
    }

    private void BuildResetConfirmation()
    {
        if (resetConfirmationRoot != null) return;
        resetConfirmationRoot = new GameObject("Reset Progress Confirmation", typeof(RectTransform), typeof(Image));
        resetConfirmationRoot.transform.SetParent(settingsPanel.transform, false);
        RectTransform root = resetConfirmationRoot.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        Image overlay = resetConfirmationRoot.GetComponent<Image>();
        overlay.color = new Color(0.005f, 0.015f, 0.025f, 0.82f);
        overlay.raycastTarget = true;

        GameObject card = new GameObject("Reset Progress Confirmation Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(resetConfirmationRoot.transform, false);
        RuntimeUI.SetCenteredRect(card.GetComponent<RectTransform>(), Vector2.zero, new Vector2(560f, 260f));
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = RuntimeUI.GetButtonSprite();
        cardImage.type = Image.Type.Sliced;
        cardImage.color = new Color(0.07f, 0.13f, 0.15f, 1f);
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.58f, 0.2f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);

        TMP_Text title = RuntimeUI.CreateText(card.transform, "Reset Progress Confirmation Title",
            "RESET SAVED PROGRESS?", new Vector2(0f, 72f), new Vector2(500f, 50f), 30f,
            TextAlignmentOptions.Center, uiFont);
        title.fontStyle = FontStyles.Bold;
        title.color = new Color(1f, 0.62f, 0.48f);
        TMP_Text explanation = RuntimeUI.CreateText(card.transform, "Reset Progress Confirmation Detail",
            "This clears campaign, high scores, wallet, collection, achievements, and upgrades.\nYour audio, controls, graphics, and character settings are kept.",
            new Vector2(0f, 6f), new Vector2(500f, 74f), 17f, TextAlignmentOptions.Center, uiFont);
        explanation.enableAutoSizing = true;
        explanation.fontSizeMin = 14f;
        explanation.fontSizeMax = 17f;
        explanation.color = new Color(0.92f, 0.94f, 0.88f);

        Button cancel = RuntimeUI.CreateButton(card.transform, "Cancel Progress Reset Button", "KEEP PROGRESS",
            new Vector2(-132f, -82f), new Vector2(220f, 48f), CancelResetConfirmation, uiFont);
        Button confirm = RuntimeUI.CreateButton(card.transform, "Confirm Progress Reset Button", "RESET",
            new Vector2(132f, -82f), new Vector2(180f, 48f), ConfirmResetProgress, uiFont);
        PresentationStyler.StyleButton(cancel, new Color(0.1f, 0.4f, 0.47f));
        PresentationStyler.StyleButton(confirm, new Color(0.73f, 0.15f, 0.16f));
        resetConfirmationRoot.SetActive(false);
    }

    private void ShowResetConfirmation()
    {
        if (resetConfirmationRoot == null) return;
        resetConfirmationRoot.SetActive(true);
        resetConfirmationRoot.transform.SetAsLastSibling();
    }

    private void CancelResetConfirmation()
    {
        if (resetConfirmationRoot != null) resetConfirmationRoot.SetActive(false);
    }

    private void ConfirmResetProgress()
    {
        GameProgress.ResetProgress();
        PlayerMetaProgress.ResetProgress();
        PlayerWallet.SetBalance(0);
        PlayerPreferences.ResetCosmetics();
        PlayerPrefs.DeleteKey("HighScore");
        SurvivalMode.ResetRecord();
        SecretBonusLevelMode.ResetRecord();
        ScoreManager.totalScore = 0;
        ScoreManager.ResumeCampaignOnLoad = false;
        CancelResetConfirmation();
        UpdateMenuStatus();
        RefreshWorldMap();
        if (menuStatusText != null) menuStatusText.text = "SAVED PROGRESS RESET";
    }

    private void BuildCharacterSelector()
    {
        previewCharacterIndex = PlayerPreferences.SelectedCharacter;
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        Transform existing = canvas.transform.Find("Character Selection Controls");
        if (existing != null)
        {
            characterSelectionRoot = existing.gameObject;
            characterSelectionText = existing.Find("Selected Character Label")?.GetComponent<TMP_Text>();
            BuildCharacterCosmeticControls(existing);
            characterSelectionRoot.SetActive(false);
            UpdateCharacterSelectionLabel();
            return;
        }

        GameObject controls = new GameObject("Character Selection Controls", typeof(RectTransform));
        controls.transform.SetParent(canvas.transform, false);
        characterSelectionRoot = controls;
        RectTransform root = controls.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = Vector2.zero;

        GameObject plaqueObject = new GameObject("Character Selection Plaque", typeof(RectTransform), typeof(Image));
        plaqueObject.transform.SetParent(controls.transform, false);
        RectTransform plaqueRect = plaqueObject.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(plaqueRect, new Vector2(0f, -250f), new Vector2(470f, 50f));
        Image plaqueImage = plaqueObject.GetComponent<Image>();
        plaqueImage.sprite = RuntimeUI.GetButtonSprite();
        plaqueImage.type = Image.Type.Sliced;
        plaqueImage.color = new Color(0.025f, 0.055f, 0.08f, 0.96f);
        plaqueImage.raycastTarget = false;
        Outline plaqueOutline = plaqueObject.AddComponent<Outline>();
        plaqueOutline.effectColor = new Color(1f, 0.72f, 0.2f, 0.96f);
        plaqueOutline.effectDistance = new Vector2(2f, -2f);
        Shadow plaqueShadow = plaqueObject.AddComponent<Shadow>();
        plaqueShadow.effectColor = new Color(0.005f, 0.012f, 0.02f, 0.95f);
        plaqueShadow.effectDistance = new Vector2(2f, -4f);

        Button previous = RuntimeUI.CreateButton(controls.transform, "Previous Character Button", "<",
            new Vector2(-225f, -250f), new Vector2(58f, 42f), () => ChangeCharacterSelection(-1), uiFont);
        Button next = RuntimeUI.CreateButton(controls.transform, "Next Character Button", ">",
            new Vector2(225f, -250f), new Vector2(58f, 42f), () => ChangeCharacterSelection(1), uiFont);
        PresentationStyler.StyleButton(previous, new Color(0.12f, 0.37f, 0.48f));
        PresentationStyler.StyleButton(next, new Color(0.12f, 0.37f, 0.48f));

        characterSelectionText = RuntimeUI.CreateText(controls.transform, "Selected Character Label",
            string.Empty, new Vector2(0f, -250f), new Vector2(360f, 42f), 24f,
            TextAlignmentOptions.Center, uiFont);
        characterSelectionText.fontStyle = FontStyles.Bold;
        characterSelectionText.fontWeight = FontWeight.Black;
        characterSelectionText.enableAutoSizing = true;
        characterSelectionText.fontSizeMin = 19f;
        characterSelectionText.fontSizeMax = 24f;
        characterSelectionText.textWrappingMode = TextWrappingModes.NoWrap;
        characterSelectionText.color = Color.white;
        characterSelectionText.outlineWidth = 0.2f;
        characterSelectionText.outlineColor = new Color(0.01f, 0.02f, 0.03f, 1f);
        Shadow characterShadow = characterSelectionText.GetComponent<Shadow>();
        if (characterShadow == null) characterShadow = characterSelectionText.gameObject.AddComponent<Shadow>();
        characterShadow.effectColor = new Color(0.005f, 0.012f, 0.02f, 0.95f);
        characterShadow.effectDistance = new Vector2(1f, -2f);
        Button back = RuntimeUI.CreateButton(controls.transform, "Character Selection Back Button", "BACK",
            new Vector2(0f, -465f), new Vector2(190f, 38f), CloseCharacterSelection, uiFont);
        PresentationStyler.StyleButton(back, new Color(0.1f, 0.42f, 0.48f));
        BuildCharacterCosmeticControls(controls.transform);
        UpdateCharacterSelectionLabel();
        controls.SetActive(false);
    }

    private void BuildCharacterCosmeticControls(Transform root)
    {
        previewSkinIndex = PlayerPreferences.SelectedSkin;
        Transform description = root.Find("Character Description Label");
        characterDescriptionText = description != null ? description.GetComponent<TMP_Text>() : null;
        if (characterDescriptionText == null)
        {
            characterDescriptionText = RuntimeUI.CreateText(root, "Character Description Label", string.Empty,
                new Vector2(0f, -290f), new Vector2(560f, 34f), 18f, TextAlignmentOptions.Center, uiFont);
        }
        RuntimeUI.SetCenteredRect(characterDescriptionText.rectTransform, new Vector2(0f, -290f), new Vector2(560f, 34f));
        characterDescriptionText.enableAutoSizing = true;
        characterDescriptionText.fontSizeMin = 14f;
        characterDescriptionText.fontSizeMax = 18f;
        characterDescriptionText.textWrappingMode = TextWrappingModes.NoWrap;
        characterDescriptionText.color = new Color(0.77f, 0.93f, 1f);
        characterDescriptionText.raycastTarget = false;

        characterActionButton = root.Find("Unlock Select Character Button")?.GetComponent<Button>();
        if (characterActionButton == null)
        {
            characterActionButton = RuntimeUI.CreateButton(root, "Unlock Select Character Button", string.Empty,
                new Vector2(0f, -326f), new Vector2(270f, 36f), PurchaseOrSelectCharacter, uiFont);
        }
        else
        {
            characterActionButton.onClick.RemoveAllListeners();
            characterActionButton.onClick.AddListener(PurchaseOrSelectCharacter);
            RuntimeUI.SetCenteredRect(characterActionButton.GetComponent<RectTransform>(), new Vector2(0f, -326f), new Vector2(270f, 36f));
        }
        characterActionText = characterActionButton.GetComponentInChildren<TMP_Text>();
        PresentationStyler.StyleButton(characterActionButton, new Color(0.14f, 0.48f, 0.3f));

        Button previousSkin = root.Find("Previous Skin Button")?.GetComponent<Button>();
        if (previousSkin == null)
        {
            previousSkin = RuntimeUI.CreateButton(root, "Previous Skin Button", "<",
                new Vector2(-190f, -360f), new Vector2(54f, 38f), () => ChangeSkinPreview(-1), uiFont);
        }
        else
        {
            previousSkin.onClick.RemoveAllListeners();
            previousSkin.onClick.AddListener(() => ChangeSkinPreview(-1));
            RuntimeUI.SetCenteredRect(previousSkin.GetComponent<RectTransform>(), new Vector2(-190f, -360f), new Vector2(54f, 38f));
        }
        PresentationStyler.StyleButton(previousSkin, new Color(0.12f, 0.37f, 0.48f));

        Button nextSkin = root.Find("Next Skin Button")?.GetComponent<Button>();
        if (nextSkin == null)
        {
            nextSkin = RuntimeUI.CreateButton(root, "Next Skin Button", ">",
                new Vector2(190f, -360f), new Vector2(54f, 38f), () => ChangeSkinPreview(1), uiFont);
        }
        else
        {
            nextSkin.onClick.RemoveAllListeners();
            nextSkin.onClick.AddListener(() => ChangeSkinPreview(1));
            RuntimeUI.SetCenteredRect(nextSkin.GetComponent<RectTransform>(), new Vector2(190f, -360f), new Vector2(54f, 38f));
        }
        PresentationStyler.StyleButton(nextSkin, new Color(0.12f, 0.37f, 0.48f));

        Transform skinLabel = root.Find("Selected Skin Label");
        skinSelectionText = skinLabel != null ? skinLabel.GetComponent<TMP_Text>() : null;
        if (skinSelectionText == null)
        {
            skinSelectionText = RuntimeUI.CreateText(root, "Selected Skin Label", string.Empty,
                new Vector2(0f, -360f), new Vector2(300f, 38f), 19f, TextAlignmentOptions.Center, uiFont);
        }
        RuntimeUI.SetCenteredRect(skinSelectionText.rectTransform, new Vector2(0f, -360f), new Vector2(300f, 38f));
        skinSelectionText.enableAutoSizing = true;
        skinSelectionText.fontSizeMin = 14f;
        skinSelectionText.fontSizeMax = 19f;
        skinSelectionText.textWrappingMode = TextWrappingModes.NoWrap;
        skinSelectionText.fontStyle = FontStyles.Bold;
        skinSelectionText.color = new Color(1f, 0.86f, 0.46f);
        skinSelectionText.raycastTarget = false;

        skinActionButton = root.Find("Skin Purchase Equip Button")?.GetComponent<Button>();
        if (skinActionButton == null)
        {
            skinActionButton = RuntimeUI.CreateButton(root, "Skin Purchase Equip Button", string.Empty,
                new Vector2(0f, -416f), new Vector2(260f, 40f), PurchaseOrEquipSkin, uiFont);
        }
        else
        {
            skinActionButton.onClick.RemoveAllListeners();
            skinActionButton.onClick.AddListener(PurchaseOrEquipSkin);
            RuntimeUI.SetCenteredRect(skinActionButton.GetComponent<RectTransform>(), new Vector2(0f, -416f), new Vector2(260f, 40f));
        }
        skinActionText = skinActionButton.GetComponentInChildren<TMP_Text>();
        PresentationStyler.StyleButton(skinActionButton, new Color(0.1f, 0.47f, 0.32f));

        Button back = root.Find("Character Selection Back Button")?.GetComponent<Button>();
        if (back != null)
        {
            RuntimeUI.SetCenteredRect(back.GetComponent<RectTransform>(), new Vector2(0f, -475f), new Vector2(190f, 38f));
        }
        else
        {
            back = RuntimeUI.CreateButton(root, "Character Selection Back Button", "BACK",
                new Vector2(0f, -475f), new Vector2(190f, 38f), CloseCharacterSelection, uiFont);
            PresentationStyler.StyleButton(back, new Color(0.1f, 0.42f, 0.48f));
        }
        UpdateCharacterActionLabel();
        UpdateSkinSelectionLabels();
    }

    private void ChangeSkinPreview(int direction)
    {
        previewSkinIndex = (previewSkinIndex + direction + PlayerPreferences.SkinCount) % PlayerPreferences.SkinCount;
        UpdateSkinSelectionLabels();
        if (PlayerPreferences.IsCharacterUnlocked(previewCharacterIndex))
        {
            PlayerCharacterVisual.SetShowcaseSkin(previewCharacterIndex, previewSkinIndex);
        }
    }

    private void UpdateSkinSelectionLabels()
    {
        if (skinSelectionText == null) return;
        bool unlocked = PlayerPreferences.IsSkinUnlocked(previewSkinIndex);
        bool equipped = PlayerPreferences.SelectedSkin == previewSkinIndex;
        string status = unlocked ? (equipped ? "  •  EQUIPPED" : "  •  OWNED")
            : "  •  " + PlayerPreferences.SkinCost(previewSkinIndex) + " COINS";
        skinSelectionText.text = "<color=#FFD45A>SKIN:</color> " + PlayerPreferences.SkinName(previewSkinIndex).ToUpperInvariant() + status;
        if (skinActionText != null)
        {
            bool characterUnlocked = PlayerPreferences.IsCharacterUnlocked(previewCharacterIndex);
            skinActionText.text = !characterUnlocked ? "UNLOCK CHARACTER FIRST" :
                equipped ? "EQUIPPED" : unlocked ? "EQUIP SKIN" : "BUY • " + PlayerPreferences.SkinCost(previewSkinIndex) + " COINS";
        }
        if (skinActionButton != null)
        {
            skinActionButton.interactable = PlayerPreferences.IsCharacterUnlocked(previewCharacterIndex) && !equipped;
        }
    }

    private void UpdateCharacterActionLabel()
    {
        if (characterActionText == null) return;
        bool unlocked = PlayerPreferences.IsCharacterUnlocked(previewCharacterIndex);
        bool selected = PlayerPreferences.SelectedCharacter == previewCharacterIndex;
        characterActionText.text = !unlocked ? "UNLOCK • " + PlayerPreferences.GloomCyclopsUnlockCost + " COINS" :
            selected ? "SELECTED" : "CHOOSE THIS CHARACTER";
        if (characterActionButton != null)
        {
            characterActionButton.interactable = !selected || !unlocked;
            PresentationStyler.StyleButton(characterActionButton,
                unlocked ? new Color(0.14f, 0.48f, 0.3f) : new Color(0.72f, 0.4f, 0.08f));
        }
    }

    private void PurchaseOrSelectCharacter()
    {
        if (!PlayerPreferences.IsCharacterUnlocked(previewCharacterIndex) &&
            !PlayerPreferences.TryUnlockCharacter(previewCharacterIndex))
        {
            if (menuStatusText != null)
            {
                int shortfall = Mathf.Max(0, PlayerPreferences.GloomCyclopsUnlockCost - PlayerWallet.Balance);
                menuStatusText.text = "COLLECT " + shortfall + " MORE COINS TO UNLOCK THIS MONSTER";
            }
            return;
        }

        PlayerPreferences.SetSelectedCharacter(previewCharacterIndex);
        UpdateCharacterSelectionLabel();
        UpdateMenuStatus();
    }

    private void PurchaseOrEquipSkin()
    {
        if (!PlayerPreferences.IsCharacterUnlocked(previewCharacterIndex)) return;
        if (!PlayerPreferences.IsSkinUnlocked(previewSkinIndex) && !PlayerPreferences.TryUnlockSkin(previewSkinIndex))
        {
            if (menuStatusText != null)
            {
                int shortfall = Mathf.Max(0, PlayerPreferences.SkinCost(previewSkinIndex) - PlayerWallet.Balance);
                menuStatusText.text = "COLLECT " + shortfall + " MORE COINS TO UNLOCK THIS LOOK";
            }
            return;
        }

        PlayerPreferences.SetSelectedSkin(previewSkinIndex);
        PlayerCharacterVisual.SetShowcaseSelection(previewCharacterIndex);
        PlayerCharacterVisual.SetShowcaseSkin(previewCharacterIndex, previewSkinIndex);
        UpdateSkinSelectionLabels();
        UpdateMenuStatus();
    }

    private void BuildTopCornerStats()
    {
        if (menuCanvas == null)
        {
            return;
        }

        menuCoinBalanceText = CreateHeaderPlate(
            "Menu Coin Balance Plate",
            new Vector2(18f, -18f),
            new Vector2(230f, 62f),
            TextAlignmentOptions.Left,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f));
        menuProgressText = CreateHeaderPlate(
            "Menu Campaign Progress Plate",
            new Vector2(-18f, -18f),
            new Vector2(270f, 76f),
            TextAlignmentOptions.Right,
            new Vector2(1f, 1f),
            new Vector2(1f, 1f));

        Button coinShortcut = RuntimeUI.CreateButton(menuCanvas.transform, "Coin Wallet Shop Shortcut", "+",
            Vector2.zero, new Vector2(42f, 42f), OpenShop, uiFont);
        RectTransform shortcutRect = coinShortcut.GetComponent<RectTransform>();
        shortcutRect.anchorMin = new Vector2(0f, 1f);
        shortcutRect.anchorMax = new Vector2(0f, 1f);
        shortcutRect.pivot = new Vector2(0.5f, 0.5f);
        shortcutRect.anchoredPosition = new Vector2(226f, -49f);
        shortcutRect.sizeDelta = new Vector2(40f, 40f);
        PresentationStyler.StyleButton(coinShortcut, new Color(0.15f, 0.63f, 0.2f));
        TMP_Text plusText = coinShortcut.GetComponentInChildren<TMP_Text>(true);
        if (plusText != null) plusText.fontSize = 27f;
    }

    private TMP_Text CreateHeaderPlate(string name, Vector2 position, Vector2 size,
        TextAlignmentOptions alignment, Vector2 anchor, Vector2 pivot)
    {
        GameObject plate = new GameObject(name, typeof(RectTransform), typeof(Image));
        plate.transform.SetParent(menuCanvas.transform, false);
        RectTransform rect = plate.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = plate.GetComponent<Image>();
        image.sprite = RuntimeUI.GetButtonSprite();
        image.type = Image.Type.Sliced;
        image.color = new Color(0.08f, 0.17f, 0.14f, 0.9f);
        image.raycastTarget = false;
        Outline outline = plate.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.73f, 0.2f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow shadow = plate.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.04f, 0.055f, 0.035f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -3f);

        TMP_Text text = RuntimeUI.CreateText(plate.transform, name + " Text", string.Empty,
            Vector2.zero, size - new Vector2(22f, 12f), 17f, alignment, uiFont);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(11f, 6f);
        textRect.offsetMax = new Vector2(-11f, -6f);
        text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = true;
        text.fontSizeMin = 13f;
        text.fontSizeMax = 17f;
        text.color = new Color(1f, 0.96f, 0.81f);
        text.outlineWidth = 0.12f;
        text.outlineColor = new Color(0.04f, 0.055f, 0.035f, 0.95f);
        return text;
    }

    private void BuildFeatureNavigation()
    {
        if (menuCanvas == null || menuFeatureButtons != null)
        {
            return;
        }

        menuFeatureButtons = new GameObject("Menu Feature Navigation", typeof(RectTransform));
        menuFeatureButtons.transform.SetParent(menuCanvas.transform, false);
        RectTransform root = menuFeatureButtons.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(1200f, 600f);

        CreateFeatureButton("Character Select Button", "CHARACTER SELECT", new Vector2(-490f, 90f),
            new Vector2(190f, 48f), () =>
            {
                if (characterSelectionRoot != null)
                {
                    characterSelectionRoot.SetActive(true);
                    characterSelectionRoot.transform.SetAsLastSibling();
                    menuFeatureButtons.SetActive(false);
                    if (menuWorldStrip != null) menuWorldStrip.SetActive(false);
                }
            }, new Color(0.08f, 0.41f, 0.65f));
        CreateFeatureButton("World Map Button", "WORLD MAP", new Vector2(-490f, 0f),
            new Vector2(190f, 48f), OpenWorldMap, new Color(0.12f, 0.57f, 0.22f));
        CreateFeatureButton("Achievements Button", "ACHIEVEMENTS", new Vector2(-490f, -90f),
            new Vector2(190f, 48f), OpenAchievements, new Color(0.52f, 0.32f, 0.72f));
        CreateFeatureButton("Shop Button", "SHOP", new Vector2(490f, 135f),
            new Vector2(190f, 48f), OpenShop, new Color(0.72f, 0.39f, 0.08f));
        CreateFeatureButton("Collection Button", "MONSTER COLLECTION", new Vector2(490f, 45f),
            new Vector2(190f, 48f), OpenCollection, new Color(0.12f, 0.52f, 0.56f));
        CreateFeatureButton("Survival Button", "SURVIVAL MODE", new Vector2(490f, -45f),
            new Vector2(190f, 48f), OpenSurvivalPanel, new Color(0.13f, 0.61f, 0.28f));
        CreateFeatureButton("How To Play Button", "HOW TO PLAY", new Vector2(490f, -135f),
            new Vector2(190f, 48f), () => controlsGuidePanel?.Open(), new Color(0.08f, 0.41f, 0.65f));
    }

    private void CreateFeatureButton(string name, string label, Vector2 position, Vector2 size,
        UnityEngine.Events.UnityAction action, Color color)
    {
        Button button = RuntimeUI.CreateButton(menuFeatureButtons.transform, name, label,
            position, size, action, uiFont);
        PresentationStyler.StyleButton(button, color);
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.fontSize = 15f;
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true;
            text.fontSizeMin = 11f;
            text.fontSizeMax = 15f;
        }
    }

    private void BuildProgressionPanel()
    {
        if (menuCanvas == null || progressionPanel != null)
        {
            return;
        }

        progressionPanel = new GameObject("Achievements Shop Collection Panel",
            typeof(RectTransform), typeof(Image));
        progressionPanel.transform.SetParent(menuCanvas.transform, false);
        RectTransform overlayRect = progressionPanel.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlayImage = progressionPanel.GetComponent<Image>();
        overlayImage.color = new Color(0.01f, 0.025f, 0.035f, 0.82f);
        overlayImage.raycastTarget = true;

        GameObject card = new GameObject("Progression Feature Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(progressionPanel.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(cardRect, Vector2.zero, new Vector2(790f, 620f));
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = RuntimeUI.GetButtonSprite();
        cardImage.type = Image.Type.Sliced;
        cardImage.color = new Color(0.06f, 0.12f, 0.13f, 0.99f);
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.72f, 0.2f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);

        progressionTitleText = RuntimeUI.CreateText(card.transform, "Progression Feature Title", string.Empty,
            new Vector2(0f, 220f), new Vector2(700f, 56f), 34f, TextAlignmentOptions.Center, uiFont);
        progressionTitleText.fontStyle = FontStyles.Bold;
        progressionTitleText.color = new Color(1f, 0.83f, 0.37f);
        progressionTitleText.outlineWidth = 0.14f;
        progressionTitleText.outlineColor = new Color(0.025f, 0.04f, 0.04f, 1f);

        progressionWalletText = RuntimeUI.CreateText(card.transform, "Progression Wallet", string.Empty,
            new Vector2(0f, 170f), new Vector2(640f, 32f), 20f, TextAlignmentOptions.Center, uiFont);
        progressionWalletText.fontStyle = FontStyles.Bold;
        progressionWalletText.color = new Color(1f, 0.94f, 0.73f);

        progressionBodyText = RuntimeUI.CreateText(card.transform, "Progression Feature Details", string.Empty,
            new Vector2(0f, -12f), new Vector2(680f, 330f), 20f, TextAlignmentOptions.Center, uiFont);
        progressionBodyText.enableAutoSizing = true;
        progressionBodyText.fontSizeMin = 14f;
        progressionBodyText.fontSizeMax = 20f;
        progressionBodyText.color = new Color(0.94f, 0.96f, 0.9f);
        progressionBodyText.richText = true;
        progressionBodyText.textWrappingMode = TextWrappingModes.Normal;
        progressionBodyText.outlineWidth = 0.08f;
        progressionBodyText.outlineColor = new Color(0.02f, 0.035f, 0.04f, 0.9f);

        Vector2[] upgradePositions = new Vector2[shopUpgradeButtons.Length];
        for (int i = 0; i < upgradePositions.Length; i++)
        {
            upgradePositions[i] = new Vector2(0f, 116f - i * 43f);
        }
        for (int i = 0; i < shopUpgradeButtons.Length; i++)
        {
            int upgradeIndex = i;
            shopUpgradeButtons[i] = RuntimeUI.CreateButton(card.transform, "Upgrade Shop Item " + i,
                string.Empty, upgradePositions[i], new Vector2(640f, 38f),
                () => PurchaseShopUpgrade(upgradeIndex), uiFont);
            shopUpgradeLabels[i] = shopUpgradeButtons[i].GetComponentInChildren<TMP_Text>(true);
            PresentationStyler.StyleButton(shopUpgradeButtons[i], new Color(0.17f, 0.42f, 0.25f));
        }

        progressionHintText = RuntimeUI.CreateText(card.transform, "Progression Feature Hint", string.Empty,
            new Vector2(0f, -197f), new Vector2(650f, 28f), 15f, TextAlignmentOptions.Center, uiFont);
        progressionHintText.color = new Color(1f, 0.79f, 0.42f);

        Button back = RuntimeUI.CreateButton(card.transform, "Progression Feature Back Button", "BACK",
            new Vector2(0f, -253f), new Vector2(210f, 42f), CloseProgressionPanel, uiFont);
        PresentationStyler.StyleButton(back, new Color(0.12f, 0.35f, 0.48f));
        progressionPanel.SetActive(false);
        progressionPanel.transform.SetAsLastSibling();
    }

    private void BuildSurvivalPanel()
    {
        if (menuCanvas == null || survivalPanel != null) return;
        survivalPanel = new GameObject("Survival Mode Menu", typeof(RectTransform), typeof(Image));
        survivalPanel.transform.SetParent(menuCanvas.transform, false);
        RectTransform overlayRect = survivalPanel.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlay = survivalPanel.GetComponent<Image>();
        overlay.color = new Color(0.01f, 0.025f, 0.035f, 0.84f);
        overlay.raycastTarget = true;

        GameObject card = new GameObject("Survival Mode Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(survivalPanel.transform, false);
        RuntimeUI.SetCenteredRect(card.GetComponent<RectTransform>(), Vector2.zero, new Vector2(620f, 430f));
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = RuntimeUI.GetButtonSprite();
        cardImage.type = Image.Type.Sliced;
        cardImage.color = new Color(0.055f, 0.13f, 0.105f, 0.99f);
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(0.54f, 0.94f, 0.25f, 0.96f);
        outline.effectDistance = new Vector2(3f, -3f);

        TMP_Text title = RuntimeUI.CreateText(card.transform, "Survival Menu Title", "ENDLESS SURVIVAL",
            new Vector2(0f, 150f), new Vector2(550f, 54f), 34f, TextAlignmentOptions.Center, uiFont);
        title.fontStyle = FontStyles.Bold;
        title.fontWeight = FontWeight.Black;
        title.color = new Color(0.72f, 1f, 0.42f);
        title.outlineWidth = 0.15f;
        title.outlineColor = new Color(0.015f, 0.04f, 0.02f, 1f);

        TMP_Text details = RuntimeUI.CreateText(card.transform, "Survival Rules Text",
            "Survive endless monster waves. Every wave brings more enemies; elite monsters arrive regularly and a boss appears every fifth wave.\n\nCampaign progress and campaign high score stay separate.",
            new Vector2(0f, 44f), new Vector2(520f, 130f), 19f, TextAlignmentOptions.Center, uiFont);
        details.enableAutoSizing = true;
        details.fontSizeMin = 15f;
        details.fontSizeMax = 19f;
        details.textWrappingMode = TextWrappingModes.Normal;
        details.color = new Color(0.94f, 0.97f, 0.88f);

        survivalRecordText = RuntimeUI.CreateText(card.transform, "Survival Best Record", string.Empty,
            new Vector2(0f, -62f), new Vector2(520f, 36f), 23f, TextAlignmentOptions.Center, uiFont);
        survivalRecordText.fontStyle = FontStyles.Bold;
        survivalRecordText.color = new Color(1f, 0.86f, 0.39f);
        UpdateSurvivalRecordLabel();

        Button start = RuntimeUI.CreateButton(card.transform, "Start Survival Run Button", "START SURVIVAL",
            new Vector2(0f, -135f), new Vector2(300f, 48f), StartSurvivalRun, uiFont);
        PresentationStyler.StyleButton(start, new Color(0.15f, 0.58f, 0.22f));
        Button back = RuntimeUI.CreateButton(card.transform, "Survival Menu Back Button", "BACK",
            new Vector2(0f, -202f), new Vector2(220f, 42f), CloseSurvivalPanel, uiFont);
        PresentationStyler.StyleButton(back, new Color(0.12f, 0.35f, 0.48f));

        survivalPanel.SetActive(false);
        survivalPanel.transform.SetAsLastSibling();
    }

    private void OpenSurvivalPanel()
    {
        if (survivalPanel == null) return;
        if (menuFeatureButtons != null) menuFeatureButtons.SetActive(false);
        if (menuWorldStrip != null) menuWorldStrip.SetActive(false);
        UpdateSurvivalRecordLabel();
        survivalPanel.SetActive(true);
        survivalPanel.transform.SetAsLastSibling();
    }

    private void CloseSurvivalPanel()
    {
        if (survivalPanel != null) survivalPanel.SetActive(false);
        if (menuFeatureButtons != null) menuFeatureButtons.SetActive(true);
        if (menuWorldStrip != null) menuWorldStrip.SetActive(true);
    }

    private void UpdateSurvivalRecordLabel()
    {
        if (survivalRecordText != null)
        {
            survivalRecordText.text = "BEST SURVIVAL SCORE  •  " + SurvivalMode.HighScore.ToString("N0");
        }
    }

    private void OpenAchievements() => OpenProgressionPanel(0);
    private void OpenCollection() => OpenProgressionPanel(1);
    private void OpenShop() => OpenProgressionPanel(2);

    private void OpenProgressionPanel(int mode)
    {
        if (progressionPanel == null)
        {
            return;
        }
        progressionPanelMode = mode;
        if (menuFeatureButtons != null) menuFeatureButtons.SetActive(false);
        RefreshProgressionPanel(string.Empty);
        progressionPanel.SetActive(true);
        progressionPanel.transform.SetAsLastSibling();
    }

    private void CloseProgressionPanel()
    {
        if (progressionPanel != null) progressionPanel.SetActive(false);
        if (menuFeatureButtons != null) menuFeatureButtons.SetActive(true);
        UpdateMenuStatus();
    }

    private void RefreshProgressionPanel(string hint)
    {
        if (progressionTitleText == null) return;
        progressionHintText.text = hint;
        progressionBodyText.gameObject.SetActive(progressionPanelMode != 2);
        for (int i = 0; i < shopUpgradeButtons.Length; i++)
        {
            shopUpgradeButtons[i].gameObject.SetActive(progressionPanelMode == 2);
        }

        if (progressionPanelMode == 0)
        {
            progressionTitleText.text = "ACHIEVEMENTS";
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            int unlocked = 0;
            for (int i = 0; i < PlayerMetaProgress.AchievementCount; i++)
            {
                bool earned = PlayerMetaProgress.IsAchievementUnlocked(i);
                if (earned) unlocked++;
                text.Append(earned ? "<color=#FFD55B>*</color> " : "<color=#758187>◇</color> ")
                    .Append("<b>").Append(PlayerMetaProgress.AchievementName(i)).Append("</b>  ")
                    .Append(PlayerMetaProgress.AchievementDescription(i)).Append("  <color=#8BE79B>+")
                    .Append(PlayerMetaProgress.AchievementReward(i)).AppendLine(" coins</color>");
            }
            progressionBodyText.text = "UNLOCKED  " + unlocked + " / " + PlayerMetaProgress.AchievementCount + "\n\n" + text;
        }
        else if (progressionPanelMode == 1)
        {
            progressionTitleText.text = "ADVENTURE COLLECTION";
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            int found = 0;
            text.Append("<b>POWER-UPS  •  ");
            for (int i = 0; i < 6; i++)
            {
                bool discovered = PlayerMetaProgress.HasDiscoveredPowerUp(i);
                if (discovered) found++;
                if (i > 0) text.Append("  •  ");
                text.Append(discovered ? "<color=#79E89B>" : "<color=#7D8B91>")
                    .Append(discovered ? PowerUpDisplayName((PowerUpType)i) : "???")
                    .Append("</color>");
            }
            text.Append("\n<color=#FFE07B>DISCOVERED  ").Append(found).AppendLine(" / 6</color>\n<b>WORLD BOSSES</b>  ");
            for (int world = 0; world < CampaignLevelCatalog.WorldCount; world++)
            {
                bool defeated = PlayerMetaProgress.HasDefeatedWorldBoss(world);
                if (world > 0) text.Append("  •  ");
                text.Append(defeated ? "<color=#79E89B>" : "<color=#7D8B91>")
                    .Append(CampaignLevelCatalog.WorldName(world * CampaignLevelCatalog.LevelsPerWorld + 1))
                    .Append(defeated ? " DEFEATED</color>" : " ???</color>");
            }
            text.AppendLine();
            int[] treasureLevels = { 3, 13 };
            text.Append("<b>TREASURES</b>  ");
            for (int i = 0; i < treasureLevels.Length; i++)
            {
                bool foundTreasure = PlayerMetaProgress.HasFoundTreasure(treasureLevels[i]);
                if (i > 0) text.Append("  •  ");
                text.Append(foundTreasure ? "<color=#79E89B>" : "<color=#7D8B91>")
                    .Append("LEVEL ").Append(treasureLevels[i])
                    .Append(foundTreasure ? " — FOUND</color>" : " — HIDDEN</color>");
            }
            text.Append("\n<color=#FFE07B>RARE GEMS COLLECTED  •  ")
                .Append(PlayerMetaProgress.RareGemsCollected).AppendLine(" / 2</color>");
            int unlockedCharacters = 0;
            for (int i = 0; i < PlayerPreferences.CharacterCount; i++)
            {
                if (PlayerPreferences.IsCharacterUnlocked(i)) unlockedCharacters++;
            }
            text.Append("<b>PLAYABLE MONSTERS  •  ").Append(unlockedCharacters).Append(" / ")
                .Append(PlayerPreferences.CharacterCount).AppendLine(" UNLOCKED</b>");
            for (int i = 0; i < PlayerPreferences.CharacterCount; i++)
            {
                bool characterUnlocked = PlayerPreferences.IsCharacterUnlocked(i);
                text.Append(characterUnlocked ? "<color=#FFE07B>" : "<color=#7D8B91>")
                    .Append(characterUnlocked ? PlayerCharacterVisual.NameFor(i) : "LOCKED MONSTER")
                    .Append("</color>  —  ")
                    .AppendLine(characterUnlocked ? PlayerCharacterVisual.DescriptionFor(i) :
                        "Unlock for " + PlayerPreferences.GloomCyclopsUnlockCost + " coins.");
            }
            text.AppendLine("\n<b>ENEMY FIELD GUIDE</b>");
            for (int i = 0; i < 6; i++)
            {
                bool defeated = PlayerMetaProgress.HasDefeatedEnemy(i);
                text.Append(defeated ? "<color=#79E89B>[X] " : "<color=#7D8B91>◇  ")
                    .Append(defeated ? EnemyTypeName((MonsterEnemyType)i) : "Unknown Monster")
                    .Append("  —  ").AppendLine(EnemyTypeDescription((MonsterEnemyType)i) + "</color>");
            }
            progressionBodyText.text = text.ToString();
        }
        else
        {
            progressionTitleText.text = "UPGRADE SHOP";
            progressionBodyText.text = "Spend collected coins on permanent, balanced upgrades.\nBonuses apply in every campaign level and survival run.";
            string[] names =
            {
                "SPEED BOOTS", "WEAPON CORE", "POWER-UP CHARM", "RAPID TRIGGER",
                "LONG-RANGE BARREL", "TWIN VOLLEY", "HEART RESERVE"
            };
            string[] effects =
            {
                "+0.25 movement speed per rank", "+2 projectile force and damage per rank",
                "+1 second power-up duration per rank", "Faster firing during Rapid Fire",
                "+0.5 seconds projectile range per rank", "Unlock a balanced spread shot",
                "+1 starting life per rank (max five lives)"
            };
            for (int i = 0; i < shopUpgradeButtons.Length; i++)
            {
                int level = PlayerMetaProgress.UpgradeLevel(i);
                int maxRank = PlayerMetaProgress.UpgradeMaxRank(i);
                bool maxed = PlayerMetaProgress.IsUpgradeMaxed(i);
                int cost = PlayerMetaProgress.UpgradeCost(i);
                shopUpgradeLabels[i].text = names[i] + "   •   RANK " + level + "/" + maxRank + "   •   " + effects[i] +
                    (maxed ? "   •   MAX" : "   •   " + cost + " COINS");
                shopUpgradeButtons[i].interactable = !maxed && PlayerWallet.Balance >= cost;
                shopUpgradeLabels[i].enableAutoSizing = true;
                shopUpgradeLabels[i].fontSizeMin = 11f;
                shopUpgradeLabels[i].fontSizeMax = 15f;
            }
        }
        progressionWalletText.text = "WALLET  •  " + PlayerWallet.Balance.ToString("N0") + " COINS";
    }

    private static string PowerUpDisplayName(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.SpeedBoost: return "Speed Boost";
            case PowerUpType.RapidFire: return "Rapid Fire";
            case PowerUpType.CoinMagnet: return "Coin Magnet";
            case PowerUpType.DoubleDamage: return "Double Damage";
            case PowerUpType.InvincibilityShield: return "Invincibility Shield";
            default: return "Health Boost";
        }
    }

    private static string EnemyTypeName(MonsterEnemyType type)
    {
        switch (type)
        {
            case MonsterEnemyType.FastChaser: return "FAST MONSTER";
            case MonsterEnemyType.FlyingRaider: return "FLYING RAIDER";
            case MonsterEnemyType.ArmoredGuard: return "ARMORED GUARD";
            case MonsterEnemyType.Exploder: return "EXPLODER";
            case MonsterEnemyType.RangedSpitter: return "RANGED SPITTER";
            default: return "ELITE";
        }
    }

    private static string EnemyTypeDescription(MonsterEnemyType type)
    {
        switch (type)
        {
            case MonsterEnemyType.FastChaser: return "quick pursuit";
            case MonsterEnemyType.FlyingRaider: return "aerial bolts";
            case MonsterEnemyType.ArmoredGuard: return "extra armor";
            case MonsterEnemyType.Exploder: return "close blast";
            case MonsterEnemyType.RangedSpitter: return "homing shots";
            default: return "elite health and shots";
        }
    }

    private void PurchaseShopUpgrade(int index)
    {
        bool purchased = PlayerMetaProgress.TryPurchaseUpgrade(index);
        RefreshProgressionPanel(purchased
            ? (index == 6 ? "HEART RESERVE SAVED — BONUS LIVES APPLY TO NEW CAMPAIGNS." : "UPGRADE PURCHASED — SAVED TO YOUR PROFILE.")
            : PlayerMetaProgress.IsUpgradeMaxed(index) ? "THIS UPGRADE IS AT MAX RANK." : "NOT ENOUGH COINS.");
        UpdateMenuStatus();
    }

    private void StartSurvivalRun()
    {
        Time.timeScale = 1f;
        SurvivalMode.Begin();
        ScoreManager.totalScore = 0;
        ScoreManager.ResumeCampaignOnLoad = false;
        PlayerPreferences.Apply();
        SceneManager.LoadScene("Level 1");
    }

    private void CloseCharacterSelection()
    {
        previewCharacterIndex = PlayerPreferences.SelectedCharacter;
        previewSkinIndex = PlayerPreferences.SelectedSkin;
        if (characterSelectionRoot != null)
        {
            characterSelectionRoot.SetActive(false);
        }
        PlayerCharacterVisual.SetShowcaseSelection(PlayerPreferences.SelectedCharacter);
        PlayerCharacterVisual.SetShowcaseSkin(PlayerPreferences.SelectedCharacter, PlayerPreferences.SelectedSkin);
        if (menuFeatureButtons != null)
        {
            menuFeatureButtons.SetActive(true);
        }
        if (menuWorldStrip != null)
        {
            menuWorldStrip.SetActive(true);
        }
    }

    private void BuildWorldMapPanel()
    {
        if (menuCanvas == null || worldMapPanel != null)
        {
            return;
        }

        worldMapPanel = new GameObject("World Map Panel", typeof(RectTransform), typeof(Image));
        worldMapPanel.transform.SetParent(menuCanvas.transform, false);
        RectTransform overlayRect = worldMapPanel.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlayImage = worldMapPanel.GetComponent<Image>();
        overlayImage.color = new Color(0.025f, 0.045f, 0.06f, 0.78f);
        overlayImage.raycastTarget = true;

        GameObject panel = new GameObject("World Map Card", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(worldMapPanel.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(panelRect, Vector2.zero, new Vector2(740f, 460f));
        Image panelImage = panel.GetComponent<Image>();
        panelImage.sprite = RuntimeUI.GetButtonSprite();
        panelImage.type = Image.Type.Sliced;
        panelImage.color = new Color(0.07f, 0.14f, 0.16f, 0.99f);
        Outline panelOutline = panel.AddComponent<Outline>();
        panelOutline.effectColor = new Color(1f, 0.72f, 0.2f, 0.95f);
        panelOutline.effectDistance = new Vector2(3f, -3f);

        worldMapTitleText = RuntimeUI.CreateText(panel.transform, "World Map Title", string.Empty,
            new Vector2(0f, 175f), new Vector2(540f, 52f), 32f, TextAlignmentOptions.Center, uiFont);
        worldMapTitleText.fontStyle = FontStyles.Bold;
        worldMapTitleText.color = new Color(1f, 0.84f, 0.35f);

        previousWorldButton = RuntimeUI.CreateButton(panel.transform, "Previous World Button", "‹",
            new Vector2(-315f, 175f), new Vector2(52f, 44f), () => ChangeWorldMapWorld(-1), uiFont);
        nextWorldButton = RuntimeUI.CreateButton(panel.transform, "Next World Button", "›",
            new Vector2(315f, 175f), new Vector2(52f, 44f), () => ChangeWorldMapWorld(1), uiFont);
        PresentationStyler.StyleButton(previousWorldButton, new Color(0.12f, 0.35f, 0.48f));
        PresentationStyler.StyleButton(nextWorldButton, new Color(0.12f, 0.35f, 0.48f));

        for (int i = 0; i < worldLevelButtons.Length; i++)
        {
            int slotIndex = i;
            worldLevelButtons[i] = RuntimeUI.CreateButton(panel.transform,
                "World Map Level Slot " + (i + 1),
                string.Empty,
                new Vector2(-250f + i * 125f, 34f),
                new Vector2(108f, 114f),
                () => SelectWorldMapLevel(slotIndex),
                uiFont);
            PresentationStyler.StyleButton(worldLevelButtons[i], new Color(0.15f, 0.56f, 0.22f));
            worldLevelLabels[i] = worldLevelButtons[i].GetComponentInChildren<TMP_Text>(true);
            worldLevelLabels[i].fontSize = 16f;
            worldLevelLabels[i].enableAutoSizing = true;
            worldLevelLabels[i].fontSizeMin = 11f;
            worldLevelLabels[i].fontSizeMax = 16f;
        }

        worldMapDetailText = RuntimeUI.CreateText(panel.transform, "World Map Hint",
            "Complete an unlocked level to open the next route.",
            new Vector2(0f, -90f), new Vector2(620f, 42f), 16f,
            TextAlignmentOptions.Center, uiFont);
        Button back = RuntimeUI.CreateButton(panel.transform, "World Map Back Button", "BACK",
            new Vector2(0f, -207f), new Vector2(200f, 40f), CloseWorldMap, uiFont);
        PresentationStyler.StyleButton(back, new Color(0.12f, 0.35f, 0.48f));

        secretBonusLevelButton = RuntimeUI.CreateButton(panel.transform,
            "Secret Bonus Level Button", "SECRET BONUS • LOCKED",
            new Vector2(0f, -150f), new Vector2(390f, 42f), PlaySecretBonusLevel, uiFont);
        secretBonusLevelLabel = secretBonusLevelButton.GetComponentInChildren<TMP_Text>(true);
        secretBonusLevelLabel.enableAutoSizing = true;
        secretBonusLevelLabel.fontSizeMin = 14f;
        secretBonusLevelLabel.fontSizeMax = 18f;
        PresentationStyler.StyleButton(secretBonusLevelButton, new Color(0.72f, 0.43f, 0.1f));

        worldMapPanel.SetActive(false);
        worldMapPanel.transform.SetAsLastSibling();
    }

    private void BuildMenuWorldStrip()
    {
        if (menuCanvas == null || menuWorldStrip != null) return;
        menuWorldStrip = new GameObject("Main Menu World Level Strip", typeof(RectTransform));
        menuWorldStrip.transform.SetParent(menuCanvas.transform, false);
        RectTransform root = menuWorldStrip.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 0f);
        root.anchorMax = new Vector2(0.5f, 0f);
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0f, 8f);
        root.sizeDelta = new Vector2(760f, 96f);

        menuWorldNameText = RuntimeUI.CreateText(menuWorldStrip.transform, "Current World Label", string.Empty,
            new Vector2(0f, 76f), new Vector2(460f, 27f), 18f, TextAlignmentOptions.Center, uiFont);
        menuWorldNameText.fontStyle = FontStyles.Bold;
        menuWorldNameText.color = new Color(1f, 0.84f, 0.38f);
        menuWorldNameText.outlineWidth = 0.12f;
        menuWorldNameText.outlineColor = new Color(0.02f, 0.035f, 0.04f, 1f);

        Button previous = RuntimeUI.CreateButton(menuWorldStrip.transform, "Previous World Strip Button", "‹",
            new Vector2(-330f, 19f), new Vector2(48f, 42f), () => ChangeMenuWorld(-1), uiFont);
        Button next = RuntimeUI.CreateButton(menuWorldStrip.transform, "Next World Strip Button", "›",
            new Vector2(330f, 19f), new Vector2(48f, 42f), () => ChangeMenuWorld(1), uiFont);
        PresentationStyler.StyleButton(previous, new Color(0.1f, 0.38f, 0.49f));
        PresentationStyler.StyleButton(next, new Color(0.1f, 0.38f, 0.49f));

        for (int i = 0; i < menuWorldLevelButtons.Length; i++)
        {
            int slot = i;
            menuWorldLevelButtons[i] = RuntimeUI.CreateButton(menuWorldStrip.transform,
                "Main Menu Level Slot " + (i + 1), string.Empty,
                new Vector2(-230f + i * 115f, 19f), new Vector2(78f, 42f),
                () => SelectMenuWorldLevel(slot), uiFont);
            menuWorldLevelLabels[i] = menuWorldLevelButtons[i].GetComponentInChildren<TMP_Text>(true);
            PresentationStyler.StyleButton(menuWorldLevelButtons[i], new Color(0.18f, 0.57f, 0.24f));
            menuWorldLevelLabels[i].fontSize = 15f;
        }

        int currentLevel = GameProgress.HasCampaignInProgress ? GameProgress.CampaignLevel : GameProgress.HighestUnlockedLevel;
        worldMapWorldIndex = CampaignLevelCatalog.WorldIndex(currentLevel);
        RefreshMenuWorldStrip();
    }

    private void RefreshMenuWorldStrip()
    {
        if (menuWorldNameText == null) return;
        int representativeLevel = worldMapWorldIndex * CampaignLevelCatalog.LevelsPerWorld + 1;
        menuWorldNameText.text = "WORLD " + (worldMapWorldIndex + 1) + "  •  " + CampaignLevelCatalog.WorldName(representativeLevel);
        int highestUnlocked = GameProgress.HighestUnlockedLevel;
        for (int i = 0; i < menuWorldLevelButtons.Length; i++)
        {
            int level = worldMapWorldIndex * CampaignLevelCatalog.LevelsPerWorld + i + 1;
            bool unlocked = level <= highestUnlocked;
            bool completed = GameProgress.IsLevelCompleted(level);
            menuWorldLevelButtons[i].interactable = unlocked;
            menuWorldLevelButtons[i].GetComponent<Image>().color = unlocked
                ? completed ? new Color(1f, 0.89f, 0.48f) : Color.white
                : new Color(0.45f, 0.48f, 0.5f, 0.85f);
            if (menuWorldLevelLabels[i] != null)
            {
                menuWorldLevelLabels[i].text = completed ? "OK " + CampaignLevelCatalog.LevelInWorld(level)
                    : unlocked ? CampaignLevelCatalog.LevelInWorld(level).ToString() : "LOCK";
            }
        }
    }

    private void ChangeMenuWorld(int direction)
    {
        worldMapWorldIndex = Mathf.Clamp(worldMapWorldIndex + direction, 0, CampaignLevelCatalog.WorldCount - 1);
        RefreshMenuWorldStrip();
    }

    private void SelectMenuWorldLevel(int slot)
    {
        int level = worldMapWorldIndex * CampaignLevelCatalog.LevelsPerWorld + slot + 1;
        if (GameProgress.IsLevelUnlocked(level)) StartCampaignAtLevel(level);
    }

    private void OpenWorldMap()
    {
        int currentLevel = GameProgress.HasCampaignInProgress
            ? GameProgress.CampaignLevel
            : GameProgress.HighestUnlockedLevel;
        worldMapWorldIndex = CampaignLevelCatalog.WorldIndex(currentLevel);
        RefreshWorldMap();
        if (worldMapPanel != null)
        {
            worldMapPanel.SetActive(true);
            worldMapPanel.transform.SetAsLastSibling();
        }
    }

    private void RefreshWorldMap()
    {
        if (secretBonusLevelButton != null)
        {
            bool bonusUnlocked = SecretBonusLevelMode.IsUnlocked;
            secretBonusLevelButton.interactable = bonusUnlocked;
            secretBonusLevelButton.GetComponent<Image>().color = bonusUnlocked
                ? Color.white
                : new Color(0.5f, 0.48f, 0.44f, 0.9f);
            if (secretBonusLevelLabel != null)
            {
                secretBonusLevelLabel.text = bonusUnlocked
                    ? "SECRET BONUS  •  PLAY  •  BEST " + SecretBonusLevelMode.HighScore
                    : "SECRET BONUS  •  FIND A TREASURE CHEST";
            }
        }

        if (worldMapTitleText != null)
        {
            int representativeLevel = worldMapWorldIndex * CampaignLevelCatalog.LevelsPerWorld + 1;
            worldMapTitleText.text = $"WORLD {worldMapWorldIndex + 1}  •  {CampaignLevelCatalog.WorldName(representativeLevel)}";
        }
        if (previousWorldButton != null)
        {
            previousWorldButton.interactable = worldMapWorldIndex > 0;
        }
        if (nextWorldButton != null)
        {
            nextWorldButton.interactable = worldMapWorldIndex < CampaignLevelCatalog.WorldCount - 1;
        }

        int highestUnlocked = GameProgress.HighestUnlockedLevel;
        for (int i = 0; i < worldLevelButtons.Length; i++)
        {
            if (worldLevelButtons[i] == null)
            {
                continue;
            }
            int level = worldMapWorldIndex * CampaignLevelCatalog.LevelsPerWorld + i + 1;
            bool unlocked = level <= highestUnlocked;
            bool completed = GameProgress.IsLevelCompleted(level);
            worldLevelButtons[i].interactable = unlocked;
            worldLevelButtons[i].GetComponent<Image>().color = unlocked
                ? completed ? new Color(1f, 0.93f, 0.63f) : Color.white
                : new Color(0.45f, 0.48f, 0.5f, 0.88f);
            if (worldLevelLabels[i] != null)
            {
                string status;
                if (!unlocked)
                {
                    status = "LOCKED";
                }
                else if (completed)
                {
                    status = "CLEARED";
                }
                else if (GameProgress.HasCampaignInProgress && GameProgress.CampaignLevel == level)
                {
                    status = "IN PROGRESS";
                }
                else
                {
                    status = "AVAILABLE";
                }

                worldLevelLabels[i].text = $"LEVEL {level}\n{CampaignLevelCatalog.LevelName(level)}\n{status}";
            }
        }
    }

    private void ChangeWorldMapWorld(int direction)
    {
        worldMapWorldIndex = Mathf.Clamp(worldMapWorldIndex + direction, 0,
            CampaignLevelCatalog.WorldCount - 1);
        RefreshWorldMap();
        RefreshMenuWorldStrip();
    }

    private void SelectWorldMapLevel(int slotIndex)
    {
        int level = worldMapWorldIndex * CampaignLevelCatalog.LevelsPerWorld + slotIndex + 1;
        if (GameProgress.IsLevelUnlocked(level))
        {
            StartCampaignAtLevel(level);
        }
    }

    private void PlaySecretBonusLevel()
    {
        if (!SecretBonusLevelMode.IsUnlocked)
        {
            return;
        }

        Time.timeScale = 1f;
        ScoreManager.totalScore = 0;
        ScoreManager.ResumeCampaignOnLoad = false;
        SecretBonusLevelMode.Begin();
        SceneManager.LoadScene(SecretBonusLevelMode.SceneName);
    }

    private void CloseWorldMap()
    {
        if (worldMapPanel != null)
        {
            worldMapPanel.SetActive(false);
        }
    }

    private void ChangeCharacterSelection(int direction)
    {
        previewCharacterIndex = (previewCharacterIndex + direction + PlayerPreferences.CharacterCount) % PlayerPreferences.CharacterCount;
        UpdateCharacterSelectionLabel();
    }

    private void UpdateCharacterSelectionLabel()
    {
        int selected = Mathf.Clamp(previewCharacterIndex, 0, PlayerPreferences.CharacterCount - 1);
        bool unlocked = PlayerPreferences.IsCharacterUnlocked(selected);
        if (characterSelectionText != null)
        {
            characterSelectionText.text = (unlocked ? "<color=#FFD45A>PLAY AS:</color> " : "<color=#FF8D6B>LOCKED:</color> ") +
                PlayerCharacterVisual.NameFor(selected).ToUpperInvariant();
        }
        if (characterDescriptionText != null)
        {
            characterDescriptionText.text = unlocked ? PlayerCharacterVisual.DescriptionFor(selected) :
                PlayerCharacterVisual.DescriptionFor(selected) + " • UNLOCK TO PLAY";
        }
        PlayerCharacterVisual.SetShowcaseSelection(selected);
        PlayerCharacterVisual.SetShowcaseSkin(selected, unlocked ? previewSkinIndex : 0);
        UpdateCharacterActionLabel();
        UpdateSkinSelectionLabels();
    }

    private void BuildContinueButton()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null || canvas.transform.Find("ContinueButton") != null)
        {
            return;
        }

        RuntimeUI.CreateButton(
            canvas.transform,
            "ContinueButton",
            GetContinueLabel(),
            new Vector2(0f, -80f),
            new Vector2(250f, 60f),
            ContinueGame,
            uiFont
        );
    }

    private void BuildMenuStatus()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null || canvas.transform.Find("MenuStatusText") != null)
        {
            return;
        }

        menuStatusText = RuntimeUI.CreateText(
            canvas.transform,
            "MenuStatusText",
            string.Empty,
            Vector2.zero,
            new Vector2(300f, 90f),
            18f,
            TextAlignmentOptions.Left,
            uiFont
        );

        RectTransform statusRect = menuStatusText.rectTransform;
        statusRect.anchorMin = new Vector2(0f, 0.5f);
        statusRect.anchorMax = new Vector2(0f, 0.5f);
        statusRect.pivot = new Vector2(0f, 0.5f);
        statusRect.anchoredPosition = new Vector2(18f, 0f);
    }

    private void UpdateMenuStatus()
    {
        if (menuStatusText != null)
        {
            menuStatusText.text = $"DIFFICULTY: {PlayerPreferences.Difficulty.ToString().ToUpperInvariant()}";
        }
        if (menuCoinBalanceText != null)
        {
            menuCoinBalanceText.text = $"<color=#FFD45A>● COINS</color>  {PlayerWallet.Balance:N0}";
        }
        if (menuProgressText != null)
        {
            int highScore = PlayerPrefs.GetInt("HighScore", 0);
            int progressLevel = GameProgress.HasCampaignInProgress
                ? GameProgress.CampaignLevel
                : GameProgress.HighestUnlockedLevel;
            menuProgressText.text =
                $"<color=#FFD45A>BEST SCORE</color>  {highScore:N0}\n<color=#FFD45A>CAMPAIGN</color>  LEVEL {progressLevel} / {CampaignLevelCatalog.LevelCount}";
        }

        Transform continueButton = Object.FindFirstObjectByType<Canvas>()?.transform.Find("ContinueButton");
        TMP_Text label = continueButton != null
            ? continueButton.GetComponentInChildren<TMP_Text>(true)
            : null;
        if (label != null)
        {
            label.text = GetContinueLabel();
        }
        RefreshMenuWorldStrip();
    }

    private string GetContinueLabel()
    {
        return "CONTINUE";
    }

    private void OnMusicVolumeChanged(float value)
    {
        PlayerPreferences.SetMusicVolume(value);
        if (musicValueText != null)
        {
            musicValueText.text = $"Music Volume: {Mathf.RoundToInt(value * 100f)}%";
        }
    }

    private void OnSoundVolumeChanged(float value)
    {
        PlayerPreferences.SetSoundVolume(value);
        if (soundValueText != null)
        {
            soundValueText.text = $"Sound Effects Volume: {Mathf.RoundToInt(value * 100f)}%";
        }
    }

    private void OnMouseSensitivityChanged(float value)
    {
        PlayerPreferences.SetMouseSensitivity(SliderToSensitivity(value));
        UpdateSettingsLabels();
    }

    private void ToggleFullscreen()
    {
        PlayerPreferences.SetFullscreen(!PlayerPreferences.Fullscreen);
        UpdateSettingsLabels();
    }

    private void ToggleEasierControls()
    {
        PlayerPreferences.SetEasierControls(!PlayerPreferences.EasierControls);
        UpdateSettingsLabels();
    }

    private void ToggleInvertMouseY()
    {
        PlayerPreferences.SetInvertMouseY(!PlayerPreferences.InvertMouseY);
        UpdateSettingsLabels();
    }

    private void CycleGraphicsQuality()
    {
        int count = Mathf.Max(1, QualitySettings.names.Length);
        PlayerPreferences.SetGraphicsQualityLevel((PlayerPreferences.GraphicsQualityLevel + 1) % count);
        UpdateSettingsLabels();
    }

    private void CycleDifficulty()
    {
        int next = ((int)PlayerPreferences.Difficulty + 1) % 4;
        PlayerPreferences.SetDifficulty((LevelDifficulty)next);
        UpdateSettingsLabels();
        UpdateMenuStatus();
    }

    private void UpdateSettingsLabels()
    {
        if (musicValueText != null)
        {
            musicValueText.text =
                $"Music Volume: {Mathf.RoundToInt(PlayerPreferences.MusicVolume * 100f)}%";
        }

        if (soundValueText != null)
        {
            soundValueText.text =
                $"Sound Effects Volume: {Mathf.RoundToInt(PlayerPreferences.SoundVolume * 100f)}%";
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(PlayerPreferences.MusicVolume);
        }

        if (soundSlider != null)
        {
            soundSlider.SetValueWithoutNotify(PlayerPreferences.SoundVolume);
        }

        if (mouseSensitivityValueText != null)
        {
            mouseSensitivityValueText.text = $"Mouse Sensitivity: {PlayerPreferences.MouseSensitivity:0.0}";
        }

        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.SetValueWithoutNotify(SensitivityToSlider(PlayerPreferences.MouseSensitivity));
        }

        if (fullscreenButtonText != null)
        {
            string state = PlayerPreferences.Fullscreen ? "On" : "Off";
            fullscreenButtonText.text = "Fullscreen: " + state;
        }

        if (easierControlsButtonText != null)
        {
            easierControlsButtonText.text = "Movement Assist: " + (PlayerPreferences.EasierControls ? "Easier" : "Normal");
        }

        if (difficultyButtonText != null)
        {
            difficultyButtonText.text = "Difficulty: " + PlayerPreferences.Difficulty;
        }

        if (invertMouseYButtonText != null)
        {
            invertMouseYButtonText.text = "Invert Mouse Y: " + (PlayerPreferences.InvertMouseY ? "On" : "Off");
        }

        if (graphicsQualityButtonText != null)
        {
            graphicsQualityButtonText.text = "Graphics Quality: " + PlayerPreferences.GraphicsQualityName;
        }
    }

    private static float SensitivityToSlider(float sensitivity)
    {
        return Mathf.InverseLerp(0.5f, 6f, sensitivity);
    }

    private static float SliderToSensitivity(float sliderValue)
    {
        return Mathf.Lerp(0.5f, 6f, Mathf.Clamp01(sliderValue));
    }
}
