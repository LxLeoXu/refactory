using System;
using System.Collections.Generic;
using UnityEngine;

public enum ProductionMode { Manual, Automatic, Disabled }
public enum ProductionStatus { Manual, Disabled, Invalid, Limit, Output, Ingredients, Ready, Running, Power, Offline }

[Serializable]
public sealed class ProductionControl
{
    public ProductionMode mode;
    public bool recipeLocked;
    [Min(1)] public int inputCapacity = 20, outputCapacity = 20;
    [Min(0)] public int limit;
    public List<string> inputIds = new List<string>(), outputIds = new List<string>();
    public long produced, cycles, towardLimit;
    public double operating, idle, unpowered;
    public bool automaticBatch;
    [NonSerialized] CraftingRecipe cached;
    [NonSerialized] Dictionary<string,int> costs;

    public bool AllowsOutput(string id) => mode != ProductionMode.Disabled &&
        (outputIds.Count == 0 || outputIds.Contains(id));

    public bool Receive(ConveyorInbox inbox, CraftingRecipe recipe, string id, bool commit)
    {
        if (mode == ProductionMode.Disabled || (inputIds.Count > 0 && !inputIds.Contains(id)) ||
            !Plan(recipe) || !costs.ContainsKey(id)) return false;
        int free = inputCapacity - inbox.Total;
        // Keep enough room for the other ingredients in one complete batch.
        int reserved = 0;
        foreach (var c in costs)
            if (c.Key != id) reserved += Math.Max(0,c.Value-inbox.Count(c.Key));
        if (free <= reserved) return false;
        // The machine can hold several backpack stacks of one ingredient.
        return inbox.Accept(id,recipe,commit,inputCapacity);
    }

    bool Plan(CraftingRecipe recipe)
    {
        if (recipe == null) return false;
        if (!ReferenceEquals(recipe,cached))
        {
            cached = recipe;
            if (!RecipeRules.Validate(recipe,out costs,out _)) costs = null;
        }
        return costs != null;
    }

    public ProductionStatus Evaluate(CraftingRecipe recipe, ConveyorInbox inbox, int finished, bool connected)
    {
        if (mode == ProductionMode.Disabled) return ProductionStatus.Disabled;
        if (mode == ProductionMode.Manual) return ProductionStatus.Manual;
        if (!connected) return ProductionStatus.Offline;
        if (!Plan(recipe)) return ProductionStatus.Invalid;
        if (limit > 0 && towardLimit > (long)limit-recipe.resultAmount) return ProductionStatus.Limit;
        if (finished > outputCapacity-recipe.resultAmount) return ProductionStatus.Output;
        foreach (var c in costs)
            if (inbox.Count(c.Key) < c.Value) return ProductionStatus.Ingredients;
        return ProductionStatus.Ready;
    }

    public bool Begin(CraftingRecipe recipe, ConveyorInbox inbox, int finished, bool connected, bool supplied)
    {
        if (!supplied || Evaluate(recipe,inbox,finished,connected)!=ProductionStatus.Ready) return false;
        // Use the existing transaction with no player inventory fallback.
        if (!inbox.Pay(null,costs)) return false;
        automaticBatch = true;
        return true;
    }

    public void Complete(int n)
    {
        produced += n;
        cycles++;
        if (automaticBatch) towardLimit += n;
        automaticBatch = false;
    }

    public void CountTime(float dt, bool wantsPower, bool powered)
    {
        if (dt <= 0) return;
        if (!wantsPower) idle += dt;
        else if (!powered) unpowered += dt;
        else operating += dt;
    }

    public ProductionControl Snapshot()
    {
        var copy=(ProductionControl)MemberwiseClone();
        copy.inputIds=new List<string>(inputIds);
        copy.outputIds=new List<string>(outputIds);
        copy.cached=null;
        copy.costs=null;
        return copy;
    }

    public bool Valid()
    {
        return Enum.IsDefined(typeof(ProductionMode), mode) && inputCapacity>0 && outputCapacity>0 &&
            limit>=0 && towardLimit>=0 && towardLimit<=produced && cycles>=0 &&
            operating>=0 && idle>=0 && unpowered>=0 && !double.IsInfinity(operating+idle+unpowered) &&
            inputIds!=null && outputIds!=null && inputIds.TrueForAll(id=>ItemDatabase.Find(id)!=null) &&
            outputIds.TrueForAll(id=>ItemDatabase.Find(id)!=null);
    }
}
