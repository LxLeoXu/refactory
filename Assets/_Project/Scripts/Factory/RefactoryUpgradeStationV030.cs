using UnityEngine;
using UnityEngine.InputSystem;

// Day 11: adds player progression to the existing station without replacing its recipe.
[DisallowMultipleComponent]
public sealed class RefactoryUpgradeStationV030 : MonoBehaviour
{
    [Header("Existing player components")]
    public PlayerStats stats;
    public PlayerController controller;
    public Inventory inventory;

    [Header("Interaction and balancing")]
    [Min(0.5f)] public float interactionRange = 2.5f;
    public string currencyId = "scrap";
    [Range(1, 10)] public int maxLevel = 5;
    [Min(1)] public int vitalityCost = 10;
    [Min(1)] public int armorCost = 15;
    [Min(1)] public int mobilityCost = 10;
    [Min(1)] public int efficiencyCost = 10;
    [Min(0)] public int extraCostPerLevel = 5;
    [Min(1f)] public float healthPerLevel = 10f;
    [Range(0.01f, 0.2f)] public float armorPerLevel = 0.05f;
    [Range(0.01f, 0.2f)] public float speedPerLevel = 0.05f;
    [Range(0.01f, 0.2f)] public float efficiencyPerLevel = 0.05f;
    [Range(0.05f, 0.8f)] public float armorCap = 0.8f;

    // Runtime only: same scene/player across runs. No PlayerPrefs or save changes.
    private readonly int[] levels = new int[4];
    private float baseSpeed, baseDrain;
    private bool initialized, open, ownsControllerLock, purchasing;
    private string message = "Choose an upgrade. Levels last for this play session.";
    private GUIStyle title, body, muted, heading, button, smallButton;
    private Vector2 scroll;
    private static readonly string[] Names = { "VITALITY", "ARMOR", "MOBILITY", "ENERGY EFFICIENCY" };
    private static readonly string[] Descriptions = {
        "Increase maximum health and restore the added HP.",
        "Reduce incoming damage (up to the armor cap).",
        "Increase walking speed, based on initial movement speed.",
        "Reduce hunger drain, based on initial hunger drain."
    };

    private void Start()
    {
        if (stats == null) stats = FindFirstObjectByType<PlayerStats>();
        if (stats != null)
        {
            if (controller == null) controller = stats.GetComponent<PlayerController>();
            if (inventory == null) inventory = stats.GetComponent<Inventory>();
        }
        if (stats == null || controller == null || inventory == null ||
            controller.gameObject != stats.gameObject || inventory.gameObject != stats.gameObject)
        {
            Debug.LogError("Day 11: Assign PlayerStats, PlayerController and Inventory from the same player.", this);
            return;
        }
        baseSpeed = Mathf.Max(0f, controller.moveSpeed);
        baseDrain = Mathf.Max(0f, stats.hungerDrainPerSecond);
        initialized = true;
    }

    private bool Near()
    {
        return initialized && stats != null && controller != null && inventory != null && !stats.IsDead &&
            ((Vector2)stats.transform.position - (Vector2)transform.position).sqrMagnitude <= interactionRange * interactionRange;
    }

