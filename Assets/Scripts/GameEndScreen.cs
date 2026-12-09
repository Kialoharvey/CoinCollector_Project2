using TMPro;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the common Game Over and final Victory overlays for gameplay scenes.
/// </summary>
public class GameEndScreen : MonoBehaviour
{
    private ScoreManager scoreManager;
    private GameObject overlayRoot;
    private TMP_Text titleText;
    private TMP_Text resultText;
    private Button restartButton;
    private Button mainMenuButton;
    private TMP_Text restartLabel;
    private GameObject leaderboardRoot;
    private TMP_Text leaderboardEntriesText;
    private TMP_Text leaderboardStatusText;
    private TMP_InputField leaderboardNameInput;
    private Button saveLeaderboardNameButton;
    private bool initialized;
    private bool continueToNextLevel;
    private int leaderboardRequestId;

    public void Initialize(ScoreManager owner)
    {
        scoreManager = owner;
        if (initialized)
        {
            return;
        }

        Build();
        initialized = true;
    }

    public void ShowGameOver(int finalScore)
    {
        Show("GAME OVER!", $"Final Score: {finalScore}", "Restart");
        ShowOnlineLeaderboard(finalScore);
    }

    public void ShowVictory(int finalScore, int highScore)
    {
        Show(
            "YOU WIN!",
            $"All 15 Levels Completed\nFinal Score: {finalScore}   •   High Score: {highScore}",
            "Play Again"
        );
        ShowOnlineLeaderboard(finalScore);
    }

    public void ShowLevelComplete(int completedLevel, int nextLevel, int finalScore, int highScore)
    {
        Show(
            "LEVEL " + completedLevel + " CLEARED!",
            $"{CampaignLevelCatalog.LevelName(completedLevel)}\nLEVEL {nextLevel} UNLOCKED  •  SCORE {finalScore}  •  BEST {highScore}",
            "NEXT LEVEL"
        );
        continueToNextLevel = true;
    }

    public void ShowSurvivalResults(int finalScore, int highScore)
    {
        Show(
            "SURVIVAL OVER",
            $"Run Score: {finalScore}   •   Survival Best: {highScore}\nYour campaign progress was kept.",
            "Run Again"
        );
    }

    public void ShowSecretBonusResults(bool victory, int finalScore, int highScore, int coinsCollected)
    {
        Show(
            victory ? "BONUS LEVEL COMPLETE!" : "BONUS RUN OVER",
            $"Coins: {coinsCollected} / {SecretBonusLevelMode.CoinGoal}   •   Score: {finalScore}\nSecret Best: {highScore}",
            "Try Again"
        );
    }

