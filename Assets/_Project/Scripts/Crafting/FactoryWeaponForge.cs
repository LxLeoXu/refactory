using UnityEngine;
using UnityEngine.InputSystem;

// Put this on the EXISTING Assembler scene object. [E] original production, [F] weapon crafting.
// Uses the existing CraftingSystem and recipes.json, not a second inventory.
public class FactoryWeaponForge : MonoBehaviour
{
    [Min(1f)] public float interactionRange = 2.5f;
    public Transform player;
    public CraftingSystem crafting;

    bool showMenu;
    Vector2 scroll;
    readonly string[] weaponRecipes = {
        "factory_scrap_shotgun_recipe",
        "factory_crystal_rifle_recipe",
        "factory_furnace_cannon_recipe"
    };

    void OnEnable()
    {
        RefactoryUILayout.RegisterModal(this, () => showMenu);
    }

    void Start()
    {
        if (player == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) player = go.transform;
        }
        if (crafting == null) crafting = FindFirstObjectByType<CraftingSystem>();
    }

    void Update()
    {
        if (!RefactoryUILayout.CanDraw(this)) return;
        if (player == null || crafting == null) return;
        bool near = Vector2.Distance(transform.position, player.position) <= interactionRange;
        if (!near) { showMenu = false; return; }
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            showMenu = !showMenu;
    }

    void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this)) return;
        using (RefactoryUILayout.Begin(this))
        {
            if (player == null || crafting == null || crafting.inventory == null) return;
            if (Vector2.Distance(transform.position, player.position) > interactionRange) return;

            if (!showMenu)
            {
                GUI.Box(new Rect((RefactoryUILayout.Width - 320f) * 0.5f, 350f, 320f, 35f),
                    Loc.T("[F] Factory - vyskum prototypov"));
                return;
            }

            float width = Mathf.Min(390f, RefactoryUILayout.Width - 20f);
            float h = Mathf.Min(420f, RefactoryUILayout.Height - 30f);
            Rect area = RefactoryUILayout.Centered(width, h);
            GUI.Box(area, Loc.T("VYSKUM PROTOTYPOV  [F] zavriet"));
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 30f, area.width - 24f, area.height - 42f));
            GUILayout.Label(Loc.T("Vyrob suciastky v strojoch a odomkni plan.\nTerminal v dungeone vyda zbran na jednu vypravu."));
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (string id in weaponRecipes)
            {
                CraftingRecipe recipe = crafting.recipes.Find(r => r != null && r.id == id);
                if (recipe == null)
                {
                    GUILayout.Label("Missing recipe: " + id);
                    continue;
                }
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(Loc.T(recipe.name));
                foreach (RecipeIngredient ingredient in recipe.ingredients)
                    if (ingredient != null)
                        GUILayout.Label(ItemDatabase.DisplayName(ingredient.itemId) + ": " + crafting.inventory.GetItemCount(ingredient.itemId) + "/" + ingredient.amount);
                FactoryPrototypeResearch.TryType(recipe.resultItemId, out var type);
                GUILayout.Label(type == FactoryWeapons.WeaponType.ScrapShotgun ? Loc.T("Terminaly: zelena / zlta - brokovnica")
                    : type == FactoryWeapons.WeaponType.CrystalRifle ? Loc.T("Terminaly: modra / fialova - puska") : Loc.T("Terminaly: oranzova / cervena - delo"));
                bool unlocked = FactoryPrototypeResearch.IsUnlocked(type);
                bool canCraft = !unlocked && crafting.GetBlockReason(recipe,true)==null;
                GUI.enabled = canCraft;
                if (GUILayout.Button(unlocked ? Loc.T("PLAN ODOMKNUTY") : canCraft ? Loc.T("VYSKUMAT PROTOTYP") : crafting.GetBlockReason(recipe,true), GUILayout.Height(26f)))
                    crafting.ResearchPrototype(recipe);
                GUI.enabled = true;
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
