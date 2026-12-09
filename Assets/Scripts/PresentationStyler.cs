using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared menu styling used by the existing MainMenuManager and GameEndScreen.
/// </summary>
public static class PresentationStyler
{
    private static Sprite roundSprite;
    private static Sprite circleSprite;
    private static Sprite clockRingSprite;
    private static Sprite menuBackgroundSprite;
    private static readonly Sprite[] menuButtonSprites = new Sprite[4];

    public static void ApplyMainMenu(Canvas canvas)
    {
        if (canvas == null)
        {
            return;
        }
        AddMenuWorldBackdrop();
        AddMenuBackdrop(canvas.transform);
        roundSprite = RuntimeUI.GetButtonSprite();
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        TMP_Text title = canvas.transform.Find("TitleText")?.GetComponent<TMP_Text>();
        if (title == null)
        {
            title = RuntimeUI.CreateText(canvas.transform, "TitleText", "MONSTER",
                new Vector2(0f, 244f), new Vector2(900f, 100f), 94f,
                TextAlignmentOptions.Center, RuntimeUI.FindFont());
        }
        ConfigureTitle(title, "MONSTER", new Vector2(0f, 244f), new Vector2(940f, 106f),
            new VertexGradient(
                new Color(0.9f, 1f, 0.35f), new Color(0.55f, 1f, 0.08f),
                new Color(0.15f, 0.7f, 0.02f), new Color(0.06f, 0.49f, 0.01f)));
        EnsureTitleOutlineLayer(canvas.transform, title, "MonsterTitleOutline", "MONSTER",
            new Vector2(0f, 244f), new Vector2(1080f, 132f));

        TMP_Text mayhemTitle = canvas.transform.Find("MayhemTitleText")?.GetComponent<TMP_Text>();
        if (mayhemTitle == null)
        {
            mayhemTitle = RuntimeUI.CreateText(canvas.transform, "MayhemTitleText", "MAYHEM",
                new Vector2(0f, 158f), new Vector2(940f, 106f), 94f,
                TextAlignmentOptions.Center, title.font);
        }
        ConfigureTitle(mayhemTitle, "MAYHEM", new Vector2(0f, 158f), new Vector2(940f, 106f),
            new VertexGradient(
                new Color(1f, 0.83f, 0.12f), new Color(1f, 0.55f, 0.04f),
                new Color(1f, 0.28f, 0.015f), new Color(0.83f, 0.055f, 0.025f)));
        EnsureTitleOutlineLayer(canvas.transform, mayhemTitle, "MayhemTitleOutline", "MAYHEM",
            new Vector2(0f, 158f), new Vector2(1080f, 132f));

        EnsureSubtitlePlate(canvas.transform);
        TMP_Text subtitle = canvas.transform.Find("MenuSubtitle")?.GetComponent<TMP_Text>();
        if (subtitle == null)
        {
            subtitle = RuntimeUI.CreateText(canvas.transform, "MenuSubtitle",
                "Collect Coins. Battle Monsters. Survive the Mayhem!",
                new Vector2(0f, 98f), new Vector2(900f, 44f), 20f,
                TextAlignmentOptions.Center, title.font);
        }
        RuntimeUI.SetCenteredRect(subtitle.rectTransform, new Vector2(0f, 98f), new Vector2(940f, 44f));
        subtitle.text = "Collect Coins. Battle Monsters. Survive the Mayhem!";
        subtitle.fontSize = 20f;
        subtitle.enableAutoSizing = true;
        subtitle.fontSizeMin = 13f;
        subtitle.fontSizeMax = 20f;
        subtitle.fontStyle = FontStyles.Bold;
        subtitle.color = new Color(1f, 0.96f, 0.83f);
        subtitle.alignment = TextAlignmentOptions.Center;
        subtitle.textWrappingMode = TextWrappingModes.NoWrap;
        subtitle.raycastTarget = false;
        Shadow subtitleShadow = subtitle.GetComponent<Shadow>();
        if (subtitleShadow == null) subtitleShadow = subtitle.gameObject.AddComponent<Shadow>();
        subtitleShadow.effectColor = new Color(0.08f, 0.035f, 0.015f, 0.9f);
        subtitleShadow.effectDistance = new Vector2(1f, -3f);

        TMP_Text status = canvas.transform.Find("MenuStatusText")?.GetComponent<TMP_Text>();
        if (status != null)
        {
            RectTransform rect = status.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 6f);
            rect.sizeDelta = new Vector2(1000f, 20f);
            status.fontSize = 12f;
            status.color = new Color(0.93f, 0.98f, 0.94f);
            status.alignment = TextAlignmentOptions.Center;
            status.raycastTarget = false;
            Shadow statusShadow = status.GetComponent<Shadow>();
            if (statusShadow == null) statusShadow = status.gameObject.AddComponent<Shadow>();
            statusShadow.effectColor = new Color(0f, 0.035f, 0.055f, 0.9f);
            statusShadow.effectDistance = new Vector2(1f, -2f);
        }

