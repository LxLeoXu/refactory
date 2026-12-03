using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class FactoryMachine : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Inventory inventory;
    public CraftingSystem crafting;

    [Header("Machine Settings")]
    public string machineName = "Furnace";
    public string recipeId = "metal_plate_recipe";

    public float productionTime = 5f;
    public float interactionRange = 2.5f;

private bool isProducing;
private bool isReady;

// Stav stroja pre animacie a kontrolky
public bool IsProducing => isProducing;
public bool IsReady => isReady;

private float timer;

    private string outputItemId;
    private int outputAmount;

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null)
                player = p.transform;
        }

        if (inventory == null && player != null)
            inventory = player.GetComponent<Inventory>();

        if (crafting == null)
            crafting = FindFirstObjectByType<CraftingSystem>();

        if (recipeId == "weapon_part_recipe" && GetComponent<FactoryWeaponForge>() == null)
        {
            var forge = gameObject.AddComponent<FactoryWeaponForge>();
            forge.player = player;
            forge.crafting = crafting;
        }

        if (crafting == null)
            Debug.LogError("FactoryMachine: CraftingSystem missing!");
    }

    void Update()
    {
        // Machine production
        if (isProducing)
        {
            timer -= Time.deltaTime;

            if (timer <= 0f)
            {
                timer = 0f;
                isProducing = false;
                isReady = true;

                GameplayFeedback.Show(machineName + ": vyroba hotova");
            }
        }

        // Production continues while a menu is open, but input must not leak through it.
        if (!RefactoryUILayout.CanDraw(this)) return;
        if (player != null && player.GetComponent<PlayerStats>() is PlayerStats stats && stats.IsDead) return;

        // Interaction
        if (player == null || Keyboard.current == null)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance > interactionRange)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (isReady)
                CollectItem();
            else if (!isProducing)
                StartProduction();
        }
    }

    CraftingRecipe GetRecipe()
    {
        if (crafting == null)
            return null;

        return crafting.recipes.Find(
            r => r != null && r.id == recipeId
        );
    }

    Dictionary<string, int> GetIngredients(CraftingRecipe recipe)
    {
        return RecipeRules.Validate(recipe, out var costs, out _) ? costs : null;
    }

    bool CanProduce()
    {
        if (inventory == null || isProducing || isReady)
            return false;

        CraftingRecipe recipe = GetRecipe();
        var costs = GetIngredients(recipe);

        if (costs == null)
            return false;

        foreach (var cost in costs)
        {
            if (!inventory.HasItem(cost.Key, cost.Value))
                return false;
        }

        return true;
    }

    public void StartProduction()
    {
        if (!CanProduce())
        {
            GameplayFeedback.Show(crafting != null ? crafting.GetBlockReason(GetRecipe(),true) ?? "Stroj je obsadeny" : "Chyba recept");
            return;
        }

        CraftingRecipe recipe = GetRecipe();
        var costs = GetIngredients(recipe);

        if (!inventory.TryExchange(costs, null, 0)) return;

        outputItemId = recipe.resultItemId;
        outputAmount = recipe.resultAmount;

        timer = Mathf.Max(0.1f, productionTime);
        isProducing = true;

        Debug.Log(machineName + ": Production started!");
    }

    public void CollectItem()
    {
        if (!isReady || inventory == null)
            return;

        int collected = inventory.TryAddItem(outputItemId, outputAmount);
        if (collected == 0) { GameplayFeedback.Show("Batoh je plny. Vyrobok zostava v stroji."); return; }
        outputAmount -= collected;
        GameplayFeedback.Show("Prevzate: " + ItemDatabase.DisplayName(outputItemId) + " x" + collected);
        if (outputAmount > 0) return;

        Debug.Log(
            "Collected: " + outputItemId + " x" + outputAmount
        );

        isReady = false;
        outputItemId = null;
        outputAmount = 0;
    }

    void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this)) return;
        using (RefactoryUILayout.Begin(this))
        {
            if (player == null)
                return;

            float distance = Vector2.Distance(
                transform.position,
                player.position
            );

            if (distance > interactionRange)
                return;

            float width = Mathf.Min(320f, RefactoryUILayout.Width - 20f);
            float x = (RefactoryUILayout.Width - width) * 0.5f;
            float y = 150f;

            string text = machineName + "\n\n";

            if (isReady)
            {
                text += "Production complete!\n";
                text += outputItemId + " x" + outputAmount;
                text += "\n\n[E] Collect";
            }
            else if (isProducing)
            {
                text += "Producing...\n";
                text += "Time remaining: " + timer.ToString("0.0") + "s";
                text += "\n" + Mathf.RoundToInt((1f - timer / Mathf.Max(0.1f, productionTime)) * 100f) + "%";
            }
            else
            {
                CraftingRecipe recipe = GetRecipe();

                if (recipe == null)
                {
                    text += "Recipe not found!";
                }
                else
                {
                    text += "Result: " + recipe.resultItemId + "\n";

                    var costs = GetIngredients(recipe);

                    if (costs != null && inventory != null)
                    {
                        foreach (var cost in costs)
                        {
                            text += cost.Key + ": ";
                            text += inventory.GetItemCount(cost.Key);
                            text += "/" + cost.Value + "\n";
                        }
                    }

                    text += CanProduce()
                        ? "\n[E] Start Production"
                        : "\nNot enough materials";
                }
            }

            GUI.Box(new Rect(x, y, width, 190f), text);
        }
    }
}
