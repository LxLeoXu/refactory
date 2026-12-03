using System.Collections.Generic;

public static class RecipeRules
{
    public static bool Validate(CraftingRecipe recipe, out Dictionary<string,int> costs, out string error)
    {
        costs = new Dictionary<string,int>(); error = "Neplatny recept";
        if(recipe == null || string.IsNullOrWhiteSpace(recipe.id) || recipe.resultAmount<=0 || ItemDatabase.Find(recipe.resultItemId)==null || recipe.ingredients==null || recipe.ingredients.Length==0) return false;
        foreach(var ingredient in recipe.ingredients)
        {
            if(ingredient==null || ingredient.amount<=0 || ItemDatabase.Find(ingredient.itemId)==null) return false;
            int previous=costs.TryGetValue(ingredient.itemId,out var n)?n:0;
            if((long)previous+ingredient.amount>int.MaxValue) return false;
            costs[ingredient.itemId]=previous+ingredient.amount;
        }
        error=null;return true;
    }
}