        ConfigureMenuButton(canvas.transform.Find("PlayButton")?.GetComponent<Button>(),
            "PLAY GAME", MenuButtonIconKind.Play, new Color(0.2f, 0.88f, 0.08f), 0, new Vector2(0f, 32f));
        ConfigureMenuButton(canvas.transform.Find("ContinueButton")?.GetComponent<Button>(),
            "CONTINUE", MenuButtonIconKind.Continue, new Color(0.04f, 0.48f, 0.92f), 1, new Vector2(0f, -34f));
        ConfigureMenuButton(canvas.transform.Find("Settings Button")?.GetComponent<Button>(),
            "SETTINGS", MenuButtonIconKind.Settings, new Color(0.54f, 0.14f, 0.86f), 2, new Vector2(0f, -100f));
        ConfigureMenuButton(canvas.transform.Find("QuitButton")?.GetComponent<Button>(),
            "QUIT GAME", MenuButtonIconKind.Quit, new Color(0.91f, 0.12f, 0.08f), 3, new Vector2(0f, -166f));
    }

    private static void ConfigureTitle(TMP_Text title, string value, Vector2 position, Vector2 size, VertexGradient gradient)
    {
        if (title == null)
        {
            return;
        }

        title.text = value;
        title.fontStyle = FontStyles.Bold;
        title.fontWeight = FontWeight.Black;
        title.fontSize = 96f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 52f;
        title.fontSizeMax = 96f;
        title.enableVertexGradient = true;
        title.colorGradient = gradient;
        title.characterSpacing = -1.2f;
        title.alignment = TextAlignmentOptions.Center;
        title.verticalAlignment = VerticalAlignmentOptions.Middle;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Overflow;
        title.raycastTarget = false;
        RuntimeUI.SetCenteredRect(title.rectTransform, position, size);

        Outline outline = title.GetComponent<Outline>();
        if (outline == null) outline = title.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.006f, 0.016f, 0.023f, 1f);
        outline.effectDistance = new Vector2(11f, -11f);

        Shadow shadow = title.GetComponent<Shadow>();
        if (shadow == null) shadow = title.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.015f, 0.025f, 0.035f, 0.92f);
        shadow.effectDistance = new Vector2(3f, -13f);
    }

    private static void EnsureTitleOutlineLayer(Transform parent, TMP_Text title, string objectName,
        string value, Vector2 position, Vector2 size)
    {
        if (title == null)
        {
            return;
        }

        TMP_Text outlineText = parent.Find(objectName)?.GetComponent<TMP_Text>();
        if (outlineText == null)
        {
            outlineText = RuntimeUI.CreateText(parent, objectName, value, position, size, 112f,
                TextAlignmentOptions.Center, title.font);
        }

        outlineText.text = value;
        outlineText.font = title.font;
        outlineText.fontStyle = FontStyles.Bold;
        outlineText.fontWeight = FontWeight.Black;
        outlineText.fontSize = 112f;
        outlineText.enableAutoSizing = false;
        outlineText.enableVertexGradient = false;
        outlineText.color = new Color(0.008f, 0.018f, 0.028f, 1f);
        outlineText.alignment = TextAlignmentOptions.Center;
        outlineText.verticalAlignment = VerticalAlignmentOptions.Middle;
        outlineText.textWrappingMode = TextWrappingModes.NoWrap;
        outlineText.raycastTarget = false;
        RuntimeUI.SetCenteredRect(outlineText.rectTransform, position, size);
        outlineText.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
    }

    private static void EnsureSubtitlePlate(Transform canvas)
    {
        Transform existing = canvas.Find("MenuSubtitlePlate");
        if (existing != null)
        {
            return;
        }

        GameObject plate = new GameObject("MenuSubtitlePlate", typeof(RectTransform), typeof(Image));
        plate.transform.SetParent(canvas, false);
        RectTransform rect = plate.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(rect, new Vector2(0f, 98f), new Vector2(970f, 48f));
        Image image = plate.GetComponent<Image>();
        image.sprite = RuntimeUI.GetButtonSprite();
        image.type = Image.Type.Sliced;
        image.color = new Color(0.25f, 0.095f, 0.025f, 0.93f);
        image.raycastTarget = false;
        plate.transform.SetSiblingIndex(1);
    }

    private static void ConfigureMenuButton(Button button, string labelText, MenuButtonIconKind iconKind,
        Color baseColor, int spriteIndex, Vector2 position)
    {
        if (button == null)
        {
            return;
        }

        RectTransform buttonRect = button.GetComponent<RectTransform>();
        RuntimeUI.SetCenteredRect(buttonRect, position, new Vector2(430f, 60f));
        Image image = button.targetGraphic as Image;
        if (image == null) image = button.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = GetCarvedButtonSprite(spriteIndex, baseColor);
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;
            button.targetGraphic = image;
        }

        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.72f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = labelText;
            label.fontStyle = FontStyles.Bold;
            label.fontWeight = FontWeight.Black;
            label.fontSize = 31f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 22f;
            label.fontSizeMax = 31f;
            label.alignment = TextAlignmentOptions.Center;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = new Color(1f, 1f, 0.96f, 1f);
            label.raycastTarget = false;
            RuntimeUI.SetCenteredRect(label.rectTransform, new Vector2(24f, 0f), new Vector2(340f, 52f));

            Outline labelOutline = label.GetComponent<Outline>();
            if (labelOutline == null) labelOutline = label.gameObject.AddComponent<Outline>();
            labelOutline.effectColor = new Color(0.025f, 0.04f, 0.055f, 1f);
            labelOutline.effectDistance = new Vector2(6f, -6f);

            Shadow labelShadow = label.GetComponent<Shadow>();
            if (labelShadow == null) labelShadow = label.gameObject.AddComponent<Shadow>();
            labelShadow.effectColor = new Color(0.015f, 0.03f, 0.045f, 0.92f);
            labelShadow.effectDistance = new Vector2(2f, -6f);
        }

        RectTransform iconRect = button.transform.Find("Menu Button Icon") as RectTransform;
        MenuButtonIconGraphic iconGraphic;
        if (iconRect == null)
        {
            GameObject iconObject = new GameObject("Menu Button Icon", typeof(RectTransform), typeof(MenuButtonIconGraphic));
            iconObject.transform.SetParent(button.transform, false);
            iconRect = iconObject.GetComponent<RectTransform>();
        }
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(-buttonRect.sizeDelta.x * 0.36f, 0f);
        iconRect.sizeDelta = new Vector2(43f, 43f);
        iconGraphic = iconRect.GetComponent<MenuButtonIconGraphic>();
        iconGraphic.iconKind = iconKind;
        iconGraphic.color = Color.white;
        iconGraphic.raycastTarget = false;

        MenuButtonMotion motion = button.GetComponent<MenuButtonMotion>();
        if (motion == null) motion = button.gameObject.AddComponent<MenuButtonMotion>();
        motion.Initialize(image);
    }

    private static Sprite GetCarvedButtonSprite(int index, Color baseColor)
    {
        if (menuButtonSprites[index] != null)
        {
            return menuButtonSprites[index];
        }

        const int width = 384;
        const int height = 112;
        Vector2[] polygon =
        {
            new Vector2(0.055f, 0.13f), new Vector2(0.11f, 0.045f), new Vector2(0.32f, 0.025f),
            new Vector2(0.69f, 0.04f), new Vector2(0.91f, 0.035f), new Vector2(0.96f, 0.12f),
            new Vector2(0.99f, 0.30f), new Vector2(0.975f, 0.73f), new Vector2(0.93f, 0.91f),
            new Vector2(0.82f, 0.965f), new Vector2(0.18f, 0.95f), new Vector2(0.075f, 0.9f),
            new Vector2(0.025f, 0.72f), new Vector2(0.015f, 0.3f)
        };
        for (int i = 0; i < polygon.Length; i++)
        {
            polygon[i] = new Vector2(polygon[i].x * width, polygon[i].y * height);
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Carved Menu Button " + index;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[width * height];
        Color top = Color.Lerp(baseColor, Color.white, 0.28f);
        Color bottom = Color.Lerp(baseColor, Color.black, 0.34f);

        for (int y = 0; y < height; y++)
        {
            float vertical = y / (float)(height - 1);
            for (int x = 0; x < width; x++)
            {
                float edgeDistance = DistanceToPolygon(x + 0.5f, y + 0.5f, polygon);
                bool inside = IsInsidePolygon(x + 0.5f, y + 0.5f, polygon);
                float alpha = inside ? Mathf.Clamp01(edgeDistance + 0.55f) : Mathf.Clamp01(0.55f - edgeDistance);
                if (alpha <= 0f)
                {
                    pixels[y * width + x] = Color.clear;
                    continue;
                }

                Color pixel = Color.Lerp(bottom, top, vertical);
                float noise = Mathf.Sin((x + index * 17f) * 12.9898f + (y + 7f) * 78.233f) * 43758.5453f;
                noise = 0.965f + (noise - Mathf.Floor(noise)) * 0.07f;
                pixel.r *= noise;
                pixel.g *= noise;
                pixel.b *= noise;

                if (edgeDistance < 3.4f)
                {
                    pixel = Color.Lerp(Color.Lerp(baseColor, Color.black, 0.72f), pixel,
                        Mathf.Clamp01(edgeDistance / 3.4f));
                }
                else if (edgeDistance < 9f)
                {
                    bool lightBevel = vertical > 0.5f || x < width * 0.16f;
                    Color bevel = lightBevel
                        ? Color.Lerp(baseColor, Color.white, 0.48f)
                        : Color.Lerp(baseColor, Color.black, 0.46f);
                    pixel = Color.Lerp(bevel, pixel, Mathf.InverseLerp(3.4f, 9f, edgeDistance));
                }
                pixels[y * width + x] = new Color(pixel.r, pixel.g, pixel.b, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        menuButtonSprites[index] = Sprite.Create(texture, new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(44f, 32f, 44f, 32f));
        menuButtonSprites[index].name = "Carved Menu Button Sprite " + index;
        return menuButtonSprites[index];
    }

    private static float DistanceToPolygon(float x, float y, Vector2[] polygon)
    {
        Vector2 point = new Vector2(x, y);
        float minimum = float.MaxValue;
        for (int i = 0; i < polygon.Length; i++)
        {
            Vector2 start = polygon[i];
            Vector2 end = polygon[(i + 1) % polygon.Length];
            Vector2 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared) : 0f;
            minimum = Mathf.Min(minimum, Vector2.Distance(point, start + segment * t));
        }
        return minimum;
    }

    private static bool IsInsidePolygon(float x, float y, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            bool intersects = ((polygon[i].y > y) != (polygon[j].y > y)) &&
                (x < (polygon[j].x - polygon[i].x) * (y - polygon[i].y) /
                 (polygon[j].y - polygon[i].y + Mathf.Epsilon) + polygon[i].x);
            if (intersects) inside = !inside;
        }
        return inside;
    }

    public static void ApplySettingsPanel(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }
        Image image = panel.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = roundSprite != null ? roundSprite : RuntimeUI.GetButtonSprite();
            image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = new Color(0.035f, 0.095f, 0.12f, 0.98f);
        }
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            StyleButton(buttons[i], new Color(0.12f, 0.44f, 0.42f));
        }
    }

    public static void StyleButton(Button button, Color baseColor)
    {
        if (button == null)
        {
            return;
        }
        Image image = button.targetGraphic as Image;
        if (image == null)
        {
            image = button.GetComponent<Image>();
            button.targetGraphic = image;
        }
        if (image != null)
        {
            if (roundSprite == null)
            {
                roundSprite = RuntimeUI.GetButtonSprite();
            }
            if (roundSprite != null)
            {
                image.sprite = roundSprite;
                image.type = Image.Type.Sliced;
            }
            image.color = baseColor;
            image.raycastTarget = true;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = baseColor;
        colors.highlightedColor = Color.Lerp(baseColor, new Color(1f, 0.78f, 0.3f), 0.42f);
        colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.25f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.25f, 0.3f, 0.3f, 0.65f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            Shadow labelShadow = label.GetComponent<Shadow>();
            if (labelShadow == null) labelShadow = label.gameObject.AddComponent<Shadow>();
            labelShadow.effectColor = new Color(0.02f, 0.06f, 0.08f, 0.65f);
            labelShadow.effectDistance = new Vector2(1f, -1f);
            label.raycastTarget = false;
        }
    }

    public static void AddHudIcons(Canvas canvas)
    {
        if (canvas == null)
        {
            return;
        }
        circleSprite = GetCircleSprite();
        clockRingSprite = GetClockRingSprite();
        AddCoinIcon(canvas.transform, "Hud Coin Icon", new Vector2(34f, -82f), new Color(1f, 0.76f, 0.19f));
        AddTrophyIcon(canvas.transform, "Hud Trophy Icon", new Vector2(218f, -82f), new Color(1f, 0.78f, 0.25f));
        AddClockIcon(canvas.transform, "Hud Clock Icon", new Vector2(-64f, -48f), new Color(0.56f, 0.9f, 1f));
    }

    public static Sprite GetCircleSprite()
    {
        if (circleSprite == null)
        {
            circleSprite = MakeShapeSprite(false);
        }
        return circleSprite;
    }

    private static void PositionMenuButton(Transform button, Vector2 position)
    {
        if (button != null)
        {
            RuntimeUI.SetCenteredRect(button.GetComponent<RectTransform>(), position, new Vector2(300f, 58f));
        }
    }

    private static void AddCoinIcon(Transform parent, string name, Vector2 position, Color color)
    {
        if (parent.Find(name) != null)
        {
            return;
        }
        RectTransform root = CreateIconRoot(parent, name, position, Vector2.zero);
        AddIconImage(root, "Coin Edge", Vector2.zero, new Vector2(23f, 23f), color, circleSprite);
        AddIconImage(root, "Coin Center", Vector2.zero, new Vector2(12f, 12f), new Color(1f, 0.9f, 0.49f), circleSprite);
    }

    private static void AddTrophyIcon(Transform parent, string name, Vector2 position, Color color)
    {
        if (parent.Find(name) != null)
        {
            return;
        }
        RectTransform root = CreateIconRoot(parent, name, position, Vector2.zero);
        AddIconImage(root, "Cup", new Vector2(0f, 1f), new Vector2(12f, 10f), color, roundSprite);
        AddIconImage(root, "Left Handle", new Vector2(-7f, 1f), new Vector2(8f, 8f), color, circleSprite);
        AddIconImage(root, "Right Handle", new Vector2(7f, 1f), new Vector2(8f, 8f), color, circleSprite);
        AddIconImage(root, "Stem", new Vector2(0f, -5f), new Vector2(4f, 6f), color, roundSprite);
        AddIconImage(root, "Trophy Base", new Vector2(0f, -10f), new Vector2(14f, 3f), color, roundSprite);
    }

    private static void AddClockIcon(Transform parent, string name, Vector2 position, Color color)
    {
        if (parent.Find(name) != null)
        {
            return;
        }
        RectTransform root = CreateIconRoot(parent, name, position, Vector2.zero, new Vector2(0.5f, 1f));
        AddIconImage(root, "Clock Face", Vector2.zero, new Vector2(23f, 23f), color, clockRingSprite);
        AddIconImage(root, "Clock Hand Long", new Vector2(0f, 2f), new Vector2(2.5f, 7f), color, roundSprite);
        Image shortHand = AddIconImage(root, "Clock Hand Short", new Vector2(2f, -1f), new Vector2(6f, 2.5f), color, roundSprite);
        shortHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -24f);
    }

    private static RectTransform CreateIconRoot(Transform parent, string name, Vector2 position, Vector2 size, Vector2? anchor = null)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        Vector2 actualAnchor = anchor ?? new Vector2(0f, 1f);
        rect.anchorMin = actualAnchor;
        rect.anchorMax = actualAnchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Image AddIconImage(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Sprite GetClockRingSprite()
    {
        if (clockRingSprite == null)
        {
            clockRingSprite = MakeShapeSprite(true);
        }
        return clockRingSprite;
    }

    private static Sprite MakeShapeSprite(bool ring)
    {
        const int size = 64;
        const float radius = 29f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = ring ? "Clock Outline Sprite" : "Soft Circle Sprite";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                float alpha = ring
                    ? Mathf.Clamp01(Mathf.Min(radius - distance, distance - 21f) + 0.5f)
                    : Mathf.Clamp01(radius - distance + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static void AddMenuBackdrop(Transform canvas)
    {
        Transform existing = canvas.Find("Visual Menu Backdrop");
        if (existing != null)
        {
            existing.SetAsFirstSibling();
            return;
        }
        GameObject backdrop = new GameObject("Visual Menu Backdrop", typeof(RectTransform), typeof(Image));
        backdrop.transform.SetParent(canvas, false);
        RectTransform rect = backdrop.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = backdrop.GetComponent<Image>();
        image.sprite = GetMenuBackgroundSprite();
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.raycastTarget = false;
        AspectRatioFitter aspect = backdrop.GetComponent<AspectRatioFitter>();
        if (aspect == null) aspect = backdrop.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        aspect.aspectRatio = image.sprite != null
            ? image.sprite.rect.width / image.sprite.rect.height
            : 16f / 9f;
        backdrop.transform.SetAsFirstSibling();
    }

    private static Sprite GetMenuBackgroundSprite()
    {
        if (menuBackgroundSprite != null)
        {
            return menuBackgroundSprite;
        }

        Texture2D texture = Resources.Load<Texture2D>("UI/MonsterMayhem_MenuBackground");
        if (texture == null)
        {
            texture = MakeMenuGradient();
        }
        menuBackgroundSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
        menuBackgroundSprite.name = "Monster Mayhem Menu Background Sprite";
        return menuBackgroundSprite;
    }

    private static void AddDecoration(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        bool circular = name.IndexOf("Coin", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool hill = name.IndexOf("Hill", System.StringComparison.OrdinalIgnoreCase) >= 0;
        image.sprite = circular || hill ? circleSprite : null;
        image.type = circular || hill || roundSprite == null ? Image.Type.Simple : Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
    }

    private static Texture2D MakeMenuGradient()
    {
        const int height = 128;
        Texture2D texture = new Texture2D(2, height, TextureFormat.RGBA32, false);
        texture.name = "Menu Teal Sky Gradient";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color top = new Color(0.055f, 0.18f, 0.31f, 0.22f);
        Color mid = new Color(0.1f, 0.43f, 0.54f, 0.16f);
        Color bottom = new Color(0.18f, 0.48f, 0.37f, 0.12f);
        Color[] pixels = new Color[2 * height];
        for (int y = 0; y < height; y++)
        {
            float t = y / (float)(height - 1);
            Color color = t < 0.63f ? Color.Lerp(bottom, mid, t / 0.63f) : Color.Lerp(mid, top, (t - 0.63f) / 0.37f);
            pixels[y * 2] = color;
            pixels[y * 2 + 1] = color;
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static void AddMenuWorldBackdrop()
    {
        if (GameObject.Find("Monster Mayhem Menu Stage") != null)
        {
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            camera = Object.FindFirstObjectByType<Camera>();
        }
        if (camera == null)
        {
            return;
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.23f, 0.49f, 0.67f);
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(5.35f, 9.1f / Mathf.Clamp((float)Screen.width / Mathf.Max(1, Screen.height), 1.25f, 1.7778f));
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;
        camera.transform.position = new Vector3(0f, 6.2f, -17f);
        camera.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.45f, 0.8f) - camera.transform.position);
        if (camera.GetComponent<ResponsiveMenuCamera>() == null)
        {
            camera.gameObject.AddComponent<ResponsiveMenuCamera>();
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.68f, 0.78f, 0.86f);
        RenderSettings.fog = false;

        GameObject stage = new GameObject("Monster Mayhem Menu Stage");
        Material grass = VisualMaterials.Create("Menu Stage Meadow", new Color(0.22f, 0.48f, 0.22f), 0f, 0.2f);
        Material farHill = VisualMaterials.Create("Menu Distant Hill", new Color(0.18f, 0.42f, 0.39f), 0f, 0.22f);
        Material leafDark = VisualMaterials.Create("Menu Tree Dark", new Color(0.09f, 0.31f, 0.26f), 0f, 0.2f);
        Material leafLight = VisualMaterials.Create("Menu Tree Light", new Color(0.2f, 0.52f, 0.31f), 0f, 0.2f);
        Material bark = VisualMaterials.Create("Menu Tree Bark", new Color(0.27f, 0.15f, 0.1f), 0f, 0.18f);
        Material flower = VisualMaterials.Create("Menu Flower Gold", new Color(1f, 0.75f, 0.18f), 0f, 0.3f,
            new Color(1f, 0.37f, 0.03f) * 0.45f);
        Material coinGold = VisualMaterials.Create("Menu Floating Coin", new Color(1f, 0.66f, 0.08f), 0.62f, 0.75f,
            new Color(1f, 0.36f, 0.02f) * 0.35f);
        Material coinBright = VisualMaterials.Create("Menu Floating Coin Detail", new Color(1f, 0.88f, 0.36f), 0.48f, 0.8f);

        CreateMenuPrimitive("Meadow Floor", PrimitiveType.Plane, stage.transform,
            new Vector3(0f, -0.16f, 3f), new Vector3(3.2f, 1f, 2.4f), grass);
        CreateMenuPrimitive("Distant Meadow Left", PrimitiveType.Sphere, stage.transform,
            new Vector3(-7f, -0.5f, 8f), new Vector3(9f, 3f, 3f), farHill);
        CreateMenuPrimitive("Distant Meadow Right", PrimitiveType.Sphere, stage.transform,
            new Vector3(8f, -0.45f, 9f), new Vector3(10f, 3.6f, 3.5f), leafDark);

        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -8.4f - i * 0.55f : 8.1f + (i - 2) * 0.55f;
            float z = 5f + (i % 2) * 1.8f;
            float height = 3.7f + (i % 3) * 0.45f;
            CreateMenuPrimitive("Menu Tree Trunk", PrimitiveType.Cylinder, stage.transform,
                new Vector3(x, height * 0.36f, z), new Vector3(0.32f, height * 0.36f, 0.32f), bark);
            CreateMenuPrimitive("Menu Tree Canopy", PrimitiveType.Sphere, stage.transform,
                new Vector3(x, height * 0.92f, z), new Vector3(2.5f, 2.45f, 2.2f), i % 2 == 0 ? leafDark : leafLight);
        }

        PlayerCharacterVisual.CreateShowcase(stage.transform, "Menu Character Explorer",
            new Vector3(-5.75f, -0.1f, 0.1f), 1.85f, 0, 0.5f, 0.1f);
        PlayerCharacterVisual.CreateShowcase(stage.transform, "Menu Character Moss Hopper",
            new Vector3(5.75f, -0.1f, 0.45f), 1.7f, 1, 0.46f, 2.2f);
        PlayerCharacterVisual.CreateShowcase(stage.transform, "Menu Character Ember Brute",
            new Vector3(-7.7f, -0.1f, 2.15f), 1.12f, 2, 0.32f, 4.1f);
        PlayerCharacterVisual.CreateShowcase(stage.transform, "Menu Character Gloom Cyclops",
            new Vector3(7.7f, -0.1f, 2.15f), 1.12f, 3, 0.32f, 5.35f);

        CreateMenuFlower(stage.transform, new Vector3(-7.1f, 0f, 0.2f), flower, leafLight);
        CreateMenuFlower(stage.transform, new Vector3(7.2f, 0f, 0.5f), flower, leafLight);
        CreateMenuCoin(stage.transform, new Vector3(-3.5f, 2.55f, 0.4f), coinGold, coinBright, 0.72f, 0.4f);
        CreateMenuCoin(stage.transform, new Vector3(3.35f, 2.9f, 0.9f), coinGold, coinBright, 0.6f, 1.8f);
        CreateMenuCoin(stage.transform, new Vector3(0.4f, 3.85f, 2.5f), coinGold, coinBright, 0.48f, 2.7f);

        Light menuLight = new GameObject("Menu Warm Sunlight", typeof(Light)).GetComponent<Light>();
        menuLight.type = LightType.Directional;
        menuLight.color = new Color(1f, 0.88f, 0.65f);
        menuLight.intensity = 1.5f;
        menuLight.transform.rotation = Quaternion.Euler(40f, -28f, 0f);
    }

    private static void CreateMenuFlower(Transform parent, Vector3 position, Material petal, Material leaf)
    {
        CreateMenuPrimitive("Menu Flower Stem", PrimitiveType.Cylinder, parent,
            position + Vector3.up * 0.23f, new Vector3(0.035f, 0.23f, 0.035f), leaf);
        CreateMenuPrimitive("Menu Flower Center", PrimitiveType.Sphere, parent,
            position + Vector3.up * 0.48f, new Vector3(0.2f, 0.15f, 0.2f), petal);
        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0.15f, 0.49f, 0f);
            CreateMenuPrimitive("Menu Flower Petal", PrimitiveType.Sphere, parent,
                position + offset, Vector3.one * 0.13f, petal);
        }
    }

    private static void CreateMenuCoin(Transform parent, Vector3 position, Material gold, Material highlight, float scale, float phase)
    {
        GameObject coin = new GameObject("Floating Menu Coin");
        coin.transform.SetParent(parent, false);
        coin.transform.position = position;
        coin.transform.localScale = Vector3.one * scale;
        CreateMenuPrimitive("Coin Disc", PrimitiveType.Cylinder, coin.transform,
            Vector3.zero, new Vector3(0.48f, 0.075f, 0.48f), gold, Quaternion.Euler(-90f, 0f, 0f));
        CreateMenuPrimitive("Coin Shine", PrimitiveType.Cylinder, coin.transform,
            new Vector3(0f, 0f, -0.078f), new Vector3(0.31f, 0.025f, 0.31f), highlight, Quaternion.Euler(-90f, 0f, 0f));
        coin.AddComponent<MenuCoinAnimation>().Initialize(position, phase);
    }

    private static GameObject CreateMenuPrimitive(string name, PrimitiveType type, Transform parent,
        Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        if (rotation.HasValue)
        {
            obj.transform.localRotation = rotation.Value;
        }
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null)
        {
            Object.Destroy(collider);
        }
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }
        return obj;
    }
}

public sealed class MenuCoinAnimation : MonoBehaviour
{
    private Vector3 origin;
    private float phase;

    public void Initialize(Vector3 start, float offset)
    {
        origin = start;
        phase = offset;
    }

    private void Update()
    {
        transform.position = origin + Vector3.up * (Mathf.Sin(Time.time * 1.7f + phase) * 0.22f);
        transform.Rotate(Vector3.up, 70f * Time.deltaTime, Space.World);
    }
}
