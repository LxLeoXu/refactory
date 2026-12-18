using UnityEngine;
using System.Collections.Generic;

// Existing traps stay always-on unless timed is explicitly enabled.
public class DungeonSpikeTrap : MonoBehaviour
{
    [Min(0f)] public float damage = 7f;
    [Min(0.1f)] public float hitCooldown = 1.25f;
    public bool timed;
    public bool pixelArt;
    [System.NonSerialized] public Sprite[] biomeFrames;
    public float safeTime=1.5f, warningTime=0.9f, activeTime=1.1f, phaseOffset;
    public Color warningColor=new Color(1f,0.75f,0.12f);
    public Room owner;
    public enum Phase { Safe, Warning, Active }
    public Phase CurrentPhase { get; private set; }
    float nextHitTime, startedAt;
    bool started;
    SpriteRenderer visual;
    readonly HashSet<Collider2D> occupants = new HashSet<Collider2D>();
    public void SetVisual(SpriteRenderer value) { visual=value; }
    void Awake() { visual=GetComponent<SpriteRenderer>(); }
    public static Phase EvaluatePhase(float elapsed,float safe,float warning,float active)
    {
        safe=Mathf.Max(0.3f,safe); warning=Mathf.Max(0.4f,warning); active=Mathf.Max(0.2f,active);
        float time=Mathf.Repeat(elapsed,safe+warning+active);
        return time<safe ? Phase.Safe : time<safe+warning ? Phase.Warning : Phase.Active;
    }
    void Update()
    {
        if(!timed) { CurrentPhase=Phase.Active; DamageOccupants(); return; }
        if(!started && (owner==null || owner.HasEntered)) { started=true; startedAt=Time.time; }
        var previous=CurrentPhase;
        CurrentPhase=started ? EvaluatePhase(Mathf.Max(0f,Time.time-startedAt-phaseOffset),safeTime,warningTime,activeTime) : Phase.Safe;
        if(visual && biomeFrames!=null)
        {
            if(previous!=CurrentPhase && CurrentPhase==Phase.Warning && visual.isVisible)GJGameMusic.Play(SoundCue.Anomaly,transform.position);
            visual.sprite=biomeFrames[(int)CurrentPhase];
            visual.color=Color.white;
        }
        else if(visual!=null && pixelArt)
        {
            visual.sprite=DungeonTrapPixelArt.Frame(CurrentPhase,!PolishOptions.Reduced && Mathf.FloorToInt(Time.time*3f)%2==0);
            visual.color=Color.white;
        }
        else if(visual!=null)
            visual.color=CurrentPhase==Phase.Active ? new Color(1f,0.24f,0.12f)
                : CurrentPhase==Phase.Warning ? warningColor : new Color(0.36f,0.42f,0.46f,0.65f);
        DamageOccupants();
    }
    void OnTriggerEnter2D(Collider2D other) { occupants.Add(other); }
    void OnTriggerStay2D(Collider2D other) { occupants.Add(other); }
    void OnTriggerExit2D(Collider2D other) { occupants.Remove(other); }
    void OnDisable() { occupants.Clear(); }
    void DamageOccupants()
    {
        // Unity does not send Stay callbacks for sleeping bodies. Keep Enter/Exit
        // contacts so a stationary player is still hit when spikes activate.
        occupants.RemoveWhere(c => c==null || !c.enabled || !c.gameObject.activeInHierarchy);
        foreach(var other in occupants) TryDamage(other);
    }
    void TryDamage(Collider2D other)
    {
        if(timed && (!started || EvaluatePhase(Mathf.Max(0f,Time.time-startedAt-phaseOffset),safeTime,warningTime,activeTime)!=Phase.Active)) return;
        var stats=other.GetComponentInParent<PlayerStats>();
        if(stats==null || !stats.CompareTag("Player") || stats.IsDead || Time.time<nextHitTime) return;
        nextHitTime=Time.time+hitCooldown;
        Vector2 direction=(Vector2)(stats.transform.position-transform.position);
        stats.TakeDamage(damage,direction.normalized);
    }
}
