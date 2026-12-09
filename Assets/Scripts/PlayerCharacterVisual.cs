using UnityEngine;

public enum PlayerCharacterType
{
    Explorer = 0,
    MossHopper = 1,
    EmberBrute = 2,
    GloomCyclops = 3
}

/// <summary>Builds a cosmetic player avatar and animates its idle, movement, or menu showcase pose.</summary>
[DisallowMultipleComponent]
public sealed class PlayerCharacterVisual : MonoBehaviour
{
    private static readonly string[] CharacterNames = { "Explorer", "Moss Hopper", "Ember Brute", "Gloom Cyclops" };

    private PlayerCharacterType characterType;
    private PlayerMovement playerMovement;
    private Transform model;
    private Transform leftArm;
    private Transform rightArm;
    private Transform leftLeg;
    private Transform rightLeg;
    private Transform selectionDisc;
    private bool isShowcase;
    private Vector3 showcaseHome;
    private float showcaseAmplitude;
    private float showcasePhase;
    private float showcaseSpeed;
    private bool selected;
    private float characterScale = 1f;
    private int appliedSkin = -1;

    public int CharacterIndex => (int)characterType;
    public bool IsShowcase => isShowcase;
    public static string NameFor(int index) => CharacterNames[Mathf.Clamp(index, 0, CharacterNames.Length - 1)];

    public static void CreateForPlayer(GameObject player, int characterIndex, Color accent)
    {
        if (player == null)
        {
            return;
        }

        Renderer rootRenderer = player.GetComponent<Renderer>();
        if (rootRenderer != null)
        {
            rootRenderer.forceRenderingOff = true;
        }

        Transform existing = player.transform.Find("Adventure Character Visual");
        if (existing != null)
        {
            Object.Destroy(existing.gameObject);
        }

        GameObject visualObject = new GameObject("Adventure Character Visual");
        visualObject.transform.SetParent(player.transform, false);
        // Character facial features are authored toward local -Z. Rotate only
        // the visual root so the player transform's forward (+Z) is the
        // character's visible facing direction for movement and controls.
        visualObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
        float colliderBottom = capsule != null ? capsule.center.y - capsule.height * 0.5f : -0.5f;
        visualObject.transform.localPosition = new Vector3(0f, colliderBottom + 0.02f, 0f);
        PlayerCharacterVisual visual = visualObject.AddComponent<PlayerCharacterVisual>();
        visual.Build(characterIndex, accent, false, Vector3.zero, 0f, 0f, 1f);
        visual.ApplySkin(PlayerPreferences.SelectedSkin);
    }

    public static PlayerCharacterVisual CreateShowcase(Transform parent, string objectName,
        Vector3 position, float scale, int characterIndex, float travel, float phase)
    {
        GameObject actor = new GameObject(objectName);
        actor.transform.SetParent(parent, false);
        actor.transform.localPosition = position;
        actor.transform.localScale = Vector3.one * scale;
        PlayerCharacterVisual visual = actor.AddComponent<PlayerCharacterVisual>();
        visual.Build(characterIndex, Color.white, true, position, travel, phase, scale);
        return visual;
    }

