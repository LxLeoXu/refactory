using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-600), RequireComponent(typeof(SpriteRenderer)), DisallowMultipleComponent]
public sealed class BasicBattery : MonoBehaviour, IFactoryBattery
{
    [Serializable]
    public sealed class BatteryTier
    {
        public string id = "basic";
        [Min(1)] public float capacity = 500;
        [Min(0)] public float chargeLimit = 30;
        [Min(0)] public float dischargeLimit = 30;
        [Range(0, 1)] public float efficiency = 1;
    }

    public string batteryId = "battery-01";
    public BatteryTier tier = new BatteryTier();
    public FactoryPowerManager grid;
    public bool online = true;
    [SerializeField, Min(0)] double energy;
    public Sprite empty, charging, charged, discharging, disabledSprite;
    SpriteRenderer display;

    [System.NonSerialized] public TierRules.State rank=new TierRules.State();
    public float Capacity => Mathf.Max(0, rank.stats?.capacity??tier.capacity);
    public float StoredEnergy => (float)energy;
    public double ExactEnergy => energy;
    public float Rate { get; private set; } // Positive: bus input. Negative: output.
    public bool Connected => online && isActiveAndEnabled;
    public string Status => !Connected ? Loc.T("Vypnuta") : Rate > 0 ? Loc.T("Nabijanie") :
        Rate < 0 ? Loc.T("Vybijanie") : energy <= 0 ? Loc.T("Prazdna") : energy >= Capacity ? Loc.T("Plna") : Loc.T("Pripravena");

    internal void Restore(double value, bool enabledState)
    {
        energy = double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(Capacity, value));
        online = enabledState;
        Rate = 0;
    }

    internal double OutputLimit(double seconds) => Connected && seconds > 0
        ? Math.Min(Math.Max(0, rank.stats?.rate??tier.dischargeLimit), energy / seconds) : 0;

    // Called only by the grid. A single signed request enforces one direction per step.
    internal double Transfer(double request, double seconds)
    {
        Rate = 0;
        if (!Connected || seconds <= 0 || request == 0) return 0;
        double rate;
        if (request > 0)
        {
            double efficiency = Mathf.Clamp01(tier.efficiency);
            if (efficiency <= 0) return 0;
            rate = Math.Min(request, Math.Min(Math.Max(0, rank.stats?.rate??tier.chargeLimit),
                Math.Max(0, Capacity - energy) / (seconds * efficiency)));
            energy = Math.Min(Capacity, energy + rate * seconds * efficiency);
        }
        else
        {
            rate = -Math.Min(-request, OutputLimit(seconds));
            energy = Math.Max(0, energy + rate * seconds);
        }
        Rate = (float)rate;
        return rate;
    }

    void OnValidate() { if (tier != null) Restore(energy, online); }
    void Awake()
    {
        display = GetComponent<SpriteRenderer>();
        Restore(energy, online);
    }

    public bool InRange()
    {
        if (!isActiveAndEnabled || grid == null || grid.generator == null || !grid.generator.ShowPanel) return false;
        var player = grid.checkpoint.stats;
        return player != null && !player.IsDead &&
            Vector2.Distance(transform.position, player.transform.position) <= 1.65f;
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.bKey.wasPressedThisFrame ||
            !RefactoryUILayout.CanDraw(this) || grid == null || grid.NearbyBattery() != this) return;
        online = !online;
        RefactorySaveV030.MarkChanged();
        GameplayFeedback.Show(online ? Loc.T("Bateria zapnuta") : Loc.T("Bateria vypnuta"));
    }

    readonly StatusStrip strip=new StatusStrip();
    void LateUpdate()
    {
        strip.Draw(transform,!Connected?Color.gray:Rate<0?new Color(1,.7f,.28f):Color.cyan,StoredEnergy/Mathf.Max(1,Capacity),false);
        display.sprite = !online ? disabledSprite : Rate < 0 ? discharging :
            Rate > 0 ? charging : energy > 0 ? charged : empty;
    }
}
