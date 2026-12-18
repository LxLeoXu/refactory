using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// REFACTORY v0.3 Day 8. Separate optional refinery terminal.
// Uses the EXISTING CraftingRecipe definitions and the player's Inventory.
// Does not replace or edit FactoryMachine, CraftingSystem or BaseStorageChest.
[DisallowMultipleComponent]
public sealed class RefactoryRefineryV030 : MonoBehaviour, IFactoryLoad
{
    [Header("Existing systems")]
    public CraftingSystem crafting;
    public Transform player;
    public Inventory inventory;

    [Header("Refinery recipe from CraftingSystem")]
    public string recipeId = "metal_plate_recipe";
    [Min(0.1f)] public float processingSeconds = 5f;
    [Range(1, 10)] public int maxJobs = 4;
    [Min(0.5f)] public float interactionRange = 2.5f;

    [Header("Feedback")]
    public SpriteRenderer signalLamp;
    public Color idleColor = new Color(0.22f, 0.8f, 0.95f);
    public Color workingColor = new Color(1f, 0.7f, 0.2f);
    public Color finishedColor = new Color(0.3f, 1f, 0.45f);

    private PlayerController playerController;
    private bool controllerWasEnabled;
    private bool panelOpen;
    [Header("Power")]
    [Min(0)] public float powerUnits = 20;
    public int powerPriority;
    public bool Supplied { get; set; } = true;
    [Header("Day 8")]
    public ProductionControl control = new ProductionControl();
    [System.NonSerialized] public bool gridConnected;
    public int AvailableOutput => readyOutput;
    public string OutputId => outputItemId;
    public bool Processing => processing;
    public int Queued => queuedJobs;
    [System.NonSerialized] public TierRules.State rank=new TierRules.State();
    public float Duration=>Mathf.Max(.1f,processingSeconds)/rank.Speed;
    public float SecondsLeft => remainingSeconds;
    public ProductionStatus Status
    {
        get
        {
            if (control.mode == ProductionMode.Disabled) return ProductionStatus.Disabled;
            if (processing && readyOutput > control.outputCapacity-outputAmountPerJob) return ProductionStatus.Output;
            if (processing) return Supplied ? ProductionStatus.Running : ProductionStatus.Power;
            var state=control.Evaluate(FindRecipe(),Inbox,readyOutput,gridConnected);
            return state==ProductionStatus.Ready && !Supplied ? ProductionStatus.Power : state;
        }
    }

    public bool RequestingPower => isActiveAndEnabled && control.mode != ProductionMode.Disabled &&
        (processing ? readyOutput <= control.outputCapacity-outputAmountPerJob :
        control.mode == ProductionMode.Automatic && control.Evaluate(FindRecipe(),Inbox,readyOutput,gridConnected)==ProductionStatus.Ready);

    internal void TickProduction(float dt)
    {
        if (dt<=0) return;
        bool wants=RequestingPower;
        control.CountTime(dt,wants,Supplied);
        if (!wants || !Supplied) return;
        if (!processing)
        {
            var recipe=FindRecipe();
            if (!control.Begin(recipe,Inbox,readyOutput,gridConnected,Supplied)) return;
            outputItemId=recipe.resultItemId;
            outputAmountPerJob=recipe.resultAmount;
            StartProcessing();
        }
        remainingSeconds=Mathf.Max(0,remainingSeconds-dt);
        if (remainingSeconds>0) return;
        readyOutput+=outputAmountPerJob;
        GJGameMusic.Play(SoundCue.Complete,transform.position);
        control.Complete(outputAmountPerJob);
        if (queuedJobs>0) { queuedJobs--; StartProcessing(); }
        else processing=false;
        message=Loc.T("Refinery output ready!");
    }


    public int Priority => powerPriority;
    public float DemandUnits => powerUnits*rank.Demand;
    private bool processing;
    private int queuedJobs;
    private float remainingSeconds;
    private int readyOutput;
    private string outputItemId;
    private int outputAmountPerJob;
    private string message = "Come near the refinery and press R.";

    private void Start()
    {
        if (crafting == null) crafting = FindFirstObjectByType<CraftingSystem>();
        ResolvePlayer();
    }

