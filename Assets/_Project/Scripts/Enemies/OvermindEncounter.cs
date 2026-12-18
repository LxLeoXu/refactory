using UnityEngine;
using Mode=OvermindRules.Mode;
using Pattern=OvermindRules.Pattern;

// Extension of the existing boss controller. Health, projectile handling and player checks stay shared.
public partial class GJForgeHeartBoss
{
    BossExpansion core;
    OvermindRules.Sequence cycle;
    OvermindRules Rules=>core.rules;
    readonly SpriteRenderer[] marks=new SpriteRenderer[6],satellites=new SpriteRenderer[3];
    readonly Vector2[] centers=new Vector2[6],axes=new Vector2[6];
    readonly float[] lengths=new float[6];
    int level,markCount;
    float nextPulse,flashEnd;
    string displayed="Dormant";
    bool touched;
    GameObject wing;
    RoomRoutes flight;
    EnemyRoster.Definition drone;
    SpriteRenderer Part(string image,int order)
    {
        var sr=new GameObject(image).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform,false);
        sr.sprite=BossExpansion.Art(image);sr.sortingOrder=order;
        return sr;
    }
    internal void BindOvermind(BossExpansion owner,int difficulty)
    {
        core=owner;level=difficulty;
        maxHealth=health=Rules.Scaled(Rules.health,Rules.healthGrowth,level);
        player=core.save.runManager.player;playerStats=core.save.stats;
        cycle=new OvermindRules.Sequence(Rules,Time.time);
        flight=new RoomRoutes(transform.position,room.Size);
        flight.Block((Vector2)transform.position-Vector2.one*1.45f,(Vector2)transform.position+Vector2.one*1.45f);
        drone=System.Array.Find(core.biomes.expansion.Roster.enemies,d=>d.id=="drone");
        for(int i=0;i<marks.Length;i++){marks[i]=Part("Zone",1);marks[i].enabled=false;}
        for(int i=0;i<3;i++)satellites[i]=Part("Module",5);
        core.Cue(core.encounter,SoundCue.Intro);
    }
    void ResetPattern()
    {
        foreach(var m in marks)if(m)m.enabled=false;
        if(wing){wing.SetActive(false);Destroy(wing);wing=null;}
        markCount=0;touched=false;
    }
    void OnCoreHit()
    {
        flashEnd=Time.time+.09f;
        if(!cycle.Hit(HealthFraction,Time.time))return;
        ResetPattern();
        if(health<=0)
        {
            defeated=true;engaged=false;rb.simulated=false;
            sprite.sprite=BossExpansion.Art("Down");
            foreach(var module in satellites)module.enabled=false;
            core.Victory(room);
            RefactoryCombatFeelV030.Fx(transform.position,Color.cyan,12);
            Destroy(gameObject,.9f);
            return;
        }
        phaseTwo=true;
        core.Cue(core.transition,SoundCue.Shift);core.Pulse();
    }
    void TickCore()
    {
        if(Time.timeScale<=0)return;
        if(defeated)
        {
            if(Time.time>flashEnd+.32f && displayed!="Offline")
            {
                displayed="Offline";
                sprite.sprite=BossExpansion.Art(displayed);
            }
            return;
        }
        if(!PlayerInArena())
        {
            if(engaged)
            {
                ResetPattern();
                cycle.Suspend(Time.time);
            }
            engaged=false;return;
        }
        engaged=true;
        if(cycle.State==Mode.Transition && !PolishOptions.Reduced && Time.time>=nextPulse){nextPulse=Time.time+.35f;RefactoryCombatFeelV030.Fx(transform.position,Color.cyan,5);}
        float now=Time.time;
        if(cycle.Tick(now,HealthFraction))
        {
            if(cycle.State==Mode.Warning)Windup();
            else if(cycle.State==Mode.Active)Activate();
            else
            {
                ResetPattern();
                if(cycle.State==Mode.Transition){core.Cue(core.transition,SoundCue.Shift);core.Pulse();}
            }
        }
        if(cycle.State==Mode.Active && cycle.Attack!=Pattern.Support && !touched)
        {
            for(int i=0;i<markCount;i++)
            {
                Vector2 d=(Vector2)player.position-centers[i];
                bool inside=cycle.Attack==Pattern.Spokes ?
                    Mathf.Abs(Vector2.Dot(d,axes[i]))<=lengths[i]*.5f &&
                    Mathf.Abs(d.x*axes[i].y-d.y*axes[i].x)<=Rules.beamWidth*.5f :
                    d.sqrMagnitude<=Rules.zoneRadius*Rules.zoneRadius;
                if(!inside)continue;
                touched=true;
                playerStats.TakeDamage(Rules.Scaled(cycle.Current.damage,Rules.damageGrowth,level),d.normalized);
                break;
            }
        }
        string frame=cycle.State==Mode.Transition?"Shift":now<flashEnd && !PolishOptions.Reduced?"Hit":cycle.State==Mode.Intro?"Dormant":
            cycle.Phase==2?"Overload":"Active";
        if(displayed!=frame){displayed=frame;sprite.sprite=BossExpansion.Art(frame);}
        for(int i=0;i<3;i++)
        {
            float a=(PolishOptions.Reduced?0:now*.42f)+i*Mathf.PI*2/3;
            satellites[i].transform.localPosition=new Vector3(Mathf.Cos(a)*1.79f,Mathf.Sin(a)*1.79f,0);
        }
    }
    void Windup()
    {
        ResetPattern();
        var p=cycle.Current;
        bool spokes=cycle.Attack==Pattern.Spokes;
        bool support=cycle.Attack==Pattern.Support;
        markCount=spokes?p.rays:support?p.robots:p.zones;
        Vector2 center=transform.position,offset=(Vector2)player.position-center;
        float angle=Mathf.Atan2(offset.y,offset.x);
        Vector2 bounds=room.Size*.5f-Vector2.one*1.1f;
        for(int i=0;i<markCount;i++)
        {
            float a=angle+i*Mathf.PI*2/markCount;
            Vector2 axis=axes[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var m=marks[i];m.enabled=true;
            m.sprite=BossExpansion.Art(spokes?"Lane":"Zone");
            m.transform.rotation=Quaternion.identity;
            if(spokes)
            {
                float edge=Mathf.Min(bounds.x/Mathf.Max(.001f,Mathf.Abs(axis.x)),bounds.y/Mathf.Max(.001f,Mathf.Abs(axis.y)));
                lengths[i]=edge-1.6f;
                centers[i]=center+axis*(1.6f+lengths[i]*.5f);
                m.transform.rotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
                m.transform.localScale=new Vector3(lengths[i],Rules.beamWidth,1);
            }
            else
            {
                Vector2 point=support?new Vector2(i==0?-5:5,3):i==0?offset:axis*4.5f;
                if(support && (point-offset).sqrMagnitude<16)point.y=-3;
                centers[i]=center+point;
                m.transform.localScale=Vector3.one*(support?1.6f:Rules.zoneRadius*2);
            }
            m.transform.position=centers[i];
        }
    }
    void Activate()
    {
        core.Cue(core.energy,SoundCue.Energy);
        if(cycle.Attack!=Pattern.Support)
        {
            for(int i=0;i<markCount;i++)marks[i].sprite=BossExpansion.Art(cycle.Attack==Pattern.Spokes?"LiveLane":"Field");
            return;
        }
        wing=new GameObject("Overmind support");wing.transform.SetParent(room.transform,false);
        for(int i=0;i<markCount;i++)
        {
            marks[i].enabled=false;
            if(((Vector2)player.position-centers[i]).sqrMagnitude<9)continue;
            var unit=Instantiate(core.biomes.expansion.template,centers[i],Quaternion.identity,wing.transform);
            unit.GetComponent<Enemy>().Configure(core.biomes.expansion,drone,level,flight,player,playerStats);
            unit.GetComponent<EnemyLoot>().dropChance=0;
        }
    }
    void CorePanel()
    {
        using(RefactoryUILayout.Begin(this))
        {
            float x=(RefactoryUILayout.Width-486)*.5f;
            GUI.Box(new Rect(x,12,486,92),"");
            var border=GUI.color;
            GUI.color=cycle.State==Mode.Warning?new Color(1,.74f,.25f):cycle.State==Mode.Transition?new Color(.72f,.55f,1):Color.cyan;
            GUI.DrawTexture(new Rect(x,12,486,3),Texture2D.whiteTexture);GUI.color=border;
            GUI.DrawTexture(new Rect(x+10,25,60,60),BossExpansion.Art("Portrait").texture);
            GUI.Label(new Rect(x+78,17,238,24),Loc.T(Rules.title));
            GUI.Label(new Rect(x+325,17,150,24),$"{Mathf.CeilToInt(health)} / {Mathf.CeilToInt(maxHealth)} HP");
            Color old=GUI.color;
            GUI.color=new Color(.13f,.10f,.22f);
            GUI.DrawTexture(new Rect(x+78,45,392,13),Texture2D.whiteTexture);
            GUI.color=cycle.Phase==2?new Color(1,.48f,.64f):Color.cyan;
            GUI.DrawTexture(new Rect(x+78,45,392*HealthFraction,13),Texture2D.whiteTexture);
            GUI.color=Color.white;
            for(int i=1;i<3;i++)GUI.DrawTexture(new Rect(x+78+392*Rules.phases[i].threshold,43,2,17),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x+78,66,26,26),BossExpansion.Art(cycle.Phase==0?"I":cycle.Phase==1?"II":"III").texture);
            GUI.Label(new Rect(x+111,68,170,24),cycle.Current.name);
            string status=cycle.State==Mode.Intro?Loc.T("Core online"):cycle.State==Mode.Transition?Loc.T("Phase shift"):cycle.State==Mode.Warning?Loc.T("Warning / ")+cycle.Attack:Loc.T(cycle.State.ToString());
            GUI.Label(new Rect(x+278,68,200,24),status+"   "+Mathf.Max(0,cycle.Until-Time.time).ToString("0.0")+" s");
            GUI.color=old;
        }
    }
}
