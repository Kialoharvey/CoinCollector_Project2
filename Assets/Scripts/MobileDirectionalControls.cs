using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum MobileMovementDirection
{
    Forward,
    Backward,
    TurnLeft,
    TurnRight
}

/// <summary>Builds the shared, hold-to-move D-pad on each gameplay HUD.</summary>
[DisallowMultipleComponent]
public sealed class MobileDirectionalControls : MonoBehaviour
{
    private void Awake()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            BuildControls(canvas.transform);
        }
    }

    private static void BuildControls(Transform canvas)
    {
        if (canvas.Find("Mobile Directional Pad") != null)
        {
            return;
        }

        GameObject pad = new GameObject("Mobile Directional Pad", typeof(RectTransform), typeof(Image));
        pad.transform.SetParent(canvas, false);
        RectTransform padRect = pad.GetComponent<RectTransform>();
        padRect.anchorMin = Vector2.zero;
        padRect.anchorMax = Vector2.zero;
        padRect.pivot = Vector2.zero;
        padRect.anchoredPosition = new Vector2(18f, 18f);
        padRect.sizeDelta = new Vector2(224f, 224f);

        Image backing = pad.GetComponent<Image>();
        backing.sprite = RuntimeUI.GetButtonSprite();
        backing.type = backing.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        backing.color = new Color(0.025f, 0.07f, 0.09f, 0.48f);
        backing.raycastTarget = false;

        TMP_FontAsset font = RuntimeUI.FindFont();
        CreateButton(pad.transform, "Move Forward Button", "▲", new Vector2(78f, 154f),
            MobileMovementDirection.Forward, font);
        CreateButton(pad.transform, "Move Backward Button", "▼", new Vector2(78f, 10f),
            MobileMovementDirection.Backward, font);
        // Use broadly supported glyphs so the arrows render in the project's
        // bundled TextMesh Pro font on mobile and desktop alike.
        CreateButton(pad.transform, "Turn Left Button", "<", new Vector2(10f, 82f),
            MobileMovementDirection.TurnLeft, font);
        CreateButton(pad.transform, "Turn Right Button", ">", new Vector2(146f, 82f),
            MobileMovementDirection.TurnRight, font);
    }

    private static void CreateButton(Transform parent, string name, string glyph, Vector2 position,
        MobileMovementDirection direction, TMP_FontAsset font)
    {
        GameObject button = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(MobileDirectionalButton));
        button.transform.SetParent(parent, false);

        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(68f, 68f);

        Image image = button.GetComponent<Image>();
        image.sprite = RuntimeUI.GetButtonSprite();
        image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = new Color(0.08f, 0.28f, 0.31f, 0.9f);
        image.raycastTarget = true;

        MobileDirectionalButton input = button.GetComponent<MobileDirectionalButton>();
        input.Initialize(direction, image);

        TMP_Text label = RuntimeUI.CreateText(button.transform, "Arrow Glyph", glyph,
            Vector2.zero, new Vector2(68f, 68f), 34f, TextAlignmentOptions.Center, font);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 24f;
        label.fontSizeMax = 36f;
        label.color = new Color(1f, 0.91f, 0.62f);
        label.outlineWidth = 0.12f;
        label.outlineColor = new Color(0.01f, 0.035f, 0.04f, 0.85f);
        label.raycastTarget = false;
    }
}

/// <summary>Tracks pointer holds, including multiple touches, and gives press feedback.</summary>
[DisallowMultipleComponent]
public sealed class MobileDirectionalButton : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private readonly HashSet<int> heldPointers = new HashSet<int>();
    private MobileMovementDirection direction;
    private Image image;
    private PlayerMovement playerMovement;
    private Color idleColor;

    public void Initialize(MobileMovementDirection controlDirection, Image buttonImage)
    {
        direction = controlDirection;
        image = buttonImage;
        if (image != null)
        {
            idleColor = image.color;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        heldPointers.Add(eventData.pointerId);
        ApplyPressedState();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        heldPointers.Remove(eventData.pointerId);
        ApplyPressedState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // If a finger or mouse is dragged off the button, release it to avoid
        // leaving movement active after the pointer is no longer on the control.
        heldPointers.Remove(eventData.pointerId);
        ApplyPressedState();
    }

    private void ApplyPressedState()
    {
        bool isHeld = heldPointers.Count > 0;
        if (image != null)
        {
            image.color = isHeld ? new Color(0.22f, 0.58f, 0.46f, 0.98f) : idleColor;
        }

        transform.localScale = isHeld ? Vector3.one * 0.94f : Vector3.one;

        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }
        if (playerMovement != null)
        {
            playerMovement.SetMobileButton(direction, isHeld);
        }
    }

    private void OnDisable()
    {
        heldPointers.Clear();
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }
        if (playerMovement != null)
        {
            playerMovement.SetMobileButton(direction, false);
        }
    }
}
