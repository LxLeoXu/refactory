using UnityEngine;
using Phase=EnemyRoster.Phase;

// Uses the original Enemy lifecycle, body, player damage path, hit flash and defeat gate.
public partial class Enemy
{
    EnemyRoster.Definition variant;
    EnemyRoster.Brain brain;
    EnemyExpansion pack;
    RoomRoutes routes;
    readonly Collider2D[] nearby=new Collider2D[1];
    Sprite[] frames;
    SpriteRenderer gauge,back,marker,warning;
    
    Vector2 origin,aim,lastProgress;
    float hazardUntil,checkAt,sightAt;
    bool visible,zoneSpent;
    public bool Industrial=>variant!=null;

    internal void Configure(EnemyExpansion expansion,EnemyRoster.Definition definition,int level,
        RoomRoutes map,Transform target,PlayerStats stats)
    {
        variant=definition;pack=expansion;routes=map;player=target;playerStats=stats;
        health=maxHealth=variant.Health(level,pack.Roster);
        contactDamage=bulletDamage=variant.Damage(level,pack.Roster);
        moveSpeed=variant.speed;
        behavior=variant.action=="shot"?EnemyBehavior.Shooter:variant.id=="crawler"?EnemyBehavior.Runner:
            variant.action=="pulse"?EnemyBehavior.Tank:EnemyBehavior.Chaser;
        gameObject.name=variant.title;
        var legacy=GetComponent<SpriteDirectionSwitcher>();
        if(legacy)legacy.enabled=false;
        frames = pack.Art(variant.id);
        // Leaving Sliced mode makes Unity rescale the transform to keep the template's
        // 1x1 size (x6.25 for Slime), so switch mode before setting the final scale.
        sprite.drawMode=SpriteDrawMode.Simple;
        sprite.sprite=frames[0];
        SetIndustrialSize(target);

        var box=GetComponent<BoxCollider2D>();
        box.offset=Vector2.zero;
        Vector3 worldScale = transform.lossyScale;
        float hitboxSize = Mathf.Min(.72f, variant.size * .67f);
        box.size = new Vector2(hitboxSize / Mathf.Max(.001f, Mathf.Abs(worldScale.x)),
                               hitboxSize / Mathf.Max(.001f, Mathf.Abs(worldScale.y)));
        box.isTrigger=false;
        rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        rb.gravityScale=0;rb.freezeRotation=true;
        lastProgress=transform.position;
        checkAt=Time.time+1.25f;
        sprite.sortingOrder=4;
        originalColor=sprite.color=Color.white;
        var loot=GetComponent<EnemyLoot>();
        loot.pickupPrefab=pack.pickup;
        bool rare=Random.value<variant.rareChance;
        loot.itemId=rare?variant.rare:variant.common;
        loot.minAmount=1;loot.maxAmount=rare?1:variant.maxDrop;
        loot.dropChance=variant.drop;
        loot.roomParent=transform.parent;
        back=Part("Bar",6,transform);
        back.color=new Color(.07f,.09f,.14f);
        back.transform.localPosition=Vector3.up*.63f;
        back.transform.localScale=new Vector3(.94f,.105f,1);
        gauge=Part("Bar",7,transform);
        gauge.color=variant.elite?new Color(1,.75f,.15f):new Color(.98f,.3f,.23f);
        if(variant.elite)
        {
            marker=Part("Elite",8,transform);
            marker.transform.localPosition=Vector3.up*.91f;
            marker.transform.localScale=Vector3.one*.79f;
        }
        warning=Part("Warning",2,transform.parent);
        warning.enabled=false;
    }
    void SetIndustrialSize(Transform target)
    {
        float largestFrame = 0f;
        foreach (Sprite frame in frames)
        {
            Vector2 size = frame.rect.size / frame.pixelsPerUnit;
            largestFrame = Mathf.Max(largestFrame, Mathf.Max(size.x, size.y));
        }

        // Limit oversized art in world units. The hitbox keeps its gameplay size.
        float maximumSize = 1.5f;
        var playerRenderer = target ? target.GetComponentInChildren<SpriteRenderer>() : null;
        if (playerRenderer && playerRenderer.sprite && playerRenderer.bounds.size.y > .05f)
            maximumSize = playerRenderer.bounds.size.y;
        float scale = Mathf.Min(variant.size, maximumSize / Mathf.Max(.001f, largestFrame));
        Vector3 parentScale = transform.parent ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(
            scale / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
            scale / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), 1f);
    }

    SpriteRenderer Part(string name,int order,Transform parent)
    {
        var r=new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent,false);
        r.sprite=pack.Sign(name);
        r.sortingLayerID=sprite.sortingLayerID;r.sortingOrder=order;
        return r;
    }
    void IndustrialStep(Vector2 delta,float distance)
    {
        if(health<=0 || !playerStats)return;
        float now=Time.time;
        Vector2 pos=rb.position,goal=player.position;
        routes.Track(goal,now);
        rb.linearVelocity=Vector2.zero;
        if(brain.Detect(now,distance,variant))GJGameMusic.Play(SoundCue.Alert,transform.position,pack.alert);
        if(brain.phase==Phase.Idle)return;
        if(now>=sightAt)
        {
            visible=routes.Clear(pos,goal);
            sightAt=now+.14f;
        }
        if(hazardUntil>0)
        {
            if(now>=hazardUntil){warning.enabled=false;hazardUntil=0;}
            else if(!zoneSpent)Strike(goal);
        }
        var previous=brain.phase;
        bool canAttack=distance<=variant.reach && brain.phase!=Phase.Attack && now>=brain.until &&
            routes.CanHit(pos,goal);
        if(brain.Step(now,distance,canAttack,variant))
        {
            warning.enabled=false;
            if(variant.action=="shot")
            {
                if(routes.CanHit(pos,pos+aim*.55f))
                    EnemyBullet.Fire(pos+aim*.55f,aim,variant.projectileSpeed,bulletDamage,bulletLifetime,transform.parent);
            }
            else
            {
                if(variant.duration>0)
                {
                    hazardUntil=now+variant.duration;
                    warning.sprite=pack.Sign("Crystal");warning.color=Color.white;warning.enabled=true;
                }
                Strike(goal);
            }
            return;
        }
        if(brain.phase==Phase.Attack && previous!=Phase.Attack)
        {
            origin=variant.action=="crystal"?goal:pos;
            aim=delta.sqrMagnitude>.0001f?delta.normalized:Vector2.right;
            zoneSpent=false;
            bool shot=variant.action=="shot";
            warning.sprite=pack.Sign(shot?"Aim":"Warning");
            warning.transform.position=shot?pos+aim*(variant.reach*.5f):origin;
            warning.transform.rotation=shot?Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg):Quaternion.identity;
            warning.transform.localScale=shot?new Vector3(variant.reach,.35f,1):Vector3.one*(2*variant.radius);
            warning.color=Color.white;warning.enabled=true;
            if(pack.warning)GJGameMusic.Play(SoundCue.Energy,transform.position,pack.warning);
        }
        if(brain.phase!=Phase.Move){lastProgress=pos;checkAt=now+1.25f;return;}
        Vector2 step=visible?delta:routes.Towards(pos,goal);
        if(now>=checkAt)
        {
            if((pos-lastProgress).sqrMagnitude<.025f)
            {
                // Correct a wedged body to the nearest connected cell, never to the player.
                Vector2 safe=routes.Nearest(pos);
                Vector2 ahead=safe+routes.Towards(safe,goal);
                if(routes.Reachable(ahead) && routes.Clear(safe,ahead))safe=ahead;
                if((safe-goal).sqrMagnitude>2.25f && (safe-pos).sqrMagnitude<4f &&
                    routes.CanHit(pos,safe) && Physics2D.OverlapBox(safe,Vector2.one*.74f,0,
                        new ContactFilter2D{useTriggers=false},nearby)==0)rb.position=safe;
                step=routes.Towards(rb.position,goal);
                visible=false;
            }
            checkAt=now+1.25f;lastProgress=pos;
        }
        rb.linearVelocity=step.normalized*moveSpeed;
        if(Mathf.Abs(step.x)>.05f)sprite.flipX=step.x<0;
    }
    void Strike(Vector2 target)
    {
        if((origin-target).sqrMagnitude>variant.radius*variant.radius || !routes.CanHit(origin,target))return;
        zoneSpent=true;
        playerStats.TakeDamage(contactDamage,(target-origin).normalized);
    }
    void IndustrialVisual()
    {
        if(brain.phase==Phase.Defeated)
        {
            sprite.sprite=frames[Time.time<brain.until-.16f?6:7];
            return;
        }
        float fraction=health/maxHealth;
        gauge.transform.localPosition=new Vector3(-.44f*(1-fraction),.63f,0);
        gauge.transform.localScale=new Vector3(.88f*fraction,.06f,1);
        int frame=brain.phase==Phase.Attack?4:brain.phase==Phase.Move?2+((int)(Time.time*8)&1):((int)(Time.time*3)&1);
        sprite.sprite=frames[Time.time<hitFlashUntil?5:frame];
        if(brain.phase==Phase.Attack)
            warning.color=new Color(1,1,1,.65f+.35f*Mathf.PingPong(Time.time*5,1));
    }
    void IndustrialEnd()
    {
        brain.phase=Phase.Defeated;brain.until=Time.time+.32f;
        rb.linearVelocity=Vector2.zero;rb.simulated=false;
        back.enabled=gauge.enabled=warning.enabled=false;
        if(marker)marker.enabled=false;
        GJGameMusic.Play(SoundCue.Defeat,transform.position,pack.defeat);
        Destroy(gameObject,.32f);
    }
    void OnDestroy(){if(warning)Destroy(warning.gameObject);}
}
