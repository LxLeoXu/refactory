using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-600), RequireComponent(typeof(SpriteRenderer)), DisallowMultipleComponent]
public sealed class BasicGenerator : MonoBehaviour, IFactoryPowerSource
{
    [Min(0)] public float output = 100;
    public bool generating = true;
    public FactoryPowerManager grid;
    public Sprite off, running, shortage;
    [System.NonSerialized] public TierRules.State rank=new TierRules.State();
    [System.NonSerialized] public string builtId;
    public float GeneratedPower => isActiveAndEnabled && generating ? Mathf.Max(0, rank.stats?.generator??output) : 0;
    SpriteRenderer display;

    void Awake() => display = GetComponent<SpriteRenderer>();

    public bool ShowPanel => grid != null && grid.checkpoint != null &&
        grid.checkpoint.playerController != null && grid.checkpoint.playerController.isActiveAndEnabled &&
        grid.checkpoint.runManager != null && !grid.checkpoint.runManager.IsInDungeon;

    public bool InRange()
    {
        if (!ShowPanel) return false;
        var player = grid.checkpoint.stats;
        return player != null && !player.IsDead &&
            Vector2.Distance(transform.position, player.transform.position) <= 1.65f;
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.gKey.wasPressedThisFrame ||
            !RefactoryUILayout.CanDraw(this) || !InRange() || grid.NearbyGenerator()!=this) return;
        generating = !generating;
        RefactorySaveV030.MarkChanged();
        GameplayFeedback.Show(generating ? Loc.T("Generator zapnuty") : Loc.T("Generator vypnuty"));
    }

    float hum;
    bool low;
    readonly StatusStrip strip=new StatusStrip();
    void LateUpdate()
    {
        bool shortageNow=grid && grid.Shortage;
        if(shortageNow && !low)GJGameMusic.Play(SoundCue.Shortage);
        low=shortageNow;
        strip.Draw(transform,!generating?Color.gray:low?Color.yellow:Color.cyan,GeneratedPower>0?1:.1f,false);
        if(generating && display.isVisible && Time.time>=hum){hum=Time.time+1.35f;GJGameMusic.Play(SoundCue.Generator,transform.position);}
        display.sprite = !generating ? off : grid != null && grid.Shortage ? shortage : running;
    }
}