    private void Update()
    {
        if (FactoryAutomationPanel.HandlesInput || ConveyorSystem.HandlesInput) return;
        if (!Near() || Time.timeScale <= 0f)
        {
            Close();
            return;
        }
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.uKey.wasPressedThisFrame) return;
        if (open) Close();
        else if (controller.enabled)
        {
            // Avoid firing/moving while using mouse buttons in the upgrade menu.
            ownsControllerLock = true;
            controller.enabled = false;
            Rigidbody2D rb = stats.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            open = true;
        }
    }

    private void Close()
    {
        open = false;
        if (ownsControllerLock && controller != null && stats != null && !stats.IsDead)
            controller.enabled = true;
        ownsControllerLock = false;
    }

    private void OnDisable() { Close(); }

    private int Cost(int i)
    {
        int first = i == 0 ? vitalityCost : i == 1 ? armorCost : i == 2 ? mobilityCost : efficiencyCost;
        return Mathf.Max(1, first) + Mathf.Max(0, extraCostPerLevel) * levels[i];
    }

    private float Current(int i)
    {
        switch (i)
        {
            case 0: return stats.maxHealth;
            case 1: return stats.armorReduction;
            case 2: return controller.moveSpeed;
            default: return stats.hungerDrainPerSecond;
        }
    }

    private float Next(int i)
    {
        float value = Current(i);
        switch (i)
        {
            case 0: return value + Mathf.Max(0f, healthPerLevel);
            case 1: return Mathf.Max(value, Mathf.Min(armorCap, value + armorPerLevel));
            case 2: return value + baseSpeed * speedPerLevel;
            default: return Mathf.Max(0f, value - baseDrain * efficiencyPerLevel);
        }
    }

    private bool Capped(int i)
    {
        return levels[i] >= maxLevel || Mathf.Abs(Next(i) - Current(i)) < 0.00001f;
    }

    [System.NonSerialized] public FactoryPowerManager grid;

    private bool CanBuy(int i)
    {
        return open && Near() && Time.timeScale > 0f && !purchasing && !Capped(i) &&
            !string.IsNullOrWhiteSpace(currencyId) && inventory.GetItemCount(currencyId) >= Cost(i);
    }

    private void Buy(int i)
    {
        if (!CanBuy(i)) return;
        if (grid != null && !grid.TryUpgrade())
        {
            message = Loc.T("Upgrade station busy or insufficient power.");
            return;
        }
        int cost = Cost(i);
        float next = Next(i);
        purchasing = true;
        try
        {
            // Only grant a level after the existing inventory confirms payment.
            if (!inventory.RemoveItem(currencyId, cost))
            {
                message = Loc.T("Not enough resources.");
                return;
            }
            switch (i)
            {
                case 0:
                    float added = next - stats.maxHealth;
                    stats.maxHealth = next;
                    stats.Heal(Mathf.Max(0f, added)); // refresh existing health HUD event
                    break;
                case 1: stats.armorReduction = next; break;
                case 2: controller.moveSpeed = next; break;
                case 3: stats.hungerDrainPerSecond = next; break;
            }
            levels[i]++;
            message = Loc.T(Names[i]) + Loc.T(" upgraded to level ") + levels[i] + ".";
            Debug.Log("Day 11: " + message + " Paid " + cost + " " + currencyId, this);
        }
        finally { purchasing = false; }
    }

    private static string Format(int i, float value)
    {
        if (i == 1) return (value * 100f).ToString("0.#") + "%";
        if (i == 2) return value.ToString("0.##") + " u/s";
        if (i == 3) return value.ToString("0.###") + " /s";
        return value.ToString("0.#") + " HP";
    }

    private void Styles()
    {
        if (title != null) return;
        title = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold };
        title.normal.textColor = new Color(1f, 0.78f, 0.35f);
        heading = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
        heading.normal.textColor = Color.white;
        body = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
        body.normal.textColor = new Color(0.9f, 0.94f, 1f);
        muted = new GUIStyle(body) { fontSize = 13 };
        muted.normal.textColor = new Color(0.66f, 0.75f, 0.82f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
        smallButton = new GUIStyle(GUI.skin.button) { fontSize = 14 };
    }

    private static void Fill(Rect r, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void OnGUI()
    {
        if (!Near() || Time.timeScale <= 0f) return;
        Styles();
        int previousDepth = GUI.depth;
        GUI.depth = -100;
        if (!open)
        {
            if (controller.enabled)
            {
                float w = Mathf.Min(300f, Screen.width - 12f);
                GUI.Box(new Rect((Screen.width - w) / 2f, Mathf.Max(0f, Screen.height - 125f), w, 32f), Loc.T("[U] PLAYER UPGRADES"));
            }
            GUI.depth = previousDepth;
            return;
        }
        Matrix4x4 oldMatrix = GUI.matrix;
        bool oldEnabled = GUI.enabled;
        try
        {
            // Reference layout, uniformly scaled to fit small Game views.
            float scale = Mathf.Min(1.25f, Mathf.Min(Screen.width / 760f, Screen.height / 590f));
            if (scale <= 0f) return;
            float w = 720f, h = 550f;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - w * scale) / 2f,
                (Screen.height - h * scale) / 2f, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
            Fill(new Rect(0, 0, w, h), new Color(0.055f, 0.085f, 0.12f, 0.99f));
            Fill(new Rect(0, 0, w, 4), new Color(1f, 0.68f, 0.25f));
            GUI.Label(new Rect(20, 15, 540, 38), Loc.T("PLAYER UPGRADES"), title);
            if (GUI.Button(new Rect(610, 18, 90, 30), Loc.T("Close [U]"), smallButton)) { Close(); return; }
            GUI.Label(new Rect(20, 56, 680, 25), Loc.T("AVAILABLE  ") + inventory.GetItemCount(currencyId) + " " + currencyId.ToUpperInvariant(), heading);
            GUI.Label(new Rect(20, 83, 680, 24), Loc.T("Choose an upgrade | +") + extraCostPerLevel + Loc.T(" cost per level"), muted);
            scroll = GUI.BeginScrollView(new Rect(18, 115, 684, 376), scroll, new Rect(0, 0, 660, 376));
            for (int i = 0; i < 4; i++)
            {
                float y = i * 94f;
                Fill(new Rect(0, y, 660, 87), new Color(0.11f, 0.16f, 0.21f));
                Fill(new Rect(0, y, 3, 87), new Color(0.30f, 0.75f, 0.83f));
                GUI.Label(new Rect(12, y + 6, 430, 25), Loc.T(Names[i]) + Loc.T("   LV ") + levels[i] + "/" + maxLevel, heading);
                GUI.Label(new Rect(12, y + 31, 430, 21), Descriptions[i], muted);
                GUI.Label(new Rect(12, y + 55, 430, 25), Format(i, Current(i)) + "  >  " + Format(i, Next(i)), body);
                bool capped = Capped(i);
                GUI.Label(new Rect(462, y + 7, 186, 23), capped ? Loc.T("LIMIT REACHED") : Cost(i) + " " + currencyId, body);
                GUI.enabled = oldEnabled && CanBuy(i);
                if (GUI.Button(new Rect(462, y + 35, 185, 37), capped ? "MAX" : Loc.T("UPGRADE"), button)) Buy(i);
                GUI.enabled = oldEnabled;
            }
            GUI.EndScrollView();
            GUI.Label(new Rect(20, 501, 680, 40), Loc.T(message), body);
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.enabled = oldEnabled;
            GUI.depth = previousDepth;
        }
    }
}
