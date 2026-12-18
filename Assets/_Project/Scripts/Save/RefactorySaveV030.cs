using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// Day 15: a single base checkpoint. No mid-dungeon resume or scene changes.
// Runs after the Day 14 reward observer and after normal Start methods.
[DefaultExecutionOrder(10000), DisallowMultipleComponent]
public sealed partial class RefactorySaveV030 : MonoBehaviour
{
    public RunManager runManager;
    public DungeonGenerator dungeon;
    public PlayerStats stats;
    public PlayerController playerController;
    public Inventory inventory;
    public BaseStorageChest storage;
    public RefactoryUpgradeStationV030 upgrades;
    public RefactoryDungeonRewardsV030 rewards;
    public RefactoryRefineryV030 refinery;
    public FactoryWeapons weapons;
    public FactoryPowerManager power;
    public ConveyorSystem conveyors;
    public BaseConstruction construction;
    public ResearchManager research;
    [System.NonSerialized] public OvermindRules.Progress overmindHistory=new OvermindRules.Progress();
    public MachineUpgrades machineUpgrades;
    public FactoryMachine[] machines = Array.Empty<FactoryMachine>();
    [Min(0.5f)] public float autosaveSeconds = 2f;
    public bool showSaveNotice = true;
    [SerializeField] private string status = "Waiting for Play Mode";
    [SerializeField] private string savePath;
    [SerializeField] private int writes;

    private const int Version = 3;
    
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private FieldInfo runField;
    private PropertyInfo runProperty;
    private bool ready, previousDungeon;
    private float nextWrite, noticeUntil;
    private string committed;

    [Serializable] private sealed class Stack { public string id; public int amount; }
    [Serializable] private sealed class MachineState
    {
        public string key, outputId, cropId;
        public int priority;
        public bool producing, ready;
        public int outputAmount;
        public bool configured;
        public ProductionControl control;
        public int batch;
        public string recipe;
        public float seconds;
    }
    [Serializable] private sealed class RefineryState
    {
        public bool processing;
        public int queued, ready, perJob;
        public bool configured;
        public string recipe;
        public ProductionControl control;
        public float seconds;
        public string outputId;
    }
    [Serializable] private sealed class BatteryState
    {
        public string id;
        public double energy;
        public bool online;
    }

    [Serializable] private sealed class Data
    {
        public int version;
        public int revision,prototypeMask;
        public List<Stack> inventory, storage, pending;
        public int[] levels;
        public float maxHealth, armor, speed, drain, damage;
        public int runCount, difficulty, successes, failures;
        public bool hasWeapons, hasRefinery, hasHydroponics;
        // Optional extension. The generator is never counted as a production machine.
        public bool hasPower, generatorEnabled;
        public int refineryPriority;
        public List<BatteryState> batteries;
        public bool hasConveyors;
        public ConveyorNetwork.State belts;
        public bool hasConstruction;
        public BaseConstruction.Layout layout;
        public List<MachineUpgrades.Entry> tiers;
        public bool hasResearch;
        public ResearchTree.State researchState;
        public bool hasOvermind;
        public OvermindRules.Progress overmind;
        public int equipped;
        public RefineryState refinery;
        public List<MachineState> machines;
    }
    [Serializable] private sealed class Envelope { public string payload, sha256; }

    public static string SavePath => Path.Combine(Application.persistentDataPath,
        Application.isEditor ? "refactory_v030_editor.json" : "refactory_v030.json");

    private static FieldInfo Field(object obj, string name, Type expected)
    {
        FieldInfo f = obj.GetType().GetField(name, Flags);
        if (f == null || f.FieldType != expected)
            throw new InvalidOperationException(obj.GetType().Name + "." + name + " is incompatible");
        return f;
    }
    private static T Get<T>(object obj, string name) => (T)Field(obj, name, typeof(T)).GetValue(obj);
    private static void Put<T>(object obj, string name, T value) => Field(obj, name, typeof(T)).SetValue(obj, value);
    private static string Key(Transform t)
    {
        string key = t.name;
        while (t.parent != null) { t = t.parent; key = t.name + "/" + key; }
        return key;
    }
    public static string MachineKey(FactoryMachine m) =>
        !string.IsNullOrEmpty(m.constructionId) ? m.constructionId :
        m.GetComponent<FoodProcessor>() != null ? FoodProcessor.SaveId : Key(m.transform);

