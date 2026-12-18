using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// REFACTORY v0.3 Day 7. A new VIEW of the existing CraftingSystem, not a second crafting system.
// Expected public API from the game-jam version: crafting.recipes, inventory,
// CanCraft(CraftingRecipe), Craft(CraftingRecipe), inventory.GetItemCount(string).
[DisallowMultipleComponent]
public sealed class RefactoryCraftingUIV030 : MonoBehaviour
{
    [Header("Existing crafting system")]
    public CraftingSystem crafting;

    [Header("Optional base-only restriction")]
    public bool requireNearStation = false;
    public Transform craftingStation;
    [Min(0.5f)] public float interactionRange = 3f;

    [Header("Controls")]
    public bool lockPlayerControlsWhileOpen = true;
    [Range(1, 25)] public int batchLimit = 5;

    private Transform player;
    private PlayerController playerController;
    private bool controllerWasEnabled;
    private bool open;
    private bool craftableOnly;
    private int selected;
    private Vector2 recipeScroll;
    private Vector2 detailScroll;
    private string status = "Select a recipe.";

    private GUIStyle titleStyle;
    private GUIStyle headingStyle;
    private GUIStyle bodyStyle;
    private GUIStyle quietStyle;

    private void OnEnable() => RefactoryUILayout.RegisterModal(this, () => open);

    private void Start()
    {
        if (crafting == null) crafting = GetComponent<CraftingSystem>();
        if (crafting == null) crafting = FindFirstObjectByType<CraftingSystem>();
        ResolvePlayer();
    }