    private void Build()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = Object.FindFirstObjectByType<Canvas>();
        }

        if (canvas == null)
        {
            Debug.LogError("GameEndScreen could not find a Canvas.");
            return;
        }

        TMP_FontAsset font = RuntimeUI.FindFont();

        overlayRoot = new GameObject(
            "GameEndOverlay",
            typeof(RectTransform),
            typeof(Image)
        );
        overlayRoot.transform.SetParent(canvas.transform, false);

        RectTransform overlayRect = overlayRoot.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image overlayImage = overlayRoot.GetComponent<Image>();
        overlayImage.color = new Color(0.025f, 0.045f, 0.075f, 0.88f);
        overlayImage.raycastTarget = true;

        GameObject panel = new GameObject(
            "End Screen Panel",
            typeof(RectTransform),
            typeof(Image)
        );
        panel.transform.SetParent(overlayRoot.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(panelRect, Vector2.zero, new Vector2(620f, 590f));

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.055f, 0.11f, 0.16f, 1f);
        panelImage.sprite = RuntimeUI.GetButtonSprite();
        panelImage.type = panelImage.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        panelImage.raycastTarget = true;

        titleText = RuntimeUI.CreateText(
            panel.transform,
            "End Screen Title",
            string.Empty,
            new Vector2(0f, 235f),
            new Vector2(560f, 70f),
            44f,
            TextAlignmentOptions.Center,
            font
        );

        resultText = RuntimeUI.CreateText(
            panel.transform,
            "End Screen Result",
            string.Empty,
            new Vector2(0f, 45f),
            new Vector2(540f, 90f),
            28f,
            TextAlignmentOptions.Center,
            font
        );
        resultText.fontStyle = FontStyles.Bold;
        resultText.color = new Color(0.91f, 0.96f, 0.94f);
        resultText.outlineWidth = 0.12f;
        resultText.outlineColor = new Color(0.015f, 0.045f, 0.065f, 0.8f);
        RuntimeUI.SetCenteredRect(resultText.rectTransform, new Vector2(0f, 145f), new Vector2(540f, 90f));

        BuildLeaderboardControls(panel.transform, font);

        GameObject existingRestart = GameObject.Find("RestartButton");
        if (existingRestart != null)
        {
            restartButton = existingRestart.GetComponent<Button>();
        }

        if (restartButton != null)
        {
            restartButton.transform.SetParent(panel.transform, false);
            RectTransform restartRect = restartButton.GetComponent<RectTransform>();
            RuntimeUI.SetCenteredRect(restartRect, new Vector2(-135f, -245f), new Vector2(240f, 64f));
            restartLabel = restartButton.GetComponentInChildren<TMP_Text>(true);
        }
        else
        {
            restartButton = RuntimeUI.CreateButton(
                panel.transform,
                "RestartButton",
                "Restart",
                new Vector2(-135f, -245f),
                new Vector2(240f, 64f),
                RestartGame,
                font
            );
            restartLabel = restartButton.GetComponentInChildren<TMP_Text>(true);
        }

        restartButton.onClick.RemoveAllListeners();
        restartButton.onClick.AddListener(RestartGame);

        mainMenuButton = RuntimeUI.CreateButton(
            panel.transform,
            "MainMenuButton",
            "Main Menu",
            new Vector2(135f, -245f),
            new Vector2(240f, 64f),
            ReturnToMenu,
            font
        );

        PresentationStyler.StyleButton(restartButton, new Color(0.1f, 0.49f, 0.37f));
        PresentationStyler.StyleButton(mainMenuButton, new Color(0.13f, 0.32f, 0.37f));

        restartButton.gameObject.SetActive(false);
        overlayRoot.SetActive(false);
        overlayRoot.transform.SetAsLastSibling();

        HideLegacyEndText("GameOverText");
        HideLegacyEndText("WinText");
        GameAudioFeedback.BindButtons(overlayRoot.transform);
    }

    private void Show(string title, string details, string restartText)
    {
        if (!initialized || overlayRoot == null)
        {
            return;
        }

        titleText.text = title;
        resultText.text = details;
        HideLeaderboardControls();
        continueToNextLevel = false;
        titleText.color = title == "YOU WIN!" || title.Contains("COMPLETE") || title.Contains("CLEARED")
            ? new Color(1f, 0.85f, 0.38f)
            : new Color(1f, 0.43f, 0.38f);

        if (restartLabel != null)
        {
            restartLabel.text = restartText;
        }

        restartButton.gameObject.SetActive(true);
        mainMenuButton.gameObject.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlayRoot.SetActive(true);
        overlayRoot.transform.SetAsLastSibling();
    }

    private void BuildLeaderboardControls(Transform parent, TMP_FontAsset font)
    {
        leaderboardRoot = new GameObject("Online Leaderboard", typeof(RectTransform));
        leaderboardRoot.transform.SetParent(parent, false);
        RectTransform rootRect = leaderboardRoot.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(rootRect, new Vector2(0f, -60f), new Vector2(570f, 300f));

        RuntimeUI.CreateText(
            leaderboardRoot.transform,
            "Online Leaderboard Heading",
            "ONLINE TOP 5",
            new Vector2(0f, 115f),
            new Vector2(540f, 38f),
            25f,
            TextAlignmentOptions.Center,
            font
        ).color = new Color(1f, 0.85f, 0.38f);

        leaderboardEntriesText = RuntimeUI.CreateText(
            leaderboardRoot.transform,
            "Online Leaderboard Entries",
            "Loading scores...",
            new Vector2(0f, 28f),
            new Vector2(540f, 135f),
            20f,
            TextAlignmentOptions.TopLeft,
            font
        );
        leaderboardEntriesText.color = new Color(0.91f, 0.96f, 0.94f);
        leaderboardEntriesText.enableWordWrapping = false;
        leaderboardEntriesText.overflowMode = TextOverflowModes.Ellipsis;

        leaderboardStatusText = RuntimeUI.CreateText(
            leaderboardRoot.transform,
            "Online Leaderboard Status",
            string.Empty,
            new Vector2(0f, -72f),
            new Vector2(540f, 30f),
            16f,
            TextAlignmentOptions.Center,
            font
        );
        leaderboardStatusText.color = new Color(0.58f, 0.9f, 0.83f);

        GameObject inputObject = new GameObject(
            "Leaderboard Display Name Input",
            typeof(RectTransform),
            typeof(Image),
            typeof(TMP_InputField)
        );
        inputObject.transform.SetParent(leaderboardRoot.transform, false);
        RuntimeUI.SetCenteredRect(inputObject.GetComponent<RectTransform>(), new Vector2(-90f, -125f), new Vector2(330f, 48f));
        Image inputBackground = inputObject.GetComponent<Image>();
        inputBackground.color = new Color(0.035f, 0.075f, 0.095f, 1f);
        inputBackground.raycastTarget = true;

        TMP_Text inputText = RuntimeUI.CreateText(
            inputObject.transform,
            "Text",
            string.Empty,
            Vector2.zero,
            new Vector2(306f, 42f),
            20f,
            TextAlignmentOptions.MidlineLeft,
            font
        );
        inputText.margin = new Vector4(10f, 0f, 8f, 0f);
        inputText.raycastTarget = false;

        TMP_Text placeholder = RuntimeUI.CreateText(
            inputObject.transform,
            "Placeholder",
            "Display name (1–24 chars)",
            Vector2.zero,
            new Vector2(306f, 42f),
            18f,
            TextAlignmentOptions.MidlineLeft,
            font
        );
        placeholder.color = new Color(0.57f, 0.64f, 0.65f);
        placeholder.margin = new Vector4(10f, 0f, 8f, 0f);
        placeholder.raycastTarget = false;

        leaderboardNameInput = inputObject.GetComponent<TMP_InputField>();
        leaderboardNameInput.textComponent = inputText;
        leaderboardNameInput.placeholder = placeholder;
        leaderboardNameInput.targetGraphic = inputBackground;
        leaderboardNameInput.characterLimit = 24;
        leaderboardNameInput.contentType = TMP_InputField.ContentType.Standard;
        leaderboardNameInput.lineType = TMP_InputField.LineType.SingleLine;
        leaderboardNameInput.caretWidth = 2;
        leaderboardNameInput.selectionColor = new Color(0.2f, 0.7f, 0.65f, 0.45f);

        saveLeaderboardNameButton = RuntimeUI.CreateButton(
            leaderboardRoot.transform,
            "Save Leaderboard Name Button",
            "SAVE NAME",
            new Vector2(195f, -125f),
            new Vector2(150f, 48f),
            SaveLeaderboardName,
            font
        );
        PresentationStyler.StyleButton(saveLeaderboardNameButton, new Color(0.35f, 0.29f, 0.61f));
        leaderboardRoot.SetActive(false);
    }

    private void ShowOnlineLeaderboard(int finalScore)
    {
        if (leaderboardRoot == null)
        {
            return;
        }

        int requestId = ++leaderboardRequestId;
        leaderboardRoot.SetActive(true);
        leaderboardEntriesText.text = "Loading scores...";
        leaderboardStatusText.text = "Connecting to the online leaderboard...";
        leaderboardNameInput.gameObject.SetActive(false);
        saveLeaderboardNameButton.gameObject.SetActive(false);

        LeaderboardManager manager = LeaderboardManager.Instance;
        if (manager == null || !manager.IsConfigured)
        {
            leaderboardEntriesText.text = "Online scores will appear here when the cloud service is configured.";
            leaderboardStatusText.text = "Your local high score is still saved on this device.";
            return;
        }

        manager.SubmitScore(finalScore, (qualified, error) =>
        {
            if (this == null || requestId != leaderboardRequestId || leaderboardRoot == null)
            {
                return;
            }

            if (qualified)
            {
                leaderboardStatusText.text = "Your score made the Top 5! Choose a display name.";
                leaderboardNameInput.text = manager.SavedDisplayName;
                leaderboardNameInput.gameObject.SetActive(true);
                saveLeaderboardNameButton.gameObject.SetActive(true);
            }
            else if (!string.IsNullOrEmpty(error))
            {
                leaderboardStatusText.text = error;
            }
            else
            {
                leaderboardStatusText.text = "Your score did not reach the current Top 5.";
            }

            RefreshOnlineLeaderboard(manager, requestId);
        });
    }

    private void RefreshOnlineLeaderboard(LeaderboardManager manager, int requestId)
    {
        manager.FetchTopScores((entries, error) =>
        {
            if (this == null || requestId != leaderboardRequestId || leaderboardRoot == null)
            {
                return;
            }

            if (entries == null || entries.Count == 0)
            {
                leaderboardEntriesText.text = string.IsNullOrEmpty(error) ? "No public scores yet." : error;
                return;
            }

            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < entries.Count; index++)
            {
                string name = string.IsNullOrWhiteSpace(entries[index].displayName)
                    ? "Anonymous"
                    : entries[index].displayName.Replace("<", string.Empty).Replace(">", string.Empty);
                builder.Append(index + 1).Append(". ").Append(name).Append("     ")
                    .Append(entries[index].score.ToString("N0"));
                if (index < entries.Count - 1)
                {
                    builder.AppendLine();
                }
            }

            leaderboardEntriesText.text = builder.ToString();
        });
    }

    private void SaveLeaderboardName()
    {
        LeaderboardManager manager = LeaderboardManager.Instance;
        if (manager == null)
        {
            leaderboardStatusText.text = "Online leaderboard is unavailable.";
            return;
        }

        saveLeaderboardNameButton.interactable = false;
        manager.SetDisplayName(leaderboardNameInput.text, (success, message) =>
        {
            if (this == null || leaderboardStatusText == null)
            {
                return;
            }

            saveLeaderboardNameButton.interactable = true;
            leaderboardStatusText.text = message;
            if (success)
            {
                leaderboardNameInput.gameObject.SetActive(false);
                saveLeaderboardNameButton.gameObject.SetActive(false);
                RefreshOnlineLeaderboard(manager, leaderboardRequestId);
            }
        });
    }

    private void HideLeaderboardControls()
    {
        leaderboardRequestId++;
        if (leaderboardRoot != null)
        {
            leaderboardRoot.SetActive(false);
        }
    }

    private void RestartGame()
    {
        if (scoreManager != null)
        {
            if (continueToNextLevel)
            {
                scoreManager.ContinueToNextLevel();
            }
            else
            {
                scoreManager.RestartGame();
            }
        }
    }

    private void ReturnToMenu()
    {
        if (scoreManager != null)
        {
            scoreManager.ReturnToMainMenu();
        }
    }

    private static void HideLegacyEndText(string objectName)
    {
        GameObject legacyText = GameObject.Find(objectName);
        if (legacyText != null)
        {
            legacyText.SetActive(false);
        }
    }
}
