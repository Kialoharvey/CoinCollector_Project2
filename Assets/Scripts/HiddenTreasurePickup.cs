using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>One-time campaign treasure chest with a persistent, duplicate-safe coin reward.</summary>
[DisallowMultipleComponent]
public sealed class HiddenTreasurePickup : MonoBehaviour
{
    private int level;
    private int reward;
    private Transform chest;
    private Vector3 homePosition;
    private float phase;
    private bool collected;

    public static HiddenTreasurePickup Spawn(int campaignLevel, Vector3 position, int coinReward)
    {
        GameObject root = new GameObject("Hidden Treasure Chest L" + campaignLevel);
        root.transform.position = position;
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.05f;
        HiddenTreasurePickup pickup = root.AddComponent<HiddenTreasurePickup>();
        pickup.Initialize(campaignLevel, coinReward);
        return pickup;
    }

    private void Initialize(int campaignLevel, int coinReward)
    {
        level = CampaignLevelCatalog.ClampLevel(campaignLevel);
        reward = Mathf.Max(0, coinReward);
        homePosition = transform.position;
        phase = Random.Range(0f, Mathf.PI * 2f);
        BuildChest();
    }

    private void Update()
    {
        transform.position = homePosition + Vector3.up * (Mathf.Sin(Time.time * 2.2f + phase) * 0.12f);
        if (chest != null)
        {
            chest.Rotate(Vector3.up, 22f * Time.deltaTime, Space.Self);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || other.GetComponentInParent<PlayerHealth>() == null)
        {
            return;
        }

        collected = true;
        bool rewarded = PlayerMetaProgress.TryFindTreasure(level, reward);
        if (rewarded)
        {
            GameAudioFeedback.PlayPowerUp();
            Vector3 centerDirection = new Vector3(-transform.position.x, 0f, -transform.position.z).normalized;
            if (centerDirection.sqrMagnitude < 0.01f) centerDirection = Vector3.forward;
            PowerUpType secretPowerUp = level == 3 ? PowerUpType.CoinMagnet : PowerUpType.InvincibilityShield;
            PowerUpPickup.Spawn(secretPowerUp,
                transform.position + centerDirection * 1.8f + Vector3.up * 0.5f);
            ShowRewardMessage();
            Debug.Log("Hidden treasure found: +" + (reward + PlayerMetaProgress.RareGemCoinBonus) +
                " coins, one rare gem, and a hidden power-up.");
        }
        Destroy(gameObject);
    }

    private void BuildChest()
    {
        chest = new GameObject("Treasure Chest Art").transform;
        chest.SetParent(transform, false);

        Material wood = VisualMaterials.Create("Treasure Chest Dark Wood", new Color(0.27f, 0.1f, 0.035f), 0.08f, 0.44f);
        Material woodTop = VisualMaterials.Create("Treasure Chest Lid Wood", new Color(0.48f, 0.22f, 0.055f), 0.12f, 0.52f);
        Material gold = VisualMaterials.Create("Treasure Chest Gold Trim", new Color(1f, 0.69f, 0.12f), 0.56f, 0.8f,
            new Color(1f, 0.39f, 0.035f) * 0.72f);
        Material gem = VisualMaterials.Create("Treasure Chest Ruby", new Color(0.95f, 0.13f, 0.2f), 0.25f, 0.76f,
            new Color(0.8f, 0.025f, 0.06f) * 0.65f);

        CreatePart("Chest Base", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(1.05f, 0.76f, 0.78f), wood);
        CreatePart("Chest Lid", PrimitiveType.Sphere, new Vector3(0f, 0.84f, 0f), new Vector3(1.08f, 0.43f, 0.81f), woodTop);
        CreatePart("Chest Front Band", PrimitiveType.Cube, new Vector3(0f, 0.45f, -0.405f), new Vector3(0.14f, 0.85f, 0.055f), gold);
        CreatePart("Chest Left Band", PrimitiveType.Cube, new Vector3(-0.37f, 0.45f, -0.405f), new Vector3(0.09f, 0.85f, 0.055f), gold);
        CreatePart("Chest Right Band", PrimitiveType.Cube, new Vector3(0.37f, 0.45f, -0.405f), new Vector3(0.09f, 0.85f, 0.055f), gold);
        CreatePart("Chest Lock", PrimitiveType.Sphere, new Vector3(0f, 0.53f, -0.47f), new Vector3(0.25f, 0.29f, 0.12f), gold);
        CreatePart("Chest Ruby", PrimitiveType.Sphere, new Vector3(0f, 0.59f, -0.54f), new Vector3(0.11f, 0.13f, 0.07f), gem);
    }

    private GameObject CreatePart(string partName, PrimitiveType primitive, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = partName;
        part.transform.SetParent(chest, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    private void ShowRewardMessage()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        TMP_Text message = RuntimeUI.CreateText(canvas.transform, "Treasure Reward Message",
            "TREASURE + RARE GEM  •  +" + (reward + PlayerMetaProgress.RareGemCoinBonus) + " COINS  •  POWER-UP DROPPED",
            new Vector2(0f, 92f),
            new Vector2(650f, 52f), 30f, TextAlignmentOptions.Center, RuntimeUI.FindFont());
        message.fontStyle = FontStyles.Bold;
        message.enableAutoSizing = true;
        message.fontSizeMin = 15f;
        message.fontSizeMax = 30f;
        message.textWrappingMode = TextWrappingModes.NoWrap;
        message.color = new Color(1f, 0.82f, 0.28f);
        message.outlineWidth = 0.16f;
        message.outlineColor = new Color(0.08f, 0.035f, 0.01f, 0.96f);
        StartCoroutine(HideRewardMessage(message));
    }

    private static IEnumerator HideRewardMessage(TMP_Text message)
    {
        yield return new WaitForSeconds(2.4f);
        if (message != null) Destroy(message.gameObject);
    }
}
