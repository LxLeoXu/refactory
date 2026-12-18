using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public partial class GJForgeHeartBoss : MonoBehaviour, IDamageable
{
    [Header("Encounter")]
    public BossCombatKind combatKind = BossCombatKind.ForgeHeart;
    [Min(1f)] public float maxHealth = 275f;
    [Min(1f)] public float defaultProjectileDamage = 10f;
    [Header("Movement and contact")]
    [Min(0f)] public float moveSpeed = 1.5f;
    [Min(1f)] public float preferredDistance = 4f;
    [Min(0f)] public float contactDamage = 11f;
    [Min(0.1f)] public float contactCooldown = 1.1f;
    [Header("Attacks")]
    [Min(0.1f)] public float attackCooldown = 3f;
    [Min(0.7f)] public float warningTime = 0.95f;
    [Min(0.1f)] public float bulletSpeed = 6.5f;
    [Min(0.1f)] public float bulletDamage = 9f;
    [Min(0.2f)] public float shockwaveRadius = 3.2f;
    [Min(0f)] public float shockwaveDamage = 13f;
    [Min(1f)] public float engageRange = 14f;
    public bool showBossHealthBar = true;

    public float HealthFraction => Mathf.Clamp01(health / Mathf.Max(1f,maxHealth));
    public bool IsPhaseTwo => phaseTwo;
    public bool IsDefeated => defeated;
    enum State { Approach, Warning, Charge, Recovery, Transition }
    State state;
    BossAttackKind attack;
    float health, until, nextContact, nextSearch;
    int turn;
    bool phaseTwo, defeated, engaged;
    Rigidbody2D rb;
    Room room;
    Transform player;
    PlayerStats playerStats;
    SpriteRenderer sprite;
    Color baseColor;
    Vector2 lockedAim, lockedOrigin;
    float chargeSpeed, chargeDuration;
    GameObject telegraph;

    readonly List<GJForgeHeartBullet> bullets = new List<GJForgeHeartBullet>();
    readonly HashSet<int> handledProjectiles = new HashSet<int>();

    void Awake()
    {
        rb=GetComponent<Rigidbody2D>(); rb.gravityScale=0; rb.freezeRotation=true;
        rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        room=GetComponentInParent<Room>();
        sprite=GetComponentInChildren<SpriteRenderer>();
        baseColor=sprite != null ? sprite.color : Color.white;
        health=Mathf.Max(1f,maxHealth);
        state=State.Approach; until=Time.time+1.7f;
    }

    // Called by the existing Enemy_Boss without replacing its prefab or visuals.
    public void ConfigureLegacy(Enemy source)
    {
        combatKind=BossCombatKind.IronWarden;
        maxHealth=Mathf.Max(225f,source.maxHealth); health=maxHealth;
        moveSpeed=1.8f; preferredDistance=4.5f;
        contactDamage=source.contactDamage; contactCooldown=Mathf.Max(0.8f,source.attackCooldown);
        bulletSpeed=6.7f; bulletDamage=source.bulletDamage;
        attackCooldown=2.6f; warningTime=1f;
    }

    void FindPlayer()
    {
        nextSearch=Time.time+1f;
        var found=GameObject.FindGameObjectWithTag("Player");
        if(found==null) return;
        player=found.transform; playerStats=found.GetComponent<PlayerStats>();
    }

    bool PlayerInArena()
    {
        if(player==null || playerStats==null || playerStats.IsDead) return false;
        if(room==null) return Vector2.Distance(transform.position,player.position)<=engageRange;
        Vector2 local=room.transform.InverseTransformPoint(player.position);
        return room.HasEntered && Mathf.Abs(local.x)<room.Size.x*0.5f && Mathf.Abs(local.y)<room.Size.y*0.5f;
    }

    void Update()
    {
        if(core){TickCore();return;}
        if(defeated) return;
        if(player==null && Time.time>=nextSearch) FindPlayer();
        bool active=PlayerInArena();
        if(!active)
        {
            if(engaged) { ClearTelegraph(); ClearBullets(); state=State.Approach; until=Time.time+1.7f; }
            engaged=false; rb.linearVelocity=Vector2.zero; return;
        }
        if(!engaged) { engaged=true; until=Time.time+1.7f; }
        bullets.RemoveAll(b=>b==null);
        if(sprite!=null)
            sprite.color=state==State.Warning && Mathf.FloorToInt(Time.time*8)%2==0
                ? Color.white : phaseTwo ? Color.Lerp(baseColor,new Color(1f,0.5f,0.25f),0.4f) : baseColor;
        if(Time.time<until) return;
        if(state==State.Warning) { ResolveAttack(); return; }
        if(state==State.Charge) { Recover(); return; }
        if(state==State.Transition) { state=State.Recovery; until=Time.time+0.8f; return; }
        if(state==State.Recovery) { state=State.Approach; until=Time.time+0.65f; return; }
        BeginAttack();
    }

    void FixedUpdate()
    {
        if(core)return;
        if(defeated || !engaged || !PlayerInArena()) { rb.linearVelocity=Vector2.zero; return; }
        if(state==State.Charge) { rb.linearVelocity=lockedAim*chargeSpeed; return; }
        if(state!=State.Approach) { rb.linearVelocity=Vector2.zero; return; }
        Vector2 delta=(Vector2)player.position-rb.position;
        float difference=delta.magnitude-preferredDistance;
        rb.linearVelocity=Mathf.Abs(difference)<0.7f ? Vector2.zero : delta.normalized*Mathf.Sign(difference)*moveSpeed;
    }

    void BeginAttack()
    {
        attack=BossCombatPattern.Select(combatKind,phaseTwo,turn++);
        lockedOrigin=rb.position;
        lockedAim=((Vector2)player.position-lockedOrigin).normalized;
        if(lockedAim.sqrMagnitude<0.01f) lockedAim=Vector2.up;
        // Freeze aim for the whole windup: the warning is a promise, not a tracker.
        rb.linearVelocity=Vector2.zero;
        state=State.Warning;
        until=Time.time+BossCombatPattern.Windup(warningTime,phaseTwo);
        ShowTelegraph();
    }

    void ResolveAttack()
    {
        ClearTelegraph();
        if(attack==BossAttackKind.Charge)
        {
            state=State.Charge; until=Time.time+chargeDuration;
            return;
        }
        if(attack==BossAttackKind.Shockwave)
        {
            BossAttackPulse.Spawn(lockedOrigin,shockwaveRadius,room!=null ? room.transform : transform.parent);
            var target=player.GetComponent<Collider2D>();
            Vector2 closest=target!=null ? target.ClosestPoint(lockedOrigin) : (Vector2)player.position;
            if(Vector2.Distance(lockedOrigin,closest)<=shockwaveRadius && HasLineOfSight())
                playerStats.TakeDamage(shockwaveDamage,((Vector2)player.position-lockedOrigin).normalized);
        }
        else
        {
            foreach(float angle in BossCombatPattern.Angles(attack,phaseTwo))
            {
                Vector2 direction=Quaternion.Euler(0,0,angle)*lockedAim;
                var bullet=GJForgeHeartBullet.Spawn(lockedOrigin,direction,
                    bulletSpeed*(attack==BossAttackKind.Ring ? 0.75f : 1f),bulletDamage,4f,room!=null ? room.transform : transform.parent,combatKind);
                if(bullet!=null) bullets.Add(bullet);
            }
        }
        Recover();
    }

    bool HasLineOfSight()
    {
        foreach(var hit in Physics2D.LinecastAll(lockedOrigin,player.position))
            if(hit.collider!=null && !hit.collider.isTrigger && !hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player)) return false;
        return true;
    }

    void Recover()
    {
        rb.linearVelocity=Vector2.zero;
        state=State.Recovery;
        until=Time.time+BossCombatPattern.Recovery(attackCooldown,phaseTwo);
    }

    float BodyRadius()
    {
        var c=GetComponent<CircleCollider2D>();
        return c.radius*Mathf.Max(Mathf.Abs(transform.lossyScale.x),Mathf.Abs(transform.lossyScale.y));
    }

    void ShowTelegraph()
    {
        ClearTelegraph();
        telegraph=new GameObject("Boss_AttackWarning");
        telegraph.transform.SetParent(room!=null ? room.transform : transform.parent,true);
        telegraph.transform.position=lockedOrigin;
        Color danger=new Color(1f,0.65f,0.15f,0.65f);
        if(attack==BossAttackKind.Shockwave)
        {
            var ring=telegraph.AddComponent<SpriteRenderer>(); ring.sprite=GJForgeHeartBullet.WarningRingSprite;
            ring.color=danger; ring.sortingOrder=7;
            telegraph.transform.localScale=Vector3.one*(shockwaveRadius*2f);
        }
        else if(attack==BossAttackKind.Charge)
        {
            chargeSpeed=phaseTwo ? 10f : 8f; chargeDuration=0.55f;
            float radius=BodyRadius();
            MarkLine(lockedAim,chargeSpeed*chargeDuration+radius,radius*2f+0.15f,new Color(1f,0.5f,0.15f,0.35f));
        }
        else
        {
            foreach(float angle in BossCombatPattern.Angles(attack,phaseTwo))
                MarkLine(Quaternion.Euler(0,0,angle)*lockedAim,8f,0.09f,danger);
            if(attack==BossAttackKind.Ring) MarkLine(lockedAim,6f,0.25f,new Color(0.2f,1f,0.7f,0.7f));
        }
    }

    void MarkLine(Vector2 direction,float length,float width,Color color)
    {

        var line=new GameObject("WarningLane"); line.transform.SetParent(telegraph.transform,false);
        line.transform.localPosition=direction*length*0.5f;
        line.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
        var sr=line.AddComponent<SpriteRenderer>(); sr.sprite=BossAttackArt.Lane;
        sr.drawMode=SpriteDrawMode.Tiled; sr.size=new Vector2(length,Mathf.Max(0.18f,width));
        sr.color=color; sr.sortingOrder=-1;
    }

    void ClearTelegraph()
    {
        if(telegraph!=null) { telegraph.SetActive(false); Destroy(telegraph); telegraph=null; }
    }
    void ClearBullets()
    {
        foreach(var bullet in bullets) if(bullet!=null) { bullet.gameObject.SetActive(false); Destroy(bullet.gameObject); }
        bullets.Clear();
    }
    void OnDisable()
    {
        if(core)ResetPattern();
        ClearTelegraph(); ClearBullets(); if(rb!=null) rb.linearVelocity=Vector2.zero;
    }

    public void TakeDamage(float damage,Vector2 hitDirection)
    {
        if(defeated || damage<=0f) return;
        if(core && (cycle.State==OvermindRules.Mode.Transition || !PlayerInArena() || Time.timeScale<=0))return;
        float prior=health;health=Mathf.Max(0f,health-damage);
        RefactoryCombatFeelV030.ReportEnemyHit(this,prior-health);
        if(core){OnCoreHit();return;}
        if(health<=0f)
        {
            defeated=true; rb.linearVelocity=Vector2.zero; ClearTelegraph(); ClearBullets();
            var loot=GetComponent("EnemyLoot"); if(loot!=null) loot.SendMessage("Drop",SendMessageOptions.DontRequireReceiver);
            Destroy(gameObject); return;
        }
        if(!phaseTwo && health<=maxHealth*0.6f)
        {
            phaseTwo=true; ClearTelegraph(); ClearBullets(); rb.linearVelocity=Vector2.zero;
            state=State.Transition; until=Time.time+1.6f;
        }
    }

    void OnTriggerEnter2D(Collider2D other) { ProjectileHit(other); }
    void OnCollisionEnter2D(Collision2D other)
    {
        ProjectileHit(other.collider);
        if(state==State.Charge && other.collider.GetComponentInParent<PlayerStats>()==null && !other.collider.CompareTag("Projectile")) Recover();
    }
    void ProjectileHit(Collider2D other)
    {
        if(defeated || other==null || !other.CompareTag("Projectile")) return;
        if(other.GetComponentInParent<FactoryWeaponHit>()!=null) return;
        var projectile=other.GetComponentInParent<Projectile>();
        GameObject source=projectile!=null ? projectile.gameObject : other.gameObject;
        if(!handledProjectiles.Add(source.GetInstanceID())) return;
        TakeDamage(projectile!=null ? projectile.Damage : defaultProjectileDamage,Vector2.zero);
        Destroy(source);
    }
    void OnCollisionStay2D(Collision2D collision) { Contact(collision.collider); }
    void OnTriggerStay2D(Collider2D other) { Contact(other); }
    void Contact(Collider2D other)
    {
        if(core)return;
        if(defeated || !engaged || state==State.Transition || Time.time<nextContact) return;
        var stats=other.GetComponentInParent<PlayerStats>();
        if(stats==null || stats.IsDead) return;
        stats.TakeDamage(contactDamage,((Vector2)stats.transform.position-rb.position).normalized);
        nextContact=Time.time+Mathf.Max(0.5f,contactCooldown);
    }
    void OnGUI()
    {
        if(!engaged || defeated || !showBossHealthBar || !RefactoryUILayout.CanDraw(this)) return;
        if(core){CorePanel();return;}
        using(RefactoryUILayout.Begin(this))
        {
            float x=(RefactoryUILayout.Width-420f)*0.5f;
            string name=combatKind==BossCombatKind.ForgeHeart ? "FORGE HEART" : "IRON WARDEN";
            string status=state==State.Transition ? Loc.T("FAZA 2 - PREHRIATIE") : state==State.Recovery ? Loc.T("ODDYCH - UTOC!") : state==State.Warning ? attack.ToString().ToUpperInvariant() : Loc.T("FAZA ")+(phaseTwo ? "2" : "1");
            GUI.Box(new Rect(x,16,420,72),name+"  |  "+status);
            GUI.Box(new Rect(x+12,44,396,16),GUIContent.none);
            Color old=GUI.color; GUI.color=new Color(0.9f,0.25f,0.1f);
            GUI.DrawTexture(new Rect(x+13,45,394*HealthFraction,14),Texture2D.whiteTexture); GUI.color=old;
            GUI.Label(new Rect(x+15,62,390,20),Mathf.CeilToInt(health)+" / "+Mathf.CeilToInt(maxHealth)+" HP");
        }
    }
}
