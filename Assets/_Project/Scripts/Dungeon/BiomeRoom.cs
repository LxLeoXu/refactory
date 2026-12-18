using UnityEngine;
using static DungeonBiomes;

// Extra room dressing is attached to the existing room and destroyed with its expedition.
public partial class Room
{
    public BiomeCatalog.Profile Biome {get;private set;}
    public BiomeCatalog.Variation Variation {get;private set;}
    public string BiomeTitle=>Variation?.title;
    SpriteRenderer reactor,glow,growth;
    SpriteRenderer[] motes;
    DungeonSpikeTrap anomaly;
    RoomRoutes activeRoutes;
    Transform visitor;
    float enteredAt=-1;
    Color glowColor;
    Vector2 anomalyCenter;
    public void Dress(BiomeCatalog.Profile profile,DungeonRoomKind kind,bool obstacles,bool traps)
    {
        Biome=profile;
        Variation=profile.For(kind.ToString());
        if(Variation==null)return;
        var v=Variation;
        ColorUtility.TryParseHtmlString(profile.ambient,out var tint);
        ColorUtility.TryParseHtmlString(profile.glow,out glowColor);
        foreach(Transform child in transform)
        {
            bool floor=child.name=="Floor",door=child.name.StartsWith("Door_");
            if(!floor && !door && child.name!="Wall")continue;
            var sr=child.GetComponent<SpriteRenderer>();
            if(!sr)continue;
            var dimensions=sr.size;
            sr.sprite=Art(floor?v.floor:door && !child.gameObject.activeSelf?profile.door:profile.wall);
            sr.size=dimensions;sr.color=tint;
        }
        float x=size.x*.5f-2.35f,y=size.y*.5f-2.35f;
        for(int i=0;i<4;i++)
        {
            var corner=Draw(profile.corner,new Vector2((i%2==0?1:-1)*(x+1.85f),(i<2?1:-1)*(y+1.85f)),-3);
            corner.flipX=i%2==1;corner.flipY=i>=2;
        }
        // Maze and trap layouts own all usable floor space. Boss and entry keep their original gameplay.
        if(kind==DungeonRoomKind.Maze || kind==DungeonRoomKind.Trap || kind==DungeonRoomKind.Boss)return;
        var propAt=new Vector2(-x,y);
        reactor=Draw(v.prop,propAt,1);
        glow=Draw("Glow",propAt,-6);
        glow.transform.localScale=Vector3.one*3;
        glow.color=new Color(glowColor.r,glowColor.g,glowColor.b,profile.lightStrength);
        if(profile.particles)
        {
            motes=new SpriteRenderer[3];
            for(int i=0;i<motes.Length;i++)motes[i]=Draw("Mote",propAt,2);
        }
        if(v.deposit && kind!=DungeonRoomKind.Start)
        {
            var deposit=Draw("Cluster",new Vector2(x,y),2);
            var col=deposit.gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger=true;col.radius=.54f;
            var item=deposit.gameObject.AddComponent<ItemPickup>();
            item.Setup(BiomeCatalog.Roll(profile.deposits,Random.value),1,true);
        }
        if(!BiomeCatalog.Battle(v.category))return;
        if(obstacles && v.growth)
        {
            growth=Draw("Cluster",new Vector2(-x,-y),3);
            growth.transform.localScale=Vector3.one*1.35f;
            growth.gameObject.AddComponent<BoxCollider2D>().size=Vector2.one*.72f;
        }
        if(traps && v.anomaly)
        {
            anomalyCenter=new Vector2(x,-y);
            var indicator=Draw("Dormant",anomalyCenter,-1);
            indicator.transform.localScale=Vector3.one*2.1f;
            var area=indicator.gameObject.AddComponent<CircleCollider2D>();
            area.radius=.48f;area.isTrigger=true;
            anomaly=area.gameObject.AddComponent<DungeonSpikeTrap>();
            anomaly.owner=this;anomaly.timed=true;anomaly.damage=profile.damage;
            anomaly.safeTime=profile.safeTime;anomaly.warningTime=profile.warningTime;
            anomaly.activeTime=profile.activeTime;anomaly.hitCooldown=profile.activeTime+.1f;
            anomaly.biomeFrames=new[]{indicator.sprite,Art("Warning"),Art("Active")};
        }
    }
    SpriteRenderer Draw(string key,Vector2 point,int order)
    {
        var sr=new GameObject(key).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform,false);
        sr.transform.localPosition=point;sr.sortingOrder=order;sr.sprite=Art(key);
        return sr;
    }
    bool AvoidAnomaly(Vector2 point)=>!anomaly || (point-anomalyCenter).sqrMagnitude>2.56f;
    readonly SpriteRenderer[] thresholds=new SpriteRenderer[4];
    SpriteRenderer ventilation;
    SpriteRenderer[] dust;
    bool quiet;
    internal void Detail(bool peaceful)
    {
        quiet=peaceful;
        for(int i=0;i<4;i++)if(HasExit(i))
        {
            Vector3 p=doors[i].transform.localPosition;
            var mark=thresholds[i]=IndustrialTrim.Place(transform,"Stripe",p-p.normalized*.66f,1.8f,-2);
            if(i>1)mark.transform.localRotation=Quaternion.Euler(0,0,90);
            mark.color=quiet?new Color(.43f,1,.9f):Color.white;
        }
        if(Biome?.id=="crystal_infestation")return;
        Vector3 corner=new Vector3(-size.x*.5f+1.86f,size.y*.5f-1.89f,0);
        ventilation=IndustrialTrim.Place(transform,"Vent",corner,1.24f,-4);
        dust=new SpriteRenderer[3];
        for(int i=0;i<3;i++)dust[i]=IndustrialTrim.Place(transform,"Meter",corner,.05f,-3);
    }
    void TickBiome()
    {
        if(ventilation && ventilation.isVisible)
        {
            float wave=PolishOptions.Reduced?.75f:.74f+.22f*Mathf.Sin(Time.time*1.7f);
            ventilation.color=quiet?new Color(.54f,1,.92f):new Color(1,wave,.52f);
            for(int i=0;i<3;i++)
            {
                dust[i].enabled=!PolishOptions.Reduced;
                float t=Mathf.Repeat(Time.time*.35f+i*.33f,1);
                dust[i].transform.localPosition=ventilation.transform.localPosition+new Vector3(Mathf.Sin(i+t*2)*.74f,t*.7f,0);
                dust[i].color=new Color(1,.82f,.62f,.64f*(1-t));
            }
        }
        if(!entered || !reactor || Time.timeScale<=0)return;
        if(enteredAt<0)enteredAt=Time.time;
        float age=Time.time-enteredAt;
        if(growth && growth.gameObject.activeSelf)
        {
            if(age>=Biome.growthSeconds || IsCleared)
            {
                growth.gameObject.SetActive(false);
                if(activeRoutes!=null && visitor)activeRoutes.Reopen(visitor.position,Time.time);
            }
            else if(age>Biome.growthSeconds-1)growth.color=Color.Lerp(Color.cyan,Color.white,(PolishOptions.Reduced?.4f:Mathf.PingPong(age*2,1)));
        }
        if(anomaly && IsCleared && anomaly.gameObject.activeSelf)anomaly.gameObject.SetActive(false);
        if(!reactor.isVisible)return;
        float pulse=PolishOptions.Reduced?.5f:.5f+.5f*Mathf.Sin(age*2.1f);
        if(Variation.pulse)reactor.color=Color.Lerp(glowColor,Color.white,pulse);
        glow.color=new Color(glowColor.r,glowColor.g,glowColor.b,Biome.lightStrength*(.65f+.35f*pulse));
        if(motes==null)return;
        for(int i=0;i<motes.Length;i++)
        {
            motes[i].enabled=!PolishOptions.Reduced;

        float t=Mathf.Repeat(age*.48f+i*.33f,1);
            motes[i].transform.localPosition=reactor.transform.localPosition+new Vector3(Mathf.Sin(i*2+age)*.46f,t*.95f,0);
            motes[i].color=new Color(glowColor.r,glowColor.g,glowColor.b,1-t);
        }
    }
}
