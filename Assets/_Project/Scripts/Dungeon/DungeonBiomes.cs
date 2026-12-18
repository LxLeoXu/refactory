using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Profile=BiomeCatalog.Profile;

[DisallowMultipleComponent,RequireComponent(typeof(DungeonGenerator))]
public sealed class DungeonBiomes : MonoBehaviour
{
    public TextAsset definitions;
    public RunManager run;
    public EnemyExpansion expansion;
    public AudioClip industrialLoop, crystalLoop;
    public Profile Active {get;private set;}
    BiomeCatalog catalog;
    DungeonGenerator generator;
    
    bool open;
    int closed=-1;
    public bool Choosing=>open;
    public static Sprite Art(string key)=>RefactorySpriteCatalog.Load("Biomes/"+key);
    public bool Check(out string result)
    {
        try
        {
            generator=GetComponent<DungeonGenerator>();
            if(!run || run.dungeon!=generator || !expansion || !expansion.isActiveAndEnabled ||
                expansion.gameObject!=gameObject || !definitions || !run.playerStats || !run.player)
                throw new InvalidOperationException("Missing biome, player, enemy or run references");
            var list=JsonUtility.FromJson<BiomeCatalog>(definitions.text);
            list.Validate(id=>ItemDatabase.Find(id)!=null,key=>Art(key)!=null);
            foreach(var p in list.biomes)
                if(!ColorUtility.TryParseHtmlString(p.ambient,out _) || !ColorUtility.TryParseHtmlString(p.glow,out _))
                    throw new InvalidOperationException("Invalid biome colors");
            foreach(string k in new[]{"Cluster","Container","Opened","Dormant","Warning","Active","Glow","Mote"})
                if(!Art(k))throw new InvalidOperationException("Missing Biomes/"+k);
            foreach(string id in new[]{"crystal_shard","charged_crystal","ancient_circuit","unstable_core"})
                if(ItemDatabase.Find(id)==null || !RefactorySpriteCatalog.Load("ItemIcons/"+id))
                    throw new InvalidOperationException("Missing item or icon "+id);
            catalog=list;
            result="Two biomes, room mappings, enemy weights, environment, loot and icons";
            return true;
        }
        catch(Exception ex){result=ex.Message;return false;}
    }
    void Awake()
    {
        if(!Check(out var error)){enabled=false;Debug.LogError(error,this);return;}
    }
    void OnEnable()=>RefactoryUILayout.RegisterModal(this,()=>open || closed==Time.frameCount);
    public void Show()
    {
        if(!run.IsInDungeon && !run.playerStats.IsDead && RefactoryUILayout.CanDraw(this))open=true;
    }
    void Close(){open=false;closed=Time.frameCount;}
    void Update()
    {
        if(!open)return;
        if(!RefactoryUILayout.CanDraw(this) || run.IsInDungeon || run.playerStats.IsDead ||
           (Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame))Close();
    }
    internal bool Select(string id)
    {
        var choice=catalog.Find(id);
        if(!open || choice==null || !choice.Available(generator.NextLevel) || run.IsInDungeon ||
           run.playerStats.IsDead || !RefactoryUILayout.CanDraw(this) || expansion.Roster==null)return false;
        choice.roster=choice.Customize(expansion.Roster);
        Active=choice;Close();
        return true;
    }
    public void EndRun()
    {
        Active=null;open=false;
        
    }
    void OnGUI()
    {
        if(!open || !RefactoryUILayout.CanDraw(this))return;
        using(RefactoryUILayout.Begin(this))
        {
            var title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold};
            var text=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true};
            GUI.BeginGroup(RefactoryUILayout.Centered(894,460));
            GUI.Box(new Rect(0,0,894,460),"");
            GUI.Label(new Rect(25,18,710,38),Loc.T("EXPEDITION    /    Difficulty ")+generator.NextLevel,title);
            if(GUI.Button(new Rect(743,17,125,34),Loc.T("Cancel   Esc")))Close();
            for(int i=0;i<catalog.biomes.Length;i++)
            {
                var p=catalog.biomes[i];
                float x=24+i*432;
                bool ready=p.Available(generator.NextLevel);
                GUI.Box(new Rect(x,69,412,367),"");
                GUI.color=i==0?new Color(.98f,.7f,.31f):new Color(.53f,.93f,1);
                GUI.DrawTexture(new Rect(x,69,412,3),Texture2D.whiteTexture);
                GUI.Label(new Rect(x+92,92,310,34),Loc.T(p.title),title);
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(x+18,86,60,60),Art(p.icon).texture);
                GUI.Label(new Rect(x+92,122,310,28),Loc.T("Recommended difficulty ")+p.recommended,text);
                GUI.Label(new Rect(x+22,167,368,82),Loc.T(p.description),text);
                GUI.Label(new Rect(x+22,253,368,87),Loc.T("Resources")+"\n"+Loc.T(p.resources),text);
                GUI.enabled=ready;
                if(GUI.Button(new Rect(x+22,358,368,52),ready?Loc.T("AVAILABLE    /    Start expedition"):Loc.T("LOCKED    /    Difficulty ")+p.minimum))
                    run.Depart(p.id);
                GUI.enabled=true;
            }
            GUI.EndGroup();
        }
    }
}
