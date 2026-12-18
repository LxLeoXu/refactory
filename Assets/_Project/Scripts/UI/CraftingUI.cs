using UnityEngine;
using UnityEngine.InputSystem;

// Temporary no-Canvas crafting window. Toggle with C. No old Input API.
public class CraftingUI : MonoBehaviour
{
    public CraftingSystem crafting;
    public bool showCrafting = false;
    private Vector2 scroll;

    void OnEnable()
    {
        RefactoryUILayout.RegisterModal(this, () => showCrafting);
    }

    void Start()
    {
        if (crafting == null) crafting = GetComponent<CraftingSystem>();
        if (crafting == null) crafting = FindFirstObjectByType<CraftingSystem>();
    }

    void Update()
    {
        if (!RefactoryUILayout.CanDraw(this)) return;
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            showCrafting = !showCrafting;
    }

    void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this)) return;
        using (RefactoryUILayout.Begin(this))
        {
            if (!showCrafting) return;

            float width = Mathf.Min(440f, RefactoryUILayout.Width - 20f);
            Rect area = RefactoryUILayout.Centered(width, 490f);
            GUI.Box(area, Loc.T("CRAFTING  (C - close)"));

            GUILayout.BeginArea(new Rect(area.x + 12, area.y + 27, area.width - 24, area.height - 39));
            if (crafting == null || crafting.inventory == null)
            {
                GUILayout.Label("Missing CraftingSystem or Player Inventory.");
            }
            else if (crafting.recipes.Count == 0)
            {
                GUILayout.Label("No crafting recipes loaded. Check recipes.json.");
            }
            else
            {
                GUILayout.Label(Loc.T("Prototypy zbrani: [F] pri Assembleri vo factory."));
                scroll = GUILayout.BeginScrollView(scroll);
                foreach (CraftingRecipe recipe in crafting.recipes)
                {
                    if (recipe == null || FactoryPrototypeResearch.TryType(recipe.resultItemId, out _)) continue;
                    GUILayout.BeginVertical(GUI.skin.box);
                    GUILayout.Label(string.IsNullOrEmpty(recipe.name) ? recipe.id : Loc.T(recipe.name));
                    if (recipe.ingredients != null)
                    {
                        foreach (RecipeIngredient ingredient in recipe.ingredients)
                        {
                            if (ingredient == null) continue;
                            int owned = crafting.inventory.GetItemCount(ingredient.itemId);
                            GUILayout.Label("  " + ItemDatabase.DisplayName(ingredient.itemId) + ": " + owned + "/" + ingredient.amount);
                        }
                    }
                    GUILayout.Label(Loc.T("Vysledok: ") + ItemDatabase.DisplayName(recipe.resultItemId) + " x" + recipe.resultAmount);
                    bool canCraft = crafting.CanCraft(recipe);
                    GUI.enabled = canCraft;
                    if (GUILayout.Button(canCraft ? Loc.T("VYROBIT") : crafting.GetBlockReason(recipe), GUILayout.Height(30)))
                        crafting.Craft(recipe);
                    GUI.enabled = true;
                    GUILayout.EndVertical();
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }
    }
}
