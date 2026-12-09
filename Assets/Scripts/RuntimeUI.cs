using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Small helpers for the settings and end screens that are built at runtime.
/// </summary>
public static class RuntimeUI
{
    private static Sprite buttonSprite;

    public static TMP_FontAsset FindFont()
    {
        TMP_Text existingText = Object.FindFirstObjectByType<TMP_Text>();
        return existingText != null ? existingText.font : null;
    }

    public static TextMeshProUGUI CreateText(
        Transform parent,
        string objectName,
        string value,
        Vector2 position,
        Vector2 size,
        float fontSize,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        TMP_FontAsset font = null)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        SetCenteredRect(rect, position, size);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = font != null ? font : FindFont();
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    public static Button CreateButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 position,
        Vector2 size,
        UnityAction onClick,
        TMP_FontAsset font = null)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        SetCenteredRect(rect, position, size);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = GetButtonSprite();
        image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = new Color(0.1f, 0.42f, 0.39f, 1f);
        image.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);
        button.transition = Selectable.Transition.ColorTint;

        TextMeshProUGUI text = CreateText(
            buttonObject.transform,
            "Label",
            label,
            Vector2.zero,
            size,
            24f,
            TextAlignmentOptions.Center,
            font
        );
        text.color = Color.white;
        text.fontStyle = FontStyles.Bold;

        return button;
    }

    public static Slider CreateSlider(
        Transform parent,
        string objectName,
        Vector2 position,
        Vector2 size,
        float value,
        UnityAction<float> onValueChanged)
    {
        GameObject sliderObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Slider)
        );
        sliderObject.transform.SetParent(parent, false);

        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        SetCenteredRect(sliderRect, position, size);

        Image background = sliderObject.GetComponent<Image>();
        background.sprite = GetButtonSprite();
        background.color = new Color(0.08f, 0.12f, 0.16f, 1f);
        background.raycastTarget = true;

        RectTransform fillArea = CreateRect(sliderObject.transform, "Fill Area");
        fillArea.anchorMin = new Vector2(0f, 0.3f);
        fillArea.anchorMax = new Vector2(1f, 0.7f);
        fillArea.offsetMin = new Vector2(12f, 0f);
        fillArea.offsetMax = new Vector2(-12f, 0f);

        RectTransform fillRect = CreateRect(fillArea, "Fill");
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.sizeDelta = Vector2.zero;
        Image fillImage = fillRect.gameObject.AddComponent<Image>();
        fillImage.color = new Color(0.18f, 0.72f, 0.74f, 1f);
        fillImage.raycastTarget = true;

        RectTransform handleArea = CreateRect(sliderObject.transform, "Handle Area");
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(12f, 0f);
        handleArea.offsetMax = new Vector2(-12f, 0f);

        RectTransform handleRect = CreateRect(handleArea, "Handle");
        handleRect.anchorMin = new Vector2(0f, 0.5f);
        handleRect.anchorMax = new Vector2(0f, 0.5f);
        handleRect.sizeDelta = new Vector2(28f, size.y);
        Image handleImage = handleRect.gameObject.AddComponent<Image>();
        handleImage.sprite = GetButtonSprite();
        handleImage.color = Color.white;
        handleImage.raycastTarget = true;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = Mathf.Clamp01(value);
        slider.onValueChanged.AddListener(onValueChanged);

        return slider;
    }

    public static void SetCenteredRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static RectTransform CreateRect(Transform parent, string objectName)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child.GetComponent<RectTransform>();
    }

    public static Sprite GetButtonSprite()
    {
        if (buttonSprite == null)
        {
            buttonSprite = CreateRoundedButtonSprite();
        }

        return buttonSprite;
    }

    private static Sprite CreateRoundedButtonSprite()
    {
        const int width = 128;
        const int height = 64;
        const float radius = 12f;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Runtime Rounded UI Sprite";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - width * 0.5f) - (width * 0.5f - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - height * 0.5f) - (height * 0.5f - radius), 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float alpha = 1f - Mathf.Clamp01(distance + 0.5f);
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f,
            0u, SpriteMeshType.FullRect, new Vector4(18f, 18f, 18f, 18f));
    }
}
