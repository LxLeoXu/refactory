using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RecipeIngredient
{
    public string itemId;
    public int amount;
}

[Serializable]
public class CraftingRecipe
{
    public string id;
    public string name;
    public RecipeIngredient[] ingredients;
    public string resultItemId;
    public int resultAmount = 1;
}

[Serializable]
public class CraftingRecipeCollection
{
    public CraftingRecipe[] recipes;
}

// Add this component to GameManager. Reads Assets/Resources/recipes.json.
public class CraftingSystem : MonoBehaviour
{
    public Inventory inventory;
    public List<CraftingRecipe> recipes = new List<CraftingRecipe>();

    void Awake()
    {
        TextAsset file = Resources.Load<TextAsset>("recipes");
        if (file == null)
        {
            Debug.LogError("CraftingSystem: Missing Assets/Resources/recipes.json");
            return;
        }
        try
        {
            CraftingRecipeCollection data = JsonUtility.FromJson<CraftingRecipeCollection>(file.text);
            if (data == null || data.recipes == null)
            {
                Debug.LogError("CraftingSystem: recipes.json has no recipes array.");
                return;
            }
            var known = new HashSet<string>();
            foreach (var existing in recipes) if (existing != null) known.Add(existing.id);
            foreach (var recipe in data.recipes)
                if (RecipeRules.Validate(recipe, out _, out var error) && known.Add(recipe.id)) recipes.Add(recipe);
                else if (error != null) Debug.LogWarning("Skipped recipe: " + recipe?.id + " / " + error);
            Debug.Log("CraftingSystem: Loaded " + recipes.Count + " recipes.");
        }
        catch (Exception ex)
        {
            Debug.LogError("CraftingSystem: Invalid recipes.json: " + ex.Message);
        }
    }

    void Start()
    {
        if (inventory == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) inventory = player.GetComponent<Inventory>();
        }
    }

    public string GetBlockReason(CraftingRecipe recipe, bool resourcesOnly = false)
    {
        if(inventory==null)return Loc.T("Inventar nie je dostupny");
        if(!RecipeRules.Validate(recipe,out var costs,out var error))return error;
        foreach(var cost in costs)
            if(!inventory.HasItem(cost.Key,cost.Value))return Loc.T("Chyba: ")+ItemDatabase.DisplayName(cost.Key)+" ("+inventory.GetItemCount(cost.Key)+"/"+cost.Value+")";
        return inventory.CanExchange(costs,recipe.resultItemId,resourcesOnly?0:recipe.resultAmount)?null:Loc.T("Nedostatok miesta v batohu");
    }
    public bool CanCraft(CraftingRecipe recipe) => GetBlockReason(recipe)==null;
    public bool ResearchPrototype(CraftingRecipe recipe)
    {
        if(recipe==null || !FactoryPrototypeResearch.TryType(recipe.resultItemId,out var type) || FactoryPrototypeResearch.IsUnlocked(type))return false;
        string reason=GetBlockReason(recipe,true);
        if(reason!=null){GameplayFeedback.Show(reason);return false;}
        RecipeRules.Validate(recipe,out var costs,out _);
        if(!inventory.TryExchange(costs,null,0))return false;
        FactoryPrototypeResearch.Unlock(type);GameplayFeedback.Show(Loc.T("Vyskum dokonceny: ")+Loc.T(recipe.name));return true;
    }
    public bool Craft(CraftingRecipe recipe)
    {
        string reason=GetBlockReason(recipe);
        if(reason!=null){GameplayFeedback.Show(reason);return false;}
        RecipeRules.Validate(recipe,out var costs,out _);
        if(!inventory.TryExchange(costs,recipe.resultItemId,recipe.resultAmount))return false;
        GameplayFeedback.Show(Loc.T("Vyrobene: ")+ItemDatabase.DisplayName(recipe.resultItemId)+" x"+recipe.resultAmount);return true;
    }
}
