using System;
using System.Collections.Generic;
using UnityEngine;

public interface IFactoryPowerSource { float GeneratedPower { get; } }
public interface IFactoryBattery { float StoredEnergy { get; } }
public interface IFactoryPowerModifier { float AdjustDemand(string id, float units); }

// Also usable by future transport or automatic production components.
public interface IFactoryLoad
{
    bool RequestingPower { get; }
    float DemandUnits { get; }
    int Priority { get; }
    bool Supplied { get; set; }
}

[DefaultExecutionOrder(-500), DisallowMultipleComponent]
public sealed class FactoryPowerManager : MonoBehaviour
{
    public RefactorySaveV030 checkpoint;
    public BasicGenerator generator;
    public float Generation { get; private set; }
    public float Demand { get; private set; }
    public float Consumption { get; private set; }
    public BasicBattery[] batteries = Array.Empty<BasicBattery>();
    double[] stepEnergy = Array.Empty<double>();
    double stepBudget, stepSeconds;
    public float TotalCapacity { get; private set; }
    public float TotalStored { get; private set; }
    public float StorageRate { get; private set; }
    public float Shortfall { get; private set; }
    public float Available => Mathf.Max(0, Generation - Consumption - StorageRate);

    public bool ValidStorage()
    {
        if (batteries == null) return false;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var b in batteries)
            if (b == null || b.grid != this || b.tier == null || string.IsNullOrWhiteSpace(b.batteryId) ||
                !ids.Add(b.batteryId)) return false;
        return true;
    }

    public BasicBattery NearbyBattery()
    {
        BasicBattery best = null;
        float distance = float.PositiveInfinity;
        foreach (var b in batteries)
        {
            if (b == null || !b.InRange()) continue;
            float d = (b.transform.position - checkpoint.stats.transform.position).sqrMagnitude;
            if (d < distance) { best = b; distance = d; }
        }
        return best;
    }

    void OrderStorage()
    {
        Array.Sort(batteries, (a,b) => string.CompareOrdinal(a.batteryId, b.batteryId));
    }


    public int Connected => connections.Count;
    public int Waiting { get; private set; }
    public bool Shortage => Waiting > 0;

    sealed class Connection
    {
        public string id;
        public IFactoryLoad load;
    }
    readonly List<Connection> connections = new List<Connection>();

    public BasicGenerator[] extraGenerators = Array.Empty<BasicGenerator>();
    public BasicGenerator NearbyGenerator()
    {
        var best = generator;
        float range = float.MaxValue;
        void Consider(BasicGenerator g)
        {
            if (!g || !g.InRange()) return;
            float d = (g.transform.position-checkpoint.stats.transform.position).sqrMagnitude;
            if (d < range) { range=d; best=g; }
        }
        Consider(generator);
        foreach (var g in extraGenerators) Consider(g);
        return best;
    }

    void Awake() => RefreshRoster();
    public void RefreshRoster()
    {
        connections.Clear();
        if (!ValidStorage())
        {
            Debug.LogError("Duplicate or missing battery IDs or references.", this);
            batteries = Array.Empty<BasicBattery>();
        }
        OrderStorage();
        if (checkpoint == null || checkpoint.machines == null) return;
        // The checkpoint is the authoritative roster, including stations installed later.
        foreach (var m in checkpoint.machines)
            if (m != null) Connect(RefactorySaveV030.MachineKey(m), m);
        if (checkpoint.conveyors != null) Connect("conveyors", checkpoint.conveyors);
        if (checkpoint.refinery != null) Connect("refinery", checkpoint.refinery);
        if (checkpoint.upgrades != null) checkpoint.upgrades.grid = this;
        if (checkpoint.research && checkpoint.research.Lab)
            Connect(checkpoint.research.Lab.Id,checkpoint.research.Lab);
    }

    void Connect(string id, IFactoryLoad load)
    {
        load.Supplied = false;
        if (load is FactoryMachine machine) machine.gridConnected=true;
        if (load is RefactoryRefineryV030 refinery) refinery.gridConnected=true;
        connections.Add(new Connection { id = id, load = load });
    }

    static int Compare(Connection a, Connection b)
    {
        int order = b.load.Priority.CompareTo(a.load.Priority);
        return order != 0 ? order : string.CompareOrdinal(a.id, b.id);
    }

    // One allocation snapshot before any production timer advances this frame.
    void Update()
    {
        if (Time.timeScale <= 0 || Time.deltaTime <= 0) return;
        float total = generator != null ? generator.GeneratedPower : 0;
        foreach (var g in extraGenerators) if (g) total += g.GeneratedPower;
        Allocate(total, Time.deltaTime);
    }

    // Preview the next allocation without transferring a second frame of EU.
    public void PreviewAllocation()
    {
        float total=generator?generator.GeneratedPower:0;
        foreach(var g in extraGenerators)if(g)total+=g.GeneratedPower;
        Allocate(total,Math.Max(.000001,Time.deltaTime),true);
    }

    void Allocate(float generation, double seconds,bool preview=false)
    {
        Generation = Mathf.Max(0, generation);
        Demand = Consumption = 0;
        Waiting = 0;
        double budget = Generation;
        foreach (var b in batteries) budget += b.OutputLimit(seconds);
        connections.Sort(Compare);
        foreach (var entry in connections)
        {
            var load = entry.load;
            load.Supplied = false;
            if (!load.RequestingPower) continue;
            float cost = Mathf.Max(0, load.DemandUnits);
            Demand += cost;
            if (Consumption + cost > budget) { Waiting++; continue; }
            Consumption += cost;
            load.Supplied = true;
        }

        if(preview)
        {
            TotalCapacity=TotalStored=0;
            foreach(var b in batteries){TotalCapacity+=b.Capacity;TotalStored+=b.StoredEnergy;}
            Shortfall=(float)Math.Max(0,Demand-budget);
            stepSeconds=0;
            return;
        }
        // Do not drain a battery for a job that cannot run. A partially funded
        // request leaves the original machine timer and reserved inputs intact.
        stepSeconds = seconds;
        stepBudget = budget;
        if (stepEnergy.Length != batteries.Length) stepEnergy = new double[batteries.Length];
        for (int i = 0; i < batteries.Length; i++) stepEnergy[i] = batteries[i].ExactEnergy;
        BalanceStorage();
    }

    // An instant purchase can arrive after Update. Recompute the same step from
    // its initial EU balance so that charging never takes priority over demand.
    bool ReserveInstant(float cost)
    {
        if (Time.timeScale <= 0 || stepSeconds <= 0 || Consumption + cost > stepBudget) return false;
        Demand += cost;
        Consumption += cost;
        for (int i = 0; i < batteries.Length; i++) batteries[i].Restore(stepEnergy[i], batteries[i].online);
        BalanceStorage();
        return true;
    }

    void BalanceStorage()
    {
        Shortfall = (float)Math.Max(0, Demand - stepBudget);
        double request = Generation - Consumption;
        if (Waiting > 0 && request > 0) request = 0;
        StorageRate = TotalStored = TotalCapacity = 0;
        foreach (var b in batteries)
        {
            double transfer = b.Transfer(request, stepSeconds);
            request -= transfer;
            StorageRate += (float)transfer;
            TotalStored += b.StoredEnergy;
            TotalCapacity += b.Capacity;
        }
    }


    // Instant player upgrades use spare capacity for the current frame only.
    public bool TryUpgrade()
    {
        var machine = checkpoint.upgrades.GetComponent<FactoryMachine>();
        float cost = machine != null ? machine.DemandUnits : 15;
        return isActiveAndEnabled && (machine == null || !machine.IsProducing) && ReserveInstant(cost);
    }

    void OnDisable()
    {
        foreach (var entry in connections) entry.load.Supplied = false;
        foreach (var b in batteries) if (b != null) b.Transfer(0, 0);
        stepSeconds = 0;
        StorageRate = Shortfall = 0;
        Generation = Demand = Consumption = 0;
        Waiting = 0;
    }
}
