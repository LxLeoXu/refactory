using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class FactoryMachine : MonoBehaviour, IFactoryLoad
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
    [Header("Day 8")]
    public ProductionControl control = new ProductionControl();
    [System.NonSerialized] public bool gridConnected;
    private int batchAmount;
    public int AvailableOutput => outputAmount;
    public string OutputId => outputItemId;
    public bool CanExtract => outputAmount > 0 && control.AllowsOutput(outputItemId);
    [System.NonSerialized] public TierRules.State rank=new TierRules.State();
    public float Duration=>Mathf.Max(.1f,productionTime)/rank.Speed;
    public float SecondsLeft => timer;
    public TimedRecipeStation Station => station;
    public bool SupportsAutomation => station != null ? station.AutomationAllowed :
        recipeId == "metal_plate_recipe" || recipeId == "weapon_part_recipe" || recipeId == "armor_plate_recipe";
    public ProductionStatus Status
    {
        get
        {
            if (control.mode == ProductionMode.Disabled) return ProductionStatus.Disabled;
            if (isProducing) return Supplied ? ProductionStatus.Running : ProductionStatus.Power;
            if (control.mode == ProductionMode.Manual) return ProductionStatus.Manual;
            var state=control.Evaluate(GetRecipe(), Inbox, outputAmount, gridConnected && SupportsAutomation);
            return state==ProductionStatus.Ready && !Supplied ? ProductionStatus.Power : state;
        }
    }

    void BeginBatch(CraftingRecipe recipe)
    {
        outputItemId = recipe.resultItemId;
        batchAmount = recipe.resultAmount;
        timer = Duration;
        isProducing = true;
        isReady = false;
    }

    internal void TickProduction(float dt)
    {
        if (dt<=0) return;
        bool wants = RequestingPower;
        control.CountTime(dt,wants,Supplied);
        if (!wants || !Supplied) return;
        if (!isProducing)
        {
            var recipe=GetRecipe();
            if (!control.Begin(recipe, Inbox, outputAmount, gridConnected && SupportsAutomation, Supplied)) return;
            BeginBatch(recipe);
        }
        timer = Mathf.Max(0,timer-dt);
        if (timer>0) return;
        isProducing=false;
        isReady=true;
        outputAmount+=batchAmount;
        GJGameMusic.Play(SoundCue.Complete,transform.position);
        if (!control.automaticBatch) GameplayFeedback.Show(Loc.T(machineName) + Loc.T(": vyroba hotova"));
        control.Complete(batchAmount);
        batchAmount=0;
    }



    TimedRecipeStation station;

    [Header("Power - larger priority runs first")]
    public int powerPriority;
    [Tooltip("Negative uses the default for this recipe or station.")]
    public float powerOverride = -1;
    public int Priority => powerPriority;
    public bool Supplied { get; set; } = true; // Legacy scenes without a grid.
    public bool RequestingPower => isActiveAndEnabled && control.mode != ProductionMode.Disabled &&
        (isProducing || (control.mode==ProductionMode.Automatic && control.Evaluate(GetRecipe(), Inbox,
            outputAmount, gridConnected && SupportsAutomation)==ProductionStatus.Ready));
    public bool PowerPaused => isProducing && (!Supplied || control.mode==ProductionMode.Disabled);
    public float DemandUnits=>BaseDemand*rank.Demand;
    public float BaseDemand
    {
        get
        {
            if (powerOverride >= 0) return powerOverride;
            if (station != null) return station.PowerWatts;
            switch (recipeId)
            {
                case "weapon_part_recipe": return 20;
                case "weapon_upgrade_recipe": return 15;
                default: return 25; // Furnace and Armor Press
            }
        }
    }

    [System.NonSerialized] public string constructionId;
    void Awake() => station = GetComponent<TimedRecipeStation>();

    void Start()
    {
        if(!GetComponentInChildren<RefactoryMachineVisualV030>(true))gameObject.AddComponent<RefactoryMachineVisualV030>();
        if (station != null)
        {
            if (!station.ValidCatalog() || station.Find(recipeId) == null)
            {
                Debug.LogError("Invalid production recipe configuration", this);
                enabled = false;
                return;
            }
            station.Select(recipeId);
        }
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
        TickProduction(Time.deltaTime);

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

        if (station != null && !isProducing && !isReady)
        {
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame) station.Cycle(-1);
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame) station.Cycle(1);
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (outputAmount > 0)
                CollectItem();
            else if (!isProducing)
                StartProduction();
        }
    }

    public CraftingRecipe GetRecipe()
    {
        if (crafting == null)
            return null;

        if (station != null) return station.Find(recipeId);
        foreach (var r in crafting.recipes) if (r != null && r.id == recipeId) return r;
        return null;
    }

    Dictionary<string, int> GetIngredients(CraftingRecipe recipe)
    {
        return RecipeRules.Validate(recipe, out var costs, out _) ? costs : null;
    }

    public readonly ConveyorInbox Inbox = new ConveyorInbox();
    public bool ReceiveBeltItem(string id, bool commit) => control.Receive(Inbox, GetRecipe(), id, commit);
    public string TakeBeltOutput()
    {
        if (!CanExtract || ItemDatabase.Find(outputItemId)==null) return null;
        string id = outputItemId;
        if (--outputAmount == 0) { isReady=false; if (!isProducing) outputItemId=null; }
        return id;
    }

    public bool CanProduce()
    {
        if (control.mode!=ProductionMode.Manual || inventory == null || isProducing || isReady)
            return false;

        CraftingRecipe recipe = GetRecipe();
        var costs = GetIngredients(recipe);

        if (costs == null || recipe.resultAmount > control.outputCapacity)
            return false;

        foreach (var cost in costs)
        {
            if (inventory.GetItemCount(cost.Key) < cost.Value - Inbox.Count(cost.Key))
                return false;
        }

        return true;
    }

    public void StartProduction()
    {
        if (control.mode != ProductionMode.Manual) return;
        if (!CanProduce())
        {
            GameplayFeedback.Show(crafting != null ? crafting.GetBlockReason(GetRecipe(),true) ?? Loc.T("Stroj je obsadeny") : Loc.T("Chyba recept"));
            return;
        }

        CraftingRecipe recipe = GetRecipe();
        var costs = GetIngredients(recipe);

        if (!Inbox.Pay(inventory, costs)) return;

        control.automaticBatch=false;
        BeginBatch(recipe);
        Debug.Log(machineName + ": Production started!");
    }

    public void CollectItem()
    {
        if (outputAmount<=0 || inventory == null)
            return;

        int collected = inventory.TryAddItem(outputItemId, outputAmount);
        if (collected == 0) { GameplayFeedback.Show(Loc.T("Batoh je plny. Vyrobok zostava v stroji.")); return; }
        outputAmount -= collected;
        GameplayFeedback.Show(Loc.T("Prevzate: ") + ItemDatabase.DisplayName(outputItemId) + " x" + collected);
        if (outputAmount > 0) return;

        Debug.Log(
            "Collected: " + outputItemId + " x" + collected
        );

        isReady = false;
        if (!isProducing) outputItemId = null;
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

            if (SupportsAutomation && FactoryAutomationPanel.Installed)
                GUI.Box(new Rect(RefactoryUILayout.Width/2-170,365,340,30),
                    "[P] " + Loc.T(control.mode.ToString()) + "   |   " + FactoryAutomationPanel.Reason(Status) + Loc.T("   |   [F8] Statistiky"));
            if (station != null)
            {
                if (inventory != null && crafting != null) station.Draw(timer, outputAmount);
                return;
            }

            float width = Mathf.Min(320f, RefactoryUILayout.Width - 20f);
            float x = (RefactoryUILayout.Width - width) * 0.5f;
            float y = 150f;

            string text = Loc.T(machineName) + "\n\n";

            if (isReady)
            {
                text += Loc.T("Production complete!\n");
                text += ItemDatabase.DisplayName(outputItemId) + " x" + outputAmount;
                text += Loc.T("\n\n[E] Collect");
            }
            else if (isProducing)
            {
                text += PowerPaused ? Loc.T("CHYBA PRUD\n") : Loc.T("Producing...\n");
                text += Loc.T("Time remaining: ") + timer.ToString("0.0") + "s";
                text += "\n" + Mathf.RoundToInt((1f - timer / Duration) * 100f) + "%";
            }
            else
            {
                CraftingRecipe recipe = GetRecipe();

                if (recipe == null)
                {
                    text += Loc.T("Recipe not found!");
                }
                else
                {
                    text += Loc.T("Result: ") + ItemDatabase.DisplayName(recipe.resultItemId) + "\n";

                    var costs = GetIngredients(recipe);

                    if (costs != null && inventory != null)
                    {
                        foreach (var cost in costs)
                        {
                            text += ItemDatabase.DisplayName(cost.Key) + ": ";
                            text += inventory.GetItemCount(cost.Key) + Loc.T(" (pas: ") + Inbox.Count(cost.Key) + ")";
                            text += "/" + cost.Value + "\n";
                        }
                    }

                    text += CanProduce()
                        ? Loc.T("\n[E] Start Production")
                        : Loc.T("\nNot enough materials");
                }
            }

            GUI.Box(new Rect(x, y, width, 190f), text);
        }
    }
}
