using System;
using UnityEngine;

[DisallowMultipleComponent,RequireComponent(typeof(DungeonGenerator))]
public sealed class BossExpansion : MonoBehaviour
{
    public RefactorySaveV030 save;
    public DungeonBiomes biomes;
    public RefactoryCombatFeelV030 feedback;
    public OvermindRules rules=new OvermindRules();
    public AudioClip encounter,transition,energy,defeat,collect;
    [Range(0,.15f)]public float shake=.055f;
    
    public static readonly string[] Keys={"Dormant","Active","Shift","Overload","Hit","Down","Offline",
        "Module","Pylon","Lane","LiveLane","Zone","Field","Portrait","Cache","Empty","I","II","III"};
    public static Sprite Art(string key)=>RefactorySpriteCatalog.Load("Overmind/"+key);
    public bool Check(out string result)
    {
        try
        {
            var generator = GetComponent<DungeonGenerator>();
            if (!save || !save.stats || !save.runManager || !save.inventory || !save.rewards)
                throw new InvalidOperationException("Boss Expansion: missing checkpoint, player, run, inventory or rewards reference");
            if (!generator || save.dungeon != generator)
                throw new InvalidOperationException("Boss Expansion: checkpoint points to a different DungeonGenerator");
            if (!save.research || !save.research.isActiveAndEnabled)
                throw new InvalidOperationException("Boss Expansion: ResearchManager is missing or disabled");
            if (!biomes || !biomes.isActiveAndEnabled || biomes.gameObject != gameObject || biomes.run != save.runManager || !biomes.definitions)
                throw new InvalidOperationException("Boss Expansion: DungeonBiomes is missing, disabled or linked to another run");
            if (!biomes.expansion || !biomes.expansion.isActiveAndEnabled || !biomes.expansion.template || !biomes.expansion.definitions)
                throw new InvalidOperationException("Boss Expansion: EnemyExpansion roster or template is unavailable");
            if (!generator.bossPrefab)
                throw new InvalidOperationException("Boss Expansion: DungeonGenerator has no legacy boss prefab");
            if(JsonUtility.FromJson<BiomeCatalog>(biomes.definitions.text).Find("crystal_infestation")==null ||
               !Array.Exists(JsonUtility.FromJson<EnemyRoster>(biomes.expansion.definitions.text).enemies,d=>d.id=="drone"))
                throw new InvalidOperationException("Crystal biome or support drone missing");
            rules.Validate(id=>ItemDatabase.Find(id)!=null);
            foreach(string k in Keys)if(!Art(k))throw new InvalidOperationException("Missing Overmind/"+k);
            if(!DungeonBiomes.Art("Equipment"))throw new InvalidOperationException("Missing lab equipment");
            result="Crystal Overmind, three phases, drone, rewards and art";
            return true;
        }
        catch(Exception ex){result=ex.Message;return false;}
    }
    // Validate after the biome and enemy components finish initializing.
    void Start()
    {
        if(!Check(out var error)){enabled=false;Debug.LogError(error,this);return;}
    }
    public void Cue(AudioClip clip,SoundCue cue)=>GJGameMusic.Play(cue,null,clip);
    public void Pulse()
    {
        if(feedback && feedback.isActiveAndEnabled && feedback.cameraShake && shake>0 && save.runManager.cameraFollow)
            save.runManager.cameraFollow.Shake(.09f,Mathf.Min(feedback.shakeMagnitude,shake));
    }
    public void Prepare(Room arena,int level)
    {
        arena.Overmind=this;arena.BossLevel=level;
        Vector2 extent=arena.Size*.5f-Vector2.one*2.15f;
        for(int i=0;i<4;i++)
        {
            var sr=new GameObject("Core stabilizer").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(arena.transform,false);
            sr.transform.localPosition=new Vector2((i%2==0?1:-1)*extent.x,(i<2?1:-1)*extent.y);
            sr.sprite=i%3==0?Art("Pylon"):DungeonBiomes.Art("Equipment");
            sr.sortingOrder=0;
        }
    }
    public GameObject Spawn(Room arena)
    {
        var obj=new GameObject(rules.title);
        obj.transform.SetParent(arena.transform,false);
        var sr=obj.AddComponent<SpriteRenderer>();
        sr.sprite=Art("Dormant");sr.sortingOrder=4;
        var body=obj.AddComponent<Rigidbody2D>();
        body.constraints=RigidbodyConstraints2D.FreezeAll;
        obj.AddComponent<CircleCollider2D>().radius=1.42f;
        obj.AddComponent<GJForgeHeartBoss>().BindOvermind(this,arena.BossLevel);
        return obj;
    }
    public void Victory(Room arena)
    {
        if(arena.Prizes!=null || save.stats.IsDead || !save.runManager.IsInDungeon)return;
        var prizes=arena.Prizes=new OvermindRules.Cache();
        prizes.Win(rules,save.overmindHistory,UnityEngine.Random.Range,save.research.AwardBoss);
        Cue(defeat,SoundCue.Victory);
        arena.GetComponent<DungeonRoomExtras>().RevealCoreCache();
        GameplayFeedback.Show(Loc.T(rules.title)+"   /   +"+rules.points+" RP");
    }
}