    private int LayoutVersion() => Array.Exists(machines, m => m.GetComponent<FoodProcessor>() != null)
        ? Version : HasHydroponics() ? 2 : 1;
    private bool HasHydroponics() => Array.Exists(machines, m => m.GetComponent<HydroponicStation>() != null);

    private static void Need(bool condition, string message)
    { if (!condition) throw new InvalidDataException(message); }

    private static void NeedReference(UnityEngine.Object actual, UnityEngine.Object expected, string field)
    {
        Need(actual == expected, field + " is " + (actual == null ? "unassigned" : "assigned to " + actual.name) +
            "; expected " + (expected == null ? "None" : expected.name) + ". Run Day 15 Install or correct this field in Inspector");
    }

    // Called in the editor as well as at runtime. Never modifies the scene.
    public bool CheckSetup(out string error)
    {
        try
        {
            Need(runManager != null && dungeon != null && stats != null && playerController != null && inventory != null &&
                storage != null && upgrades != null && rewards != null, "Missing core scene references (Day 5, 11 or 14)");
            Need(stats.gameObject == inventory.gameObject && stats.gameObject == playerController.gameObject,
                "Player references point to different objects");
            NeedReference(runManager.inventory, inventory, "RunManager.Inventory");
            NeedReference(runManager.playerStats, stats, "RunManager.Player Stats");
            NeedReference(runManager.dungeon, dungeon, "RunManager.Dungeon");
            NeedReference(upgrades.inventory, inventory, "Upgrade Station.Inventory");
            NeedReference(upgrades.stats, stats, "Upgrade Station.Stats");
            NeedReference(upgrades.controller, playerController, "Upgrade Station.Controller");
            NeedReference(rewards.inventory, inventory, "Day 14 Rewards.Inventory");
            NeedReference(rewards.playerStats, stats, "Day 14 Rewards.Player Stats");
            NeedReference(rewards.runManager, runManager, "Day 14 Rewards.Run Manager");
            NeedReference(rewards.dungeon, dungeon, "Day 14 Rewards.Dungeon");
            Need(storage.inventory == null || storage.inventory == inventory, "Storage points to a different inventory");
            Need(refinery == null || refinery.inventory == null || refinery.inventory == inventory, "Refinery points to a different inventory");
            Need(weapons == null || weapons.gameObject == stats.gameObject, "Weapons must be on the player");
            Need(!transform.IsChildOf(dungeon.transform) && !storage.transform.IsChildOf(dungeon.transform) &&
                !upgrades.transform.IsChildOf(dungeon.transform) && !rewards.transform.IsChildOf(dungeon.transform) &&
                (refinery == null || !refinery.transform.IsChildOf(dungeon.transform)), "Save participants must be outside Dungeon");
            Need(RefactoryDungeonRewardsV030.TryFindRunState(runManager.GetType(), out runField, out runProperty), "Unknown RunManager state");
            Field(upgrades, "levels", typeof(int[]));
            Field(dungeon, "generatedRunCount", typeof(int));
            Need(dungeon.GetType().GetProperty("CurrentDungeonLevel", Flags)?.GetSetMethod(true) != null, "Unknown dungeon difficulty setter");
            Field(rewards, "pending", typeof(Dictionary<string, int>));
            foreach (string f in new[] { "successfulRuns", "failedRuns", "pendingScrap", "pendingCrystal" }) Field(rewards, f, typeof(int));
            Need(power == null || (power.checkpoint == this && power.generator != null &&
                power.generator.grid == power), "Incomplete power system");
            Need(conveyors == null || (power != null && conveyors.checkpoint == this &&
                conveyors.baseRoom != null && conveyors.worldCamera != null), "Incomplete conveyor system");
            Need(power == null || power.ValidStorage(), "Check battery identifiers and grid references");
            Need(research == null || (research.isActiveAndEnabled && research.save==this && construction!=null), "Invalid research registration");
            Need(construction == null || (construction.enabled && construction.save == this), "Invalid construction registration");
            Need(machines != null, "Missing machine array");
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var m in machines)
            {
                Need(m != null && !m.transform.IsChildOf(dungeon.transform) && keys.Add(MachineKey(m)), "Missing, duplicate or dungeon machine");
                Need(m.inventory == null || m.inventory == inventory, "Machine points to a different inventory");
                var station = m.GetComponent<TimedRecipeStation>();
                if (station != null)
                    Need(station.ValidCatalog() && station.Find(m.recipeId) != null, "Invalid production station");
                Field(m, "isProducing", typeof(bool)); Field(m, "isReady", typeof(bool));
                Field(m, "timer", typeof(float)); Field(m, "outputItemId", typeof(string)); Field(m, "outputAmount", typeof(int));
            }
            if (refinery != null)
            {
                Field(refinery, "processing", typeof(bool)); Field(refinery, "remainingSeconds", typeof(float));
                Field(refinery, "outputItemId", typeof(string));
                foreach (string f in new[] { "queuedJobs", "readyOutput", "outputAmountPerJob" }) Field(refinery, f, typeof(int));
            }
            error = null; return true;
        }
        catch (Exception ex) { error = ex.Message; return false; }
    }

    private bool InDungeon() => runProperty != null ? (bool)runProperty.GetValue(runManager) : (bool)runField.GetValue(runManager);
    private bool AtBase() => runManager != null && runManager.isActiveAndEnabled && stats != null && !stats.IsDead && !InDungeon();
    private static float RoundedSeconds(float value) => Mathf.Ceil(Mathf.Max(0f, value));
    private Data Capture()
    {
        var d = new Data {
            revision=1,
            tiers=machineUpgrades?machineUpgrades.Capture():null,
            hasResearch=research!=null,researchState=research!=null?research.Capture():null,
            hasOvermind=true,overmind=overmindHistory.Copy(),
            hasConstruction=construction!=null, layout=construction!=null ? construction.Capture() : null,
            inventory = new List<Stack>(), storage = new List<Stack>(), pending = new List<Stack>(),
            levels = (int[])Get<int[]>(upgrades, "levels").Clone(),
            maxHealth = stats.maxHealth, armor = stats.armorReduction, speed = playerController.moveSpeed,
            drain = stats.hungerDrainPerSecond, damage = playerController.projectileDamage,
            runCount = Get<int>(dungeon, "generatedRunCount"), difficulty = dungeon.CurrentDungeonLevel,
            successes = Get<int>(rewards, "successfulRuns"), failures = Get<int>(rewards, "failedRuns"),
            hasWeapons = weapons != null, equipped = weapons != null ? (int)weapons.equipped : 0,
            hasPower = power != null, generatorEnabled = power != null && power.generator.generating,
            refineryPriority = refinery != null ? refinery.powerPriority : 0,
            hasRefinery = refinery != null, machines = new List<MachineState>()
        };
        for(int index=1;index<=3;index++)
            if(FactoryPrototypeResearch.IsUnlocked((FactoryWeapons.WeaponType)index))d.prototypeMask|=1<<(index-1);
        Need(inventory.items.TrueForAll(i=>i!=null && i.amount>0) && storage.storedItems.TrueForAll(i=>i!=null && i.amount>0),"Invalid live stack");
        foreach (var i in inventory.items) if (i != null && i.amount > 0) d.inventory.Add(new Stack { id = i.itemId, amount = i.amount });
        foreach (var i in storage.storedItems) if (i != null && i.amount > 0) d.storage.Add(new Stack { id = i.itemId, amount = i.amount });
        var pending = Get<Dictionary<string, int>>(rewards, "pending");
        foreach (var p in pending) d.pending.Add(new Stack { id = p.Key, amount = p.Value });
        d.pending.Sort((a,b) => string.CompareOrdinal(a.id,b.id));
        foreach (var m in machines)
        {
            bool producing = Get<bool>(m, "isProducing"), isReady = Get<bool>(m, "isReady");
            d.machines.Add(new MachineState { key = MachineKey(m), priority = m.powerPriority,
                cropId = m.GetComponent<TimedRecipeStation>() != null ? m.recipeId : "",
                configured=true, control=m.control.Snapshot(), recipe=m.recipeId,
                batch=producing ? Get<int>(m,"batchAmount") : 0,
                producing = producing, ready = isReady,
                seconds = producing ? Get<float>(m, "timer") : 0f,
                outputId = producing || isReady ? Get<string>(m, "outputItemId") : "",
                outputAmount = producing || isReady ? Get<int>(m, "outputAmount") : 0 });
        }
        if (conveyors != null) { d.hasConveyors=true; d.belts=conveyors.Capture(); }
        CaptureStorage(d);
        d.version = LayoutVersion();
        d.hasHydroponics = HasHydroponics();
        d.machines.Sort((a,b) => string.CompareOrdinal(a.key,b.key));
        if (refinery != null)
            d.refinery = new RefineryState { processing = Get<bool>(refinery, "processing"),
                queued = Get<int>(refinery, "queuedJobs"), ready = Get<int>(refinery, "readyOutput"),
                perJob = Get<int>(refinery, "outputAmountPerJob"), outputId = Get<string>(refinery, "outputItemId"),
                configured=true, control=refinery.control.Snapshot(), recipe=refinery.recipeId,
                seconds = Get<float>(refinery, "remainingSeconds") };
        Validate(d);
        return d;
    }
    private static bool ValidFloat(float f, float min, float max) => !float.IsNaN(f) && !float.IsInfinity(f) && f >= min && f <= max;
    static void CheckStacks(List<Stack> list,bool unique)
    {
        Need(list!=null && list.Count<=100000,"Invalid stack list");
        ValidateAmounts(list.ConvertAll(i=>(i?.id,i?.amount??0)),unique);
    }
    static void SplitLegacy(Data d)
    {
        CheckStacks(d.inventory,false);
        var split=new List<Stack>();
        foreach(var item in d.inventory)
        {
            int limit=ItemDatabase.StackLimit(item.id);
            for(int left=item.amount;left>0;)
            {
                Need(split.Count<100000,"Too many migrated stacks");
                int n=Math.Min(limit,left);
                split.Add(new Stack{id=item.id,amount=n});
                left-=n;
            }
        }
        d.inventory=split;
    }
    private void Migrate(Data d)
    {
        if (d == null || d.machines == null) return;
        if(d.revision==0)SplitLegacy(d);
        if(d.version>LayoutVersion())throw new NotSupportedException("Missing production station for layout "+d.version);
        Need(d.version >= 1 && d.version <= LayoutVersion(), "Unsupported checkpoint layout");
        // v1 predates farming, v2 always had hydroponics. A v3 base can install either station first.
        bool hadFarm = d.version == 2 || (d.version == Version && d.hasHydroponics);
        Need(!hadFarm || HasHydroponics(), "Missing saved hydroponics station");
        foreach (var m in machines)
        {
            if(construction && !Array.Exists(construction.starters,t=>t.obj==m.gameObject))continue;
            if ((!hadFarm && m.GetComponent<HydroponicStation>() != null) ||
                (d.version < Version && m.GetComponent<FoodProcessor>() != null))
                d.machines.Add(new MachineState { key = MachineKey(m), priority = m.powerPriority, cropId = m.recipeId });
        }
        d.hasHydroponics = HasHydroponics();
        d.version = LayoutVersion();
    }

    private void CaptureStorage(Data d)
    {
        if (power == null || power.batteries.Length == 0) return;
        d.batteries = new List<BatteryState>();
        foreach (var b in power.batteries)
            d.batteries.Add(new BatteryState { id = b.batteryId, energy = b.ExactEnergy, online = b.online });
        d.batteries.Sort((a,b) => string.CompareOrdinal(a.id,b.id));
    }

    private void RestoreStorage(Data d)
    {
        if(d.batteries==null || d.batteries.Count==0){if(power)foreach(var b in power.batteries)b.Restore(0,b.online);return;}
        foreach (var state in d.batteries)
        {
            var cell = Array.Find(power.batteries, b => b.batteryId == state.id);
            cell.Restore(state.energy, state.online);
        }
    }

    private void Validate(Data d)
    {
        Need(d != null && d.version == LayoutVersion() && d.hasHydroponics == HasHydroponics(), "Unsupported save layout");
        Need(!d.hasResearch || (research && d.hasConstruction && d.hasPower), "Install the research system before loading");
        if(d.hasOvermind){Need(d.overmind!=null,"Missing Overmind history");d.overmind.Validate();}
        var draft=Project(d);
        Need(!d.hasPower || power!=null,"Missing power system");
        CheckStacks(d.inventory,false);CheckStacks(d.storage,false);CheckStacks(d.pending,true);
        foreach(var stack in d.inventory)Need(stack.amount<=ItemDatabase.StackLimit(stack.id),"Invalid stack size for "+stack.id);
        Need(d.levels != null && d.levels.Length == 4, "Invalid upgrade levels");
        foreach (int l in d.levels) Need(l >= 0 && l <= 100, "Invalid upgrade level");
        Need(ValidFloat(d.maxHealth, 0.01f, 100000f) && ValidFloat(d.armor, 0f, 1f) &&
            ValidFloat(d.speed, 0f, 10000f) && ValidFloat(d.drain, 0f, 10000f) && ValidFloat(d.damage, 0f, 100000f), "Invalid player stats");
        Need(d.runCount >= 0 && d.runCount < int.MaxValue && d.difficulty >= 0 && d.successes >= 0 && d.failures >= 0, "Invalid expedition progress");
        Need(d.hasWeapons == (weapons != null) && d.hasRefinery == (refinery != null), "Save has different weapon/refinery setup");
        Need(!d.hasWeapons || Enum.IsDefined(typeof(FactoryWeapons.WeaponType), d.equipped), "Invalid equipped weapon");
        Need(d.machines!=null && d.machines.Count==draft.machines.Count,"Factory roster mismatch");
        var seen=new HashSet<string>();
        foreach(var m in d.machines)
        {
            Need(m!=null && !string.IsNullOrEmpty(m.key) && seen.Add(m.key) && draft.machines.ContainsKey(m.key),"Unknown or duplicate machine "+m?.key);
            var machine=draft.machines[m.key];
            var station=machine.GetComponent<TimedRecipeStation>();
            Need(!(m.producing && m.ready) && ValidFloat(m.seconds,0,1000000) && (!m.producing || m.seconds>0) && m.outputAmount>=0 && m.batch>=0 &&
                (m.producing || m.ready || m.outputAmount==0) && (!m.ready || m.outputAmount>0) &&
                (!m.producing || (m.configured?m.batch>0:m.outputAmount>0)) &&
                (!m.configured || m.producing || m.batch==0),"Invalid batch "+m.key);
            if(m.configured)
            {
                Need(m.control!=null && m.control.Valid() && (!m.control.automaticBatch || m.producing) &&
                    (m.control.mode!=ProductionMode.Automatic || (station?station.AutomationAllowed:machine.SupportsAutomation)) &&
                    (station?m.recipe==m.cropId:machine.recipeId==m.recipe),"Invalid automation or recipe "+m.key);
                Need((long)m.batch+m.outputAmount<=int.MaxValue,"Invalid output quantity "+m.key);
            }
            if(station)Need(station.Find(m.cropId)!=null,"Unknown crop "+m.cropId);
            if(m.ready || m.producing)
            {
                CraftingRecipe recipe=station?station.Find(m.cropId):Recipe(machine.crafting,machine.recipeId);
                Need(recipe!=null && recipe.resultItemId==m.outputId && ItemDatabase.Find(m.outputId)!=null &&
                    (!m.producing || (m.configured?m.batch:m.outputAmount)==recipe.resultAmount),"Unknown or changed product "+m.key);
            }
        }
        if(d.hasRefinery)
        {
            var r=d.refinery;
            Need(r!=null && (!r.configured || (r.control!=null && r.control.Valid() &&
                r.recipe==refinery.recipeId && (!r.control.automaticBatch || (r.processing && r.queued==0)))),"Invalid refinery automation");
            Need(r.queued>=0 && r.ready>=0 && (!r.processing || r.seconds>0) && r.perJob>=0 && ValidFloat(r.seconds,0,1000000) && (r.processing || r.queued==0),"Invalid refinery progress");
            if(r.processing || r.ready>0)
            {
                var recipe=Recipe(refinery.crafting,refinery.recipeId);
                Need(recipe!=null && recipe.resultItemId==r.outputId && ItemDatabase.Find(r.outputId)!=null &&
                    r.perJob==recipe.resultAmount && (long)r.queued*r.perJob+r.ready+(r.processing?r.perJob:0)<=int.MaxValue,"Invalid refinery product");
            }
        }
        CheckNetwork(d,draft);
    }

    private void Apply(Data d)
    {
        if(machineUpgrades)machineUpgrades.Read(d.tiers,d.hasResearch?d.researchState:null,d.hasConveyors?d.belts:null,true);
        // Restore exact stacks, not AddItem (which can merge/reject saved stacks).
        inventory.items.Clear();
        foreach (var s in d.inventory) inventory.items.Add(new Inventory.InventoryItem { itemId = s.id, amount = s.amount });
        storage.storedItems.Clear();
        foreach (var s in d.storage) storage.storedItems.Add(new BaseStorageChest.StoredStack { itemId = s.id, amount = s.amount });
        Array.Copy(d.levels, Get<int[]>(upgrades, "levels"), 4);
        stats.maxHealth = d.maxHealth; stats.armorReduction = d.armor;
        playerController.moveSpeed = d.speed; stats.hungerDrainPerSecond = d.drain; playerController.projectileDamage = d.damage;
        Put(dungeon, "generatedRunCount", d.runCount);
        dungeon.GetType().GetProperty("CurrentDungeonLevel", Flags).GetSetMethod(true).Invoke(dungeon, new object[] { d.difficulty });
        Put(rewards, "successfulRuns", d.successes); Put(rewards, "failedRuns", d.failures);
        var pending = Get<Dictionary<string, int>>(rewards, "pending"); pending.Clear();
        foreach (var s in d.pending) pending.Add(s.id, s.amount);
        pending.TryGetValue(rewards.scrapId, out int scrap); pending.TryGetValue(rewards.crystalId, out int crystal);
        Put(rewards, "pendingScrap", scrap); Put(rewards, "pendingCrystal", crystal);
        foreach (var m in machines)
        {
            var s = d.machines.Find(x => x.key == MachineKey(m));
            if (d.hasPower) m.powerPriority = s.priority;
            var station = m.GetComponent<TimedRecipeStation>();
            if (station != null)
            {
                Put(m, "isProducing", false);
                Put(m, "isReady", false);
                m.control.recipeLocked=false;
                station.Select(s.cropId);
            }
            Put(m, "isProducing", s.producing); Put(m, "isReady", s.ready); Put(m, "timer", s.seconds);
            // Older checkpoints stored the pending batch in outputAmount, never alongside finished items.
            Put(m, "outputItemId", s.outputId);
            Put(m, "batchAmount", s.producing ? (s.configured ? s.batch : s.outputAmount) : 0);
            Put(m, "outputAmount", s.producing && !s.configured ? 0 : s.outputAmount);
            if (s.configured) m.control=s.control.Snapshot();
            if(m.rank.stats!=null){m.control.inputCapacity=m.rank.stats.input;m.control.outputCapacity=m.rank.stats.output;}
        }
        if (refinery != null)
        {
            var r = d.refinery;
            if (r.configured) refinery.control=r.control.Snapshot();
            if(refinery.rank.stats!=null){refinery.control.inputCapacity=refinery.rank.stats.input;refinery.control.outputCapacity=refinery.rank.stats.output;}
            Put(refinery, "processing", r.processing); Put(refinery, "queuedJobs", r.queued); Put(refinery, "readyOutput", r.ready);
            Put(refinery, "outputAmountPerJob", r.perJob); Put(refinery, "outputItemId", r.outputId); Put(refinery, "remainingSeconds", r.seconds);
        }
        if(d.hasPower)
        {
            power.generator.generating=d.generatorEnabled;
            if(refinery)refinery.powerPriority=d.refineryPriority;
        }
        RestoreStorage(d);
        if(conveyors){conveyors.RefreshPorts();conveyors.Restore(d.hasConveyors?d.belts:null);}
        if(research)research.Restore(d.hasResearch?d.researchState:null,d.successes);
        overmindHistory=d.hasOvermind?d.overmind.Copy():new OvermindRules.Progress();
        if(weapons && !weapons.Equip((FactoryWeapons.WeaponType)d.equipped))
        {
            weapons.Equip(FactoryWeapons.WeaponType.Starter);
            Debug.LogWarning("Saved equipment unavailable in inventory. Items retained and starter equipped.",this);
        }
        stats.RespawnInBase(); // Full HP/hunger at the existing base spawn; no teleport here.
    }
    private void RefreshInventory()
    {
        // Existing Inventory declares a field-like Action event. Notify HUD once, after restore.
        var changed = inventory.GetType().GetField("OnInventoryChanged", Flags);
        if (changed != null && changed.GetValue(inventory) is Action notify)
        {
            try { notify(); } catch (Exception ex) { Debug.LogWarning("Day 15: Inventory HUD refresh: " + ex.Message, this); }
        }
    }
}