    private void ResolvePlayer()
    {
        if (player == null)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");
            if (target != null) player = target.transform;
        }
        if (player == null) return;
        if (inventory == null) inventory = player.GetComponent<Inventory>();
        if (playerController == null) playerController = player.GetComponent<PlayerController>();
    }

    private bool IsNear()
    {
        if (player == null) return false;
        return ((Vector2)player.position - (Vector2)transform.position).sqrMagnitude <= interactionRange * interactionRange;
    }

    public CraftingRecipe FindRecipe()
    {
        if (crafting == null || crafting.recipes == null) return null;
        foreach (CraftingRecipe recipe in crafting.recipes)
            if (recipe != null && recipe.id == recipeId) return recipe;
        return null;
    }

    private static Dictionary<string,int> GetCosts(CraftingRecipe recipe) =>
        RecipeRules.Validate(recipe,out var costs,out _) ? costs : null;

    public readonly ConveyorInbox Inbox = new ConveyorInbox();
    public bool HasBeltOutput => readyOutput > 0 && control.AllowsOutput(outputItemId) && ItemDatabase.Find(outputItemId)!=null;
    public string TakeBeltOutput()
    {
        if (!HasBeltOutput) return null;
        readyOutput--;
        return outputItemId;
    }
    public bool ReceiveBeltItem(string id, bool commit) => control.Receive(Inbox, FindRecipe(), id, commit);

    private bool CanPay(Dictionary<string, int> costs)
    {
        if (inventory == null || costs == null) return false;
        foreach (KeyValuePair<string, int> cost in costs)
            if (inventory.GetItemCount(cost.Key) < cost.Value - Inbox.Count(cost.Key)) return false;
        return true;
    }

    // Reserve ingredients at queue time, not at delivery time.
    // Roll back any partial deductions if another system changes inventory unexpectedly.
    public bool QueueOne()
    {
        ResolvePlayer();
        CraftingRecipe recipe = FindRecipe();
        Dictionary<string, int> costs = GetCosts(recipe);
        if (recipe == null || costs == null)
        {
            message = "Missing refinery recipe. Check CraftingSystem / recipes.json.";
            return false;
        }
        if (!string.IsNullOrEmpty(outputItemId) && outputItemId != recipe.resultItemId &&
            (processing || queuedJobs > 0 || readyOutput > 0))
        {
            message = Loc.T("Collect the previous output before changing recipes.");
            return false;
        }
        if (control.mode!=ProductionMode.Manual || control.automaticBatch || recipe.resultAmount>control.outputCapacity)
        {
            message=Loc.T("Manual queue unavailable.");
            return false;
        }
        if ((processing ? 1 : 0) + queuedJobs >= maxJobs)
        {
            message = Loc.T("Queue is full.");
            return false;
        }
        if (!CanPay(costs))
        {
            message = Loc.T("Not enough resources.");
            return false;
        }

        if (!Inbox.Pay(inventory, costs)) return false;

        outputItemId = recipe.resultItemId;
        outputAmountPerJob = recipe.resultAmount;
        if (!processing) StartProcessing();
        else queuedJobs++;
        message = Loc.T("Resources reserved; production queued.");
        return true;
    }

    private void StartProcessing()
    {
        processing = true;
        remainingSeconds = Duration;
    }

    public int QueueSeveral(int count)
    {
        int added = 0;
        for (int i = 0; i < Mathf.Clamp(count, 1, 10); i++)
        {
            if (!QueueOne()) break;
            added++;
        }
        return added;
    }

    public void CollectOutput()
    {
        ResolvePlayer();
        if (inventory == null || readyOutput <= 0 || string.IsNullOrEmpty(outputItemId))
        {
            message = Loc.T("No finished output to collect.");
            return;
        }
        int taken = inventory.TryAddItem(outputItemId, readyOutput);
        readyOutput -= taken;
        message = taken == 0 ? Loc.T("Inventory full. Output retained.") : Loc.T("Collected ") + ItemDatabase.DisplayName(outputItemId) + " x" + taken + ".";
    }

    readonly StatusStrip strip=new StatusStrip();
    private void Update()
    {
        TickProduction(Time.deltaTime);
        strip.Draw(transform,IndustrialTrim.Tint(Status,readyOutput>0),processing?1-SecondsLeft/Duration:readyOutput>0?1:.18f,Status==ProductionStatus.Running);

        if (signalLamp != null)
        {
            Color color = IndustrialTrim.Tint(Status,readyOutput>0);
            color.a = 0.75f + 0.25f * (PolishOptions.Reduced?1:Mathf.PingPong(Time.time,1f));
            signalLamp.color = color;
        }

        if (Time.timeScale <= 0f)
        {
            if (panelOpen) SetPanel(false);
            return;
        }
        if (player == null) ResolvePlayer();
        if (panelOpen && !IsNear()) SetPanel(false);
        Keyboard kb = Keyboard.current;
        if (RefactoryUILayout.CanDraw(this) && !ConveyorSystem.HandlesInput && kb != null && IsNear() && kb.rKey.wasPressedThisFrame)
            SetPanel(!panelOpen);
    }

    private void SetPanel(bool value)
    {
        if (panelOpen == value) return;
        panelOpen = value;
        if (value)
        {
            if (playerController != null)
            {
                controllerWasEnabled = playerController.enabled;
                if (controllerWasEnabled) playerController.enabled = false;
            }
            if (player != null)
            {
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            if (controllerWasEnabled && playerController != null)
            {
                PlayerStats stats = player != null ? player.GetComponent<PlayerStats>() : null;
                if (stats == null || !stats.IsDead) playerController.enabled = true;
            }
            controllerWasEnabled = false;
        }
    }

    private void OnDisable()
    {
        if (panelOpen) SetPanel(false);
    }

    private void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this) || ConveyorSystem.HandlesInput || player == null || !IsNear()) return;
        if (!panelOpen)
        {
            GUI.Box(new Rect(12f, Screen.height - 86f, 275f, 34f), Loc.T("[R] REFINERY   [P] ") + Loc.T(control.mode.ToString()));
            return;
        }

        float w = Mathf.Min(510f, Screen.width - 24f);
        float h = Mathf.Min(400f, Screen.height - 24f);
        if (w < 250f || h < 240f) return;
        Rect area = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(area, GUIContent.none);
        GUILayout.BeginArea(new Rect(area.x + 14f, area.y + 12f, area.width - 28f, area.height - 22f));
        try
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("REFACTORY  /  REFINERY"));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Loc.T("CLOSE [R]"), GUILayout.Width(110f))) SetPanel(false);
            GUILayout.EndHorizontal();
            GUILayout.Space(10f);

            CraftingRecipe recipe = FindRecipe();
            Dictionary<string, int> costs = GetCosts(recipe);
            if (recipe == null || costs == null || inventory == null)
            {
                GUILayout.Label("CraftingSystem, recipe or Inventory missing. See Console / Inspector.");
                return;
            }
            GUILayout.Label(Loc.T("PROCESS: ") + (string.IsNullOrEmpty(recipe.name) ? recipe.id : Loc.T(recipe.name)));
            foreach (KeyValuePair<string, int> cost in costs)
                GUILayout.Label(ItemDatabase.DisplayName(cost.Key) + ": " + inventory.GetItemCount(cost.Key) + Loc.T(" + belt ") + Inbox.Count(cost.Key) + " / " + cost.Value);
            GUILayout.Space(8f);
            GUILayout.Label(Loc.T("OUTPUT: ") + ItemDatabase.DisplayName(recipe.resultItemId) + " x" + recipe.resultAmount);
            GUILayout.Label(Loc.T("Active: ") + (processing ? Loc.T("YES") : Loc.T("NO")) +
                Loc.T("   |   Waiting: ") + queuedJobs + Loc.T("   |   Ready: ") + readyOutput);
            if (processing)
            {
                float total = Duration;
                GUILayout.Label((Supplied ? Loc.T("Processing: ") : Loc.T("NO POWER - paused: ")) + Mathf.CeilToInt(remainingSeconds) + " s");
                Rect progress = GUILayoutUtility.GetRect(16f, 18f, GUILayout.ExpandWidth(true));
                GUI.Box(progress, string.Empty);
                GUI.Box(new Rect(progress.x, progress.y, progress.width * Mathf.Clamp01(1f - remainingSeconds / total), progress.height), string.Empty);
            }
            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            bool canQueue = control.mode==ProductionMode.Manual && !control.automaticBatch && CanPay(costs) && (processing ? 1 : 0) + queuedJobs < maxJobs;
            GUI.enabled = canQueue;
            if (GUILayout.Button(Loc.T("PROCESS x1"), GUILayout.Height(35f))) QueueOne();
            if (GUILayout.Button(Loc.T("QUEUE UP TO 3"), GUILayout.Height(35f))) QueueSeveral(3);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUI.enabled = readyOutput > 0;
            if (GUILayout.Button(Loc.T("COLLECT OUTPUT"), GUILayout.Height(36f))) CollectOutput();
            GUI.enabled = true;
            GUILayout.Space(10f);
            GUILayout.Label(Loc.T(message));
        }
        finally
        {
            GUI.enabled = true;
            GUILayout.EndArea();
        }
    }
}