    private void ResolvePlayer()
    {
        if (player != null) return;
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found == null) return;
        player = found.transform;
        playerController = found.GetComponent<PlayerController>();
    }

    private bool CanOpenHere()
    {
        if (!requireNearStation) return true;
        if (player == null || craftingStation == null) return false;
        Vector2 delta = (Vector2)player.position - (Vector2)craftingStation.position;
        return delta.sqrMagnitude <= interactionRange * interactionRange;
    }

    private void Update()
    {
        if (FactoryAutomationPanel.HandlesInput || ConveyorSystem.HandlesInput) return;
        if (Time.timeScale == 0f)
        {
            if (open) SetOpen(false);
            return;
        }
        if (player == null) ResolvePlayer();
        if (open && !CanOpenHere()) SetOpen(false);

        Keyboard kb = Keyboard.current;
        if (kb == null || !RefactoryUILayout.CanDraw(this)) return;
        if (open && kb.escapeKey.wasPressedThisFrame)
        {
            SetOpen(false);
            return;
        }
        if (kb.cKey.wasPressedThisFrame)
        {
            if (open) SetOpen(false);
            else if (CanOpenHere()) SetOpen(true);
        }
    }

    private void SetOpen(bool value)
    {
        if (open == value) return;
        open = value;
        if (open)
        {
            if (lockPlayerControlsWhileOpen && playerController != null)
            {
                controllerWasEnabled = playerController.enabled;
                if (controllerWasEnabled) playerController.enabled = false;
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            if (controllerWasEnabled && playerController != null)
            {
                // The crafting UI disabled the controller, so restore it even if
                // PauseMenu has set timeScale=0; otherwise it stays disabled after resume.
                PlayerStats stats = player != null ? player.GetComponent<PlayerStats>() : null;
                if (stats == null || !stats.IsDead)
                    playerController.enabled = true;
            }
            controllerWasEnabled = false;
        }
    }

    private void OnDisable()
    {
        if (open) SetOpen(false);
    }

    private void BuildStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 23;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(1f, 0.83f, 0.44f);
        headingStyle = new GUIStyle(GUI.skin.label);
        headingStyle.fontSize = 17;
        headingStyle.fontStyle = FontStyle.Bold;
        headingStyle.wordWrap = true;
        headingStyle.normal.textColor = Color.white;
        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.fontSize = 14;
        bodyStyle.wordWrap = true;
        bodyStyle.normal.textColor = new Color(0.9f, 0.94f, 1f);
        quietStyle = new GUIStyle(bodyStyle);
        quietStyle.normal.textColor = new Color(0.68f, 0.77f, 0.85f);
    }

    private List<CraftingRecipe> GetVisibleRecipes()
    {
        var result = new List<CraftingRecipe>();
        if (crafting == null || crafting.recipes == null) return result;
        foreach (CraftingRecipe recipe in crafting.recipes)
        {
            if (recipe == null) continue;
            if (craftableOnly && !crafting.CanCraft(recipe)) continue;
            result.Add(recipe);
        }
        return result;
    }

    private void OnGUI()
    {
        if (!open || !RefactoryUILayout.CanDraw(this)) return;
        BuildStyles();
        float width = Mathf.Min(760f, Screen.width - 24f);
        float height = Mathf.Min(560f, Screen.height - 24f);
        if (width < 240f || height < 200f) return;
        Rect rect = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
        GUI.Box(rect, GUIContent.none);
        GUILayout.BeginArea(new Rect(rect.x + 14f, rect.y + 10f, rect.width - 28f, rect.height - 22f));
        try
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("REFACTORY  /  CRAFTING"), titleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Loc.T("CLOSE [C]"), GUILayout.Width(110), GUILayout.Height(30))) SetOpen(false);
            GUILayout.EndHorizontal();
            GUILayout.Space(10f);

            if (crafting == null || crafting.inventory == null)
            {
                GUILayout.Label("CraftingSystem / Inventory missing. Check existing references.", bodyStyle);
                return;
            }

            craftableOnly = GUILayout.Toggle(craftableOnly, Loc.T("Show craftable recipes only"));
            List<CraftingRecipe> visible = GetVisibleRecipes();
            if (visible.Count == 0)
            {
                GUILayout.Label("No recipes available. Check Assets/Resources/recipes.json.", bodyStyle);
                return;
            }
            selected = Mathf.Clamp(selected, 0, visible.Count - 1);

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(Mathf.Min(245f, width * 0.38f)));
            GUILayout.Label(Loc.T("RECIPES"), headingStyle);
            recipeScroll = GUILayout.BeginScrollView(recipeScroll);
            for (int i = 0; i < visible.Count; i++)
            {
                CraftingRecipe recipe = visible[i];
                string name = string.IsNullOrEmpty(recipe.name) ? recipe.id : Loc.T(recipe.name);
                bool craftable = crafting.CanCraft(recipe);
                string marker = craftable ? "[READY] " : "[LOCKED] ";
                if (GUILayout.Button((i == selected ? "> " : "  ") + marker + name, GUILayout.Height(42f)))
                {
                    selected = i;
                    status = Loc.T("Selected ") + name;
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(GUI.skin.box, GUILayout.ExpandWidth(true));
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            CraftingRecipe current = visible[selected];
            GUILayout.Label(string.IsNullOrEmpty(current.name) ? current.id : current.name, headingStyle);
            GUILayout.Space(8f);
            GUILayout.Label(Loc.T("REQUIRES"), quietStyle);
            Dictionary<string, int> costs = GetCosts(current);
            if (costs.Count == 0) GUILayout.Label("No valid ingredient data", bodyStyle);
            foreach (KeyValuePair<string, int> cost in costs)
            {
                int owned = crafting.inventory.GetItemCount(cost.Key);
                Color previous = GUI.color;
                GUI.color = owned >= cost.Value ? new Color(0.65f, 1f, 0.76f) : new Color(1f, 0.62f, 0.55f);
                GUILayout.Label(ItemDatabase.DisplayName(cost.Key) + "      " + owned + " / " + cost.Value, bodyStyle);
                GUI.color = previous;
            }
            GUILayout.Space(12f);
            GUILayout.Label(Loc.T("OUTPUT"), quietStyle);
            GUILayout.Label(ItemDatabase.DisplayName(current.resultItemId) + "  x" + current.resultAmount, headingStyle);
            GUILayout.Space(16f);
            bool canCraft = crafting.CanCraft(current);
            GUI.enabled = canCraft;
            if (GUILayout.Button(Loc.T("CRAFT  x1"), GUILayout.Height(36f))) CraftMany(current, 1);
            if (GUILayout.Button(Loc.T("CRAFT  UP TO  ") + batchLimit, GUILayout.Height(36f))) CraftMany(current, batchLimit);
            GUI.enabled = true;
            if (!canCraft) GUILayout.Label(Loc.T("Missing resources or invalid recipe."), quietStyle);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
            GUILayout.Label(Loc.T(status), quietStyle);
        }
        finally
        {
            GUI.enabled = true;
            GUILayout.EndArea();
        }
    }

    private static Dictionary<string, int> GetCosts(CraftingRecipe recipe)
    {
        var result = new Dictionary<string, int>();
        if (recipe == null || recipe.ingredients == null) return result;
        foreach (RecipeIngredient ing in recipe.ingredients)
        {
            if (ing == null || string.IsNullOrEmpty(ing.itemId) || ing.amount <= 0) continue;
            if (!result.ContainsKey(ing.itemId)) result.Add(ing.itemId, 0);
            result[ing.itemId] += ing.amount;
        }
        return result;
    }

    private void CraftMany(CraftingRecipe recipe, int count)
    {
        if (crafting == null || recipe == null) return;
        int crafted = 0;
        for (int i = 0; i < count; i++)
        {
            if (!crafting.CanCraft(recipe) || !crafting.Craft(recipe)) break;
            crafted++;
        }
        status = crafted == 0 ? Loc.T("Not enough resources.") : Loc.T("Crafted ") + ItemDatabase.DisplayName(recipe.resultItemId) + " x" + (crafted * recipe.resultAmount) + ".";
    }
}