    public static void SetShowcaseSelection(int selectedIndex)
    {
        PlayerCharacterVisual[] visuals = Object.FindObjectsByType<PlayerCharacterVisual>(FindObjectsSortMode.None);
        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i].isShowcase)
            {
                visuals[i].SetSelected(visuals[i].CharacterIndex == selectedIndex);
                visuals[i].ApplySkin(visuals[i].CharacterIndex == selectedIndex ? PlayerPreferences.SelectedSkin : 0);
            }
        }
    }

    public static void SetShowcaseSkin(int selectedIndex, int skinIndex)
    {
        PlayerCharacterVisual[] visuals = Object.FindObjectsByType<PlayerCharacterVisual>(FindObjectsSortMode.None);
        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i].isShowcase && visuals[i].CharacterIndex == selectedIndex)
            {
                visuals[i].ApplySkin(skinIndex);
            }
        }
    }

    private void Build(int index, Color accent, bool showcase, Vector3 home, float travel, float phase, float scale)
    {
        characterType = (PlayerCharacterType)Mathf.Clamp(index, 0, PlayerPreferences.CharacterCount - 1);
        isShowcase = showcase;
        showcaseHome = home;
        showcaseAmplitude = travel;
        showcasePhase = phase;
        showcaseSpeed = characterType == PlayerCharacterType.MossHopper ? 0.75f : 0.5f;
        characterScale = scale;
        playerMovement = GetComponentInParent<PlayerMovement>();
        model = new GameObject("Animated " + NameFor(index) + " Model").transform;
        model.SetParent(transform, false);

        if (characterType == PlayerCharacterType.MossHopper)
        {
            BuildMossHopper();
        }
        else if (characterType == PlayerCharacterType.EmberBrute)
        {
            BuildEmberBrute();
        }
        else if (characterType == PlayerCharacterType.GloomCyclops)
        {
            BuildGloomCyclops();
        }
        else
        {
            BuildExplorer(accent);
        }

        ApplySkin(showcase ? 0 : PlayerPreferences.SelectedSkin);

        if (showcase)
        {
            Material discMaterial = VisualMaterials.Create("Character Selection Glow", new Color(0.98f, 0.8f, 0.24f), 0.25f, 0.65f,
                new Color(0.28f, 0.15f, 0.01f));
            GameObject disc = CreatePart("Selected Character Marker", PrimitiveType.Cylinder, transform,
                new Vector3(0f, 0.015f, 0f), new Vector3(0.78f, 0.025f, 0.68f), discMaterial);
            selectionDisc = disc.transform;
            SetSelected(PlayerPreferences.SelectedCharacter == CharacterIndex);
        }
    }

    public static string DescriptionFor(int index)
    {
        switch (Mathf.Clamp(index, 0, PlayerPreferences.CharacterCount - 1))
        {
            case 1: return "BASE SPEED 5 • 3 STARTING LIVES • BOUNCY STYLE • SAME BALANCED STATS";
            case 2: return "BASE SPEED 5 • 3 STARTING LIVES • STOMP STYLE • SAME BALANCED STATS";
            case 3: return "BASE SPEED 5 • 3 STARTING LIVES • ONE-EYED STYLE • SAME BALANCED STATS";
            default: return "BASE SPEED 5 • 3 STARTING LIVES • VERSATILE STYLE • SAME BALANCED STATS";
        }
    }

    private void ApplySkin(int skinIndex)
    {
        int skin = Mathf.Clamp(skinIndex, 0, PlayerPreferences.SkinCount - 1);
        if (appliedSkin == skin || model == null) return;
        appliedSkin = skin;

        Color bodyColor;
        Color accentColor;
        if (skin == 1)
        {
            bodyColor = new Color(0.22f, 0.66f, 0.24f);
            accentColor = new Color(0.68f, 1f, 0.25f);
        }
        else if (skin == 2)
        {
            bodyColor = new Color(0.72f, 0.16f, 0.09f);
            accentColor = new Color(1f, 0.57f, 0.11f);
        }
        else if (skin == 3)
        {
            bodyColor = new Color(0.18f, 0.39f, 0.73f);
            accentColor = new Color(0.59f, 0.87f, 1f);
        }
        else if (characterType == PlayerCharacterType.MossHopper)
        {
            bodyColor = new Color(0.27f, 0.82f, 0.13f);
            accentColor = new Color(0.78f, 0.96f, 0.45f);
        }
        else if (characterType == PlayerCharacterType.EmberBrute)
        {
            bodyColor = new Color(0.94f, 0.22f, 0.08f);
            accentColor = new Color(1f, 0.72f, 0.16f);
        }
        else if (characterType == PlayerCharacterType.GloomCyclops)
        {
            bodyColor = new Color(0.45f, 0.16f, 0.68f);
            accentColor = new Color(0.85f, 0.62f, 1f);
        }
        else
        {
            bodyColor = new Color(0.055f, 0.39f, 0.49f);
            accentColor = new Color(1f, 0.58f, 0.12f);
        }

        Material skinMaterial = Material("Character Skin " + CharacterIndex + " " + skin, bodyColor);
        string bodyName = characterType == PlayerCharacterType.MossHopper ? "Hopper Round Body" :
            characterType == PlayerCharacterType.EmberBrute ? "Brute Stocky Body" :
            characterType == PlayerCharacterType.GloomCyclops ? "Cyclops Round Body" : "Traveler Body";
        Transform body = model.Find(bodyName);
        if (body != null) body.GetComponent<Renderer>().sharedMaterial = skinMaterial;
        if (characterType == PlayerCharacterType.EmberBrute)
        {
            Transform head = model.Find("Brute Head");
            if (head != null) head.GetComponent<Renderer>().sharedMaterial = skinMaterial;
        }
        else if (characterType == PlayerCharacterType.Explorer)
        {
            Transform scarf = model.Find("Explorer Scarf");
            if (scarf != null) scarf.GetComponent<Renderer>().sharedMaterial = Material("Skin Accent " + skin, accentColor);
        }

        Transform oldHeadwear = model.Find("Purchased Cosmetic Headwear");
        if (oldHeadwear != null) Destroy(oldHeadwear.gameObject);
        if (skin == 0) return;

        Transform headwear = new GameObject("Purchased Cosmetic Headwear").transform;
        headwear.SetParent(model, false);
        Material primary = Material("Cosmetic " + PlayerPreferences.SkinName(skin), accentColor);
        Material gem = Material("Cosmetic Gem " + skin, skin == 3 ? new Color(0.75f, 0.94f, 1f) : new Color(1f, 0.89f, 0.34f));
        float top = characterType == PlayerCharacterType.MossHopper ? 1.56f : 1.57f;
        if (skin == 1)
        {
            CreatePart("Jungle Crown Leaf Left", PrimitiveType.Sphere, headwear, new Vector3(-0.26f, top, 0f),
                new Vector3(0.28f, 0.18f, 0.19f), primary, Quaternion.Euler(0f, 0f, -25f));
            CreatePart("Jungle Crown Leaf Center", PrimitiveType.Sphere, headwear, new Vector3(0f, top + 0.08f, 0f),
                new Vector3(0.28f, 0.22f, 0.19f), primary);
            CreatePart("Jungle Crown Leaf Right", PrimitiveType.Sphere, headwear, new Vector3(0.26f, top, 0f),
                new Vector3(0.28f, 0.18f, 0.19f), primary, Quaternion.Euler(0f, 0f, 25f));
        }
        else if (skin == 2)
        {
            CreatePart("Lava Crown Band", PrimitiveType.Cylinder, headwear, new Vector3(0f, top - 0.07f, 0f),
                new Vector3(0.58f, 0.08f, 0.5f), primary);
            CreatePart("Lava Crown Flame", PrimitiveType.Capsule, headwear, new Vector3(0f, top + 0.13f, 0f),
                new Vector3(0.14f, 0.38f, 0.14f), gem, Quaternion.Euler(0f, 0f, -14f));
        }
        else
        {
            CreatePart("Moonlight Halo", PrimitiveType.Cylinder, headwear, new Vector3(0f, top + 0.04f, 0f),
                new Vector3(0.62f, 0.07f, 0.62f), primary);
            CreatePart("Moonlight Star", PrimitiveType.Sphere, headwear, new Vector3(0f, top + 0.19f, -0.12f),
                new Vector3(0.2f, 0.2f, 0.14f), gem);
        }
    }

    private void BuildExplorer(Color accent)
    {
        Material teal = Material("Explorer Teal", new Color(0.055f, 0.39f, 0.49f));
        Material warm = Material("Explorer Gold", new Color(1f, 0.58f, 0.12f));
        Material skin = Material("Explorer Skin", new Color(1f, 0.72f, 0.5f));
        Material dark = Material("Explorer Dark Leather", new Color(0.12f, 0.15f, 0.18f));
        Material white = Material("Explorer Eye White", new Color(1f, 0.97f, 0.88f));
        Material pupil = Material("Explorer Pupil", new Color(0.08f, 0.055f, 0.04f));
        Material scarf = VisualMaterials.Create("Explorer Level Accent", accent, 0f, 0.4f);

        CreatePart("Traveler Body", PrimitiveType.Capsule, model, new Vector3(0f, 0.56f, 0f), new Vector3(0.62f, 0.52f, 0.55f), teal);
        CreatePart("Traveler Head", PrimitiveType.Sphere, model, new Vector3(0f, 1.04f, 0f), new Vector3(0.64f, 0.57f, 0.57f), skin);
        CreatePart("Explorer Hat Brim", PrimitiveType.Cylinder, model, new Vector3(0f, 1.35f, 0f), new Vector3(0.52f, 0.075f, 0.45f), warm);
        CreatePart("Explorer Hat Crown", PrimitiveType.Sphere, model, new Vector3(0f, 1.48f, 0.025f), new Vector3(0.37f, 0.28f, 0.37f), warm);
        CreatePart("Explorer Backpack", PrimitiveType.Cube, model, new Vector3(0f, 0.42f, 0.34f), new Vector3(0.46f, 0.53f, 0.25f), dark);
        CreatePart("Explorer Scarf", PrimitiveType.Cylinder, model, new Vector3(0f, 0.83f, -0.005f), new Vector3(0.37f, 0.075f, 0.34f), scarf);
        leftArm = CreateLimb("Explorer Left Arm", new Vector3(-0.4f, 0.76f, 0f), new Vector3(0.2f, 0.37f, 0.2f), teal);
        rightArm = CreateLimb("Explorer Right Arm", new Vector3(0.4f, 0.76f, 0f), new Vector3(0.2f, 0.37f, 0.2f), teal);
        leftLeg = CreateLimb("Explorer Left Boot", new Vector3(-0.19f, 0.2f, -0.02f), new Vector3(0.24f, 0.16f, 0.28f), dark);
        rightLeg = CreateLimb("Explorer Right Boot", new Vector3(0.19f, 0.2f, -0.02f), new Vector3(0.24f, 0.16f, 0.28f), dark);
        AddEyes(1.06f, -0.285f, 0.1f, white, pupil);
    }

    private void BuildMossHopper()
    {
        Material green = Material("Moss Hopper Green", new Color(0.27f, 0.82f, 0.13f));
        Material lightGreen = Material("Moss Hopper Belly", new Color(0.78f, 0.96f, 0.45f));
        Material darkGreen = Material("Moss Hopper Feet", new Color(0.12f, 0.48f, 0.12f));
        Material white = Material("Moss Hopper Eye White", new Color(1f, 0.98f, 0.88f));
        Material pupil = Material("Moss Hopper Pupil", new Color(0.15f, 0.08f, 0.025f));

        CreatePart("Hopper Round Body", PrimitiveType.Sphere, model, new Vector3(0f, 0.54f, 0f), new Vector3(0.88f, 0.8f, 0.72f), green);
        CreatePart("Hopper Belly", PrimitiveType.Sphere, model, new Vector3(0f, 0.4f, -0.29f), new Vector3(0.58f, 0.5f, 0.2f), lightGreen);
        CreatePart("Hopper Left Ear", PrimitiveType.Capsule, model, new Vector3(-0.3f, 1.19f, 0.02f), new Vector3(0.2f, 0.53f, 0.2f), green,
            Quaternion.Euler(0f, 0f, -18f));
        CreatePart("Hopper Right Ear", PrimitiveType.Capsule, model, new Vector3(0.3f, 1.19f, 0.02f), new Vector3(0.2f, 0.53f, 0.2f), green,
            Quaternion.Euler(0f, 0f, 18f));
        leftArm = CreateLimb("Hopper Left Arm", new Vector3(-0.47f, 0.61f, 0f), new Vector3(0.19f, 0.29f, 0.2f), green);
        rightArm = CreateLimb("Hopper Right Arm", new Vector3(0.47f, 0.61f, 0f), new Vector3(0.19f, 0.29f, 0.2f), green);
        leftLeg = CreateLimb("Hopper Left Foot", new Vector3(-0.25f, 0.17f, 0f), new Vector3(0.32f, 0.1f, 0.34f), darkGreen);
        rightLeg = CreateLimb("Hopper Right Foot", new Vector3(0.25f, 0.17f, 0f), new Vector3(0.32f, 0.1f, 0.34f), darkGreen);
        AddEyes(0.78f, -0.345f, 0.16f, white, pupil);
        CreatePart("Hopper Smile", PrimitiveType.Sphere, model, new Vector3(0f, 0.47f, -0.374f), new Vector3(0.22f, 0.055f, 0.035f), darkGreen);
    }

    private void BuildEmberBrute()
    {
        Material orange = Material("Ember Brute Orange", new Color(0.94f, 0.22f, 0.08f));
        Material red = Material("Ember Brute Armor", new Color(0.52f, 0.065f, 0.045f));
        Material gold = Material("Ember Brute Horns", new Color(1f, 0.72f, 0.16f));
        Material white = Material("Ember Brute Eye White", new Color(1f, 0.97f, 0.83f));
        Material pupil = Material("Ember Brute Pupil", new Color(0.15f, 0.04f, 0.025f));

        CreatePart("Brute Stocky Body", PrimitiveType.Capsule, model, new Vector3(0f, 0.68f, 0f), new Vector3(0.92f, 0.62f, 0.76f), orange);
        CreatePart("Brute Head", PrimitiveType.Sphere, model, new Vector3(0f, 1.02f, -0.035f), new Vector3(0.78f, 0.65f, 0.67f), orange);
        CreatePart("Brute Left Horn", PrimitiveType.Capsule, model, new Vector3(-0.31f, 1.42f, 0.015f), new Vector3(0.2f, 0.42f, 0.2f), gold,
            Quaternion.Euler(0f, 0f, -25f));
        CreatePart("Brute Right Horn", PrimitiveType.Capsule, model, new Vector3(0.31f, 1.42f, 0.015f), new Vector3(0.2f, 0.42f, 0.2f), gold,
            Quaternion.Euler(0f, 0f, 25f));
        CreatePart("Brute Chest Armor", PrimitiveType.Sphere, model, new Vector3(0f, 0.49f, -0.31f), new Vector3(0.7f, 0.46f, 0.22f), red);
        leftArm = CreateLimb("Brute Left Arm", new Vector3(-0.54f, 0.77f, 0f), new Vector3(0.3f, 0.42f, 0.31f), orange);
        rightArm = CreateLimb("Brute Right Arm", new Vector3(0.54f, 0.77f, 0f), new Vector3(0.3f, 0.42f, 0.31f), orange);
        leftLeg = CreateLimb("Brute Left Boot", new Vector3(-0.29f, 0.17f, -0.03f), new Vector3(0.36f, 0.1f, 0.4f), red);
        rightLeg = CreateLimb("Brute Right Boot", new Vector3(0.29f, 0.17f, -0.03f), new Vector3(0.36f, 0.1f, 0.4f), red);
        AddEyes(1.04f, -0.345f, 0.12f, white, pupil);
        CreatePart("Brute Tooth", PrimitiveType.Sphere, model, new Vector3(0f, 0.72f, -0.39f), new Vector3(0.1f, 0.15f, 0.07f), white);
    }

    private void BuildGloomCyclops()
    {
        Material purple = Material("Gloom Cyclops Violet", new Color(0.45f, 0.16f, 0.68f));
        Material belly = Material("Gloom Cyclops Lilac Belly", new Color(0.81f, 0.61f, 0.96f));
        Material horn = Material("Gloom Cyclops Horns", new Color(1f, 0.72f, 0.2f));
        Material eyeWhite = Material("Gloom Cyclops Eye White", new Color(1f, 0.98f, 0.83f));
        Material pupil = Material("Gloom Cyclops Pupil", new Color(0.11f, 0.045f, 0.16f));
        Material mouth = Material("Gloom Cyclops Mouth", new Color(0.19f, 0.045f, 0.24f));

        CreatePart("Cyclops Round Body", PrimitiveType.Sphere, model, new Vector3(0f, 0.58f, 0f),
            new Vector3(0.94f, 0.94f, 0.78f), purple);
        CreatePart("Cyclops Belly", PrimitiveType.Sphere, model, new Vector3(0f, 0.39f, -0.31f),
            new Vector3(0.6f, 0.52f, 0.2f), belly);
        CreatePart("Cyclops Eye", PrimitiveType.Sphere, model, new Vector3(0f, 0.92f, -0.395f),
            new Vector3(0.4f, 0.43f, 0.14f), eyeWhite);
        CreatePart("Cyclops Pupil", PrimitiveType.Sphere, model, new Vector3(0.035f, 0.9f, -0.515f),
            new Vector3(0.19f, 0.25f, 0.085f), pupil);
        CreatePart("Cyclops Left Horn", PrimitiveType.Capsule, model, new Vector3(-0.31f, 1.28f, 0f),
            new Vector3(0.2f, 0.42f, 0.2f), horn, Quaternion.Euler(0f, 0f, -24f));
        CreatePart("Cyclops Right Horn", PrimitiveType.Capsule, model, new Vector3(0.31f, 1.28f, 0f),
            new Vector3(0.2f, 0.42f, 0.2f), horn, Quaternion.Euler(0f, 0f, 24f));
        CreatePart("Cyclops Mouth", PrimitiveType.Sphere, model, new Vector3(0f, 0.42f, -0.405f),
            new Vector3(0.25f, 0.09f, 0.045f), mouth);
        CreatePart("Cyclops Tooth", PrimitiveType.Cube, model, new Vector3(0f, 0.47f, -0.445f),
            new Vector3(0.11f, 0.12f, 0.045f), eyeWhite);
        leftArm = CreateLimb("Cyclops Left Arm", new Vector3(-0.49f, 0.63f, 0f), new Vector3(0.22f, 0.34f, 0.22f), purple);
        rightArm = CreateLimb("Cyclops Right Arm", new Vector3(0.49f, 0.63f, 0f), new Vector3(0.22f, 0.34f, 0.22f), purple);
        leftLeg = CreateLimb("Cyclops Left Foot", new Vector3(-0.25f, 0.17f, 0f), new Vector3(0.32f, 0.12f, 0.35f), purple);
        rightLeg = CreateLimb("Cyclops Right Foot", new Vector3(0.25f, 0.17f, 0f), new Vector3(0.32f, 0.12f, 0.35f), purple);
    }

    private Transform CreateLimb(string name, Vector3 position, Vector3 size, Material material)
    {
        Transform pivot = new GameObject(name + " Pivot").transform;
        pivot.SetParent(model, false);
        pivot.localPosition = position;
        CreatePart(name, PrimitiveType.Capsule, pivot, new Vector3(0f, -size.y * 0.28f, 0f), size, material);
        return pivot;
    }

    private void AddEyes(float y, float z, float spacing, Material white, Material pupil)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * spacing;
            CreatePart("Eye White", PrimitiveType.Sphere, model, new Vector3(x, y, z), new Vector3(0.23f, 0.28f, 0.11f), white);
            CreatePart("Eye Pupil", PrimitiveType.Sphere, model, new Vector3(x + 0.015f, y - 0.015f, z - 0.09f), new Vector3(0.105f, 0.15f, 0.07f), pupil);
        }
    }

    private void Update()
    {
        if (model == null)
        {
            return;
        }

        float input = isShowcase ? 1f : playerMovement != null ? playerMovement.InputMagnitude : 0f;
        float phase = Time.time * (characterType == PlayerCharacterType.EmberBrute ? 5.2f : 8f) + showcasePhase;
        float gait = Mathf.Sin(phase) * input;
        float bob;
        float armSwing = 24f;
        float legSwing = 30f;

        if (characterType == PlayerCharacterType.MossHopper)
        {
            bob = (input > 0.05f ? Mathf.Abs(Mathf.Sin(phase)) * 0.19f : Mathf.Sin(phase * 0.55f) * 0.035f);
            armSwing = 30f;
            legSwing = 36f;
        }
        else if (characterType == PlayerCharacterType.EmberBrute)
        {
            bob = input > 0.05f ? Mathf.Abs(Mathf.Sin(phase * 0.5f)) * 0.075f : Mathf.Sin(phase * 0.55f) * 0.018f;
            armSwing = 18f;
            legSwing = 20f;
        }
        else
        {
            bob = input > 0.05f ? Mathf.Abs(Mathf.Sin(phase)) * 0.07f : Mathf.Sin(phase * 0.65f) * 0.025f;
        }

        model.localPosition = Vector3.up * bob;
        model.localRotation = Quaternion.Euler(0f, 0f, gait * (characterType == PlayerCharacterType.EmberBrute ? 3f : 2f));
        if (leftArm != null) leftArm.localRotation = Quaternion.Euler(gait * armSwing, 0f, characterType == PlayerCharacterType.EmberBrute ? 0f : 7f);
        if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-gait * armSwing, 0f, characterType == PlayerCharacterType.EmberBrute ? 0f : -7f);
        if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-gait * legSwing, 0f, 0f);
        if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(gait * legSwing, 0f, 0f);

        if (isShowcase)
        {
            transform.localPosition = showcaseHome + Vector3.right * (Mathf.Sin(Time.time * showcaseSpeed + showcasePhase) * showcaseAmplitude);
            float selectedScale = selected ? 1.045f + Mathf.Sin(Time.time * 3f + showcasePhase) * 0.012f : 1f;
            transform.localScale = Vector3.one * characterScale * selectedScale;
        }
    }

    private void SetSelected(bool value)
    {
        selected = value;
        if (selectionDisc != null)
        {
            selectionDisc.gameObject.SetActive(value);
        }
    }

    private static Material Material(string name, Color color)
    {
        return VisualMaterials.Create(name, color, 0.02f, 0.42f);
    }

    private static GameObject CreatePart(string name, PrimitiveType type, Transform parent,
        Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        if (rotation.HasValue)
        {
            part.transform.localRotation = rotation.Value;
        }
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }
        return part;
    }
}
