using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Responsive, reusable first-run controls guide for menu and pause UI.</summary>
[DisallowMultipleComponent]
public sealed class ControlsGuidePanel : MonoBehaviour
{
    private GameObject overlay;
    private Canvas canvas;
    private Button closeButton;
    private UnityAction closeAction;
    private bool markSeenOnClose;

    public bool IsOpen => overlay != null && overlay.activeSelf;

    public static ControlsGuidePanel GetOrCreate(Canvas canvas)
    {
        if (canvas == null)
        {
            return null;
        }

        ControlsGuidePanel panel = canvas.GetComponent<ControlsGuidePanel>();
        return panel != null ? panel : canvas.gameObject.AddComponent<ControlsGuidePanel>();
    }

    public void Open(UnityAction onClose = null, bool markSeen = true)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        EnsureBuilt();
        if (overlay == null)
        {
            return;
        }

        closeAction = onClose;
        markSeenOnClose = markSeen;
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
    }

    public void Close()
    {
        if (overlay == null || !overlay.activeSelf)
        {
            return;
        }

        overlay.SetActive(false);
        if (markSeenOnClose)
        {
            PlayerPreferences.SetControlsGuideSeen(true);
        }

        UnityAction callback = closeAction;
        closeAction = null;
        callback?.Invoke();
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Close();
            return;
        }

        // Keep the first-run guide dismissible even if a build's UI input module
        // misses the pointer click after gameplay has locked the cursor.
        if (closeButton == null || !closeButton.isActiveAndEnabled || !Input.GetMouseButtonUp(0))
        {
            return;
        }

        RectTransform buttonRect = closeButton.transform as RectTransform;
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        if (buttonRect != null && RectTransformUtility.RectangleContainsScreenPoint(
            buttonRect, Input.mousePosition, eventCamera))
        {
            Close();
        }
    }

    private void EnsureBuilt()
    {
        if (overlay != null)
        {
            return;
        }

        canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            return;
        }

        GameObject overlayObject = new GameObject("Controls Guide Overlay", typeof(RectTransform), typeof(Image));
        overlayObject.transform.SetParent(transform, false);
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlayImage = overlayObject.GetComponent<Image>();
        overlayImage.color = new Color(0.008f, 0.02f, 0.035f, 0.86f);
        overlayImage.raycastTarget = true;

        GameObject card = new GameObject("Controls Guide Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlayObject.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        RectTransform canvasRect = canvas.transform as RectTransform;
        float canvasWidth = canvasRect != null ? canvasRect.rect.width : 800f;
        float canvasHeight = canvasRect != null ? canvasRect.rect.height : 600f;
        float cardWidth = Mathf.Min(700f, Mathf.Max(320f, canvasWidth - 36f));
        float cardHeight = Mathf.Min(520f, Mathf.Max(300f, canvasHeight - 28f));
        RuntimeUI.SetCenteredRect(cardRect, Vector2.zero, new Vector2(cardWidth, cardHeight));

        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = RuntimeUI.GetButtonSprite();
        cardImage.type = Image.Type.Sliced;
        cardImage.color = new Color(0.035f, 0.085f, 0.12f, 0.99f);
        cardImage.raycastTarget = true;
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(0.22f, 0.82f, 0.79f, 0.92f);
        outline.effectDistance = new Vector2(3f, -3f);

        TMP_FontAsset font = RuntimeUI.FindFont();
        TMP_Text title = RuntimeUI.CreateText(card.transform, "Controls Guide Title", "HOW TO PLAY",
            new Vector2(0f, cardHeight * 0.36f), new Vector2(cardWidth - 48f, 58f), 38f,
            TextAlignmentOptions.Center, font);
        title.fontStyle = FontStyles.Bold;
        title.fontWeight = FontWeight.Black;
        title.color = new Color(1f, 0.86f, 0.38f);
        title.outlineWidth = 0.16f;
        title.outlineColor = new Color(0.015f, 0.03f, 0.04f, 1f);

        TMP_Text instructions = RuntimeUI.CreateText(card.transform, "Controls Guide Instructions",
            "<b>MOVE</b>   WASD or Arrow Keys\n" +
            "<b>LOOK + FACE</b>   Move the mouse\n" +
            "<b>SHOOT</b>   Left Click or Space\n" +
            "<b>PAUSE / RESUME</b>   Esc or P\n\n" +
            "Collect coins to reach the level goal. Hearts add a life, and temporary power-ups are shown here on the HUD.",
            new Vector2(0f, 4f), new Vector2(cardWidth - 70f, cardHeight - 176f), 23f,
            TextAlignmentOptions.Center, font);
        instructions.enableAutoSizing = true;
        instructions.fontSizeMin = 17f;
        instructions.fontSizeMax = 23f;
        instructions.color = Color.white;
        instructions.outlineWidth = 0.08f;
        instructions.outlineColor = new Color(0.02f, 0.04f, 0.06f, 0.95f);

        closeButton = RuntimeUI.CreateButton(card.transform, "Controls Guide Close Button",
            "GOT IT", new Vector2(0f, -cardHeight * 0.39f), new Vector2(260f, 54f), Close, font);
        PresentationStyler.StyleButton(closeButton, new Color(0.16f, 0.58f, 0.23f));
        GameAudioFeedback.BindButtons(overlayObject.transform);

        overlay = overlayObject;
        overlay.SetActive(false);
    }
}
