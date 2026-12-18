using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Station-only recipes stay out of the instant hand-crafting list.
public interface IFactoryPort
{
    float PowerWatts { get; }
    bool AutomationAllowed { get; }
    CraftingRecipe SelectedRecipe { get; }
    int AvailableOutput { get; }
}

[RequireComponent(typeof(FactoryMachine), typeof(SpriteRenderer)), DisallowMultipleComponent]
public abstract class TimedRecipeStation : MonoBehaviour, IFactoryPort
{
    [Serializable]
    public sealed class Crop : CraftingRecipe
    {
        [Min(0.1f)] public float seconds;
    }

    protected static Crop Batch(string input, int cost, string output, int amount, float seconds, string prefix = "hydro_") =>
        new Crop {
            id = prefix + output, resultItemId = output, resultAmount = amount, seconds = seconds,
            ingredients = new[] { new RecipeIngredient { itemId = input, amount = cost } }
        };

    public abstract Crop[] Recipes { get; }
    protected abstract Sprite ActiveSprite { get; }
    protected virtual Color WorkingColor => Color.cyan;
    public Sprite idle, ready;
    public Light2D lamp;

    [Header("Reserved for future factory integration")]
    [Min(0)] public float powerWatts;
    public bool allowAutomation = true;
    public float PowerWatts => powerWatts > 0 ? powerWatts : (this is HydroponicStation ? 10 : 15);
    public bool AutomationAllowed => allowAutomation;
    public CraftingRecipe SelectedRecipe => machine == null ? null : Find(machine.recipeId);
    public int AvailableOutput => machine == null ? 0 : machine.AvailableOutput;

    FactoryMachine machine;
    SpriteRenderer display;

    protected void Awake()
    {
        machine = GetComponent<FactoryMachine>();
        display = GetComponent<SpriteRenderer>();
    }

    public Crop Find(string id)
    {
        foreach (var c in Recipes) if (c!=null && c.id==id) return c;
        return null;
    }

    public bool ValidCatalog()
    {
        if (Recipes == null || Recipes.Length == 0) return false;
        var ids = new System.Collections.Generic.HashSet<string>();
        foreach (var c in Recipes)
            if (c == null || !(c.seconds >= 0.1f && c.seconds <= 1000000f) ||
                !ids.Add(c.id) || !RecipeRules.Validate(c, out _, out _)) return false;
        return true;
    }

    public void Select(string id)
    {
        if (machine.IsProducing || machine.IsReady || (machine.control.recipeLocked && id!=machine.recipeId)) return;
        var crop = Find(id);
        if (crop == null) return;
        machine.recipeId = crop.id;
        machine.productionTime = crop.seconds;
    }

    public void Cycle(int direction)
    {
        int i = Array.IndexOf(Recipes, Find(machine.recipeId));
        Select(Recipes[(i + direction + Recipes.Length) % Recipes.Length].id);
    }

    protected void LateUpdate()
    {
        display.sprite = machine.IsReady ? ready : machine.IsProducing && !machine.PowerPaused ? ActiveSprite : idle;
        if (lamp == null) return;
        lamp.color = machine.IsReady ? new Color(0.38f, 1, 0.32f) : machine.IsProducing ? WorkingColor : new Color(0.05f, 0.95f, 1);
        lamp.intensity = machine.PowerPaused ? 0 : machine.IsReady ? 1.15f : machine.IsProducing ?
            0.75f + 0.2f * Mathf.Sin(Time.time * 3f) : 0.32f;
    }

    public void Draw(float secondsLeft, int available)
    {
        var c = Find(machine.recipeId);
        if (!RecipeRules.Validate(c, out var costs, out _)) return;
        bool farm = this is HydroponicStation;
        float x = (RefactoryUILayout.Width - 360) / 2;
        float y = 110;
        GUI.Box(new Rect(x, y, 360, 178 + 22 * costs.Count), Loc.T(machine.machineName));
        x += 16;
        y += 28;
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && !machine.IsProducing && !machine.IsReady && !machine.control.recipeLocked;
        if (GUI.Button(new Rect(x, y, 34, 26), "<")) Cycle(-1);
        if (GUI.Button(new Rect(x+294, y, 34, 26), ">")) Cycle(1);
        GUI.enabled = enabled;
        GUI.Label(new Rect(x+52, y+3, 240, 22), $"{c.resultAmount}x {ItemDatabase.DisplayName(c.resultItemId)}   /   {machine.Duration:0.#} s");
        y += 33;
        foreach (var cost in costs)
        {
            GUI.Label(new Rect(x, y, 328, 22), $"{ItemDatabase.DisplayName(cost.Key)}  {Loc.T("Batoh")} {machine.inventory.GetItemCount(cost.Key)} {Loc.T("+ pas")} {machine.Inbox.Count(cost.Key)} / {cost.Value}");
            y += 22;
        }
        float fraction = machine.IsReady ? 1 : machine.IsProducing ? Mathf.Clamp01(1 - secondsLeft / machine.Duration) : 0;
        var old = GUI.color;
        GUI.color = new Color(0.05f, 0.16f, 0.19f);
        GUI.DrawTexture(new Rect(x, y+8, 328, 8), Texture2D.whiteTexture);
        GUI.color = machine.IsReady ? Color.green : WorkingColor;
        GUI.DrawTexture(new Rect(x, y+8, 328 * fraction, 8), Texture2D.whiteTexture);
        GUI.color = old;
        string action = farm ? Loc.T("Rast") : Loc.T("Spracovanie");
        GUI.Label(new Rect(x, y+24, 328, 24), machine.IsReady ? $"{Loc.T("Hotovo   /   Na vyzdvihnutie:")} {available} {Loc.T("ks")}" :
            machine.IsProducing ? $"{action}   {fraction:P0}    {Loc.T("/    Zostava")} {secondsLeft:0.0} s" : Loc.T("Vyber recept sipkami vpravo / vlavo"));
        GUI.Label(new Rect(x, y+52, 328, 25), machine.IsReady ? Loc.T("[E] Vyzdvihnut") :
            machine.PowerPaused ? Loc.T("CHYBA PRUD - vyroba pozastavena") : machine.IsProducing ? Loc.T("Mozes odist, vyroba pokracuje.") :
            machine.control.mode!=ProductionMode.Manual ? FactoryAutomationPanel.Reason(machine.Status) : !machine.CanProduce() ? Loc.T("Chybaju suroviny") : (farm ? Loc.T("[E] Zacat pestovat") : Loc.T("[E] Spustit vyrobu")));
    }
}
