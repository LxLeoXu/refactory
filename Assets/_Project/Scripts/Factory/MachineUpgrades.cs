using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Kind=TierRules.Kind;
using State=TierRules.State;

[DisallowMultipleComponent, DefaultExecutionOrder(-210)]
public sealed class MachineUpgrades : MonoBehaviour
{
    public RefactorySaveV030 save;
    public TierRules rules=new TierRules();
    public Sprite[] art;
    public const string Overlay="Tier trim (runtime)";
    ResearchTree tree;
    [Serializable] public sealed class Entry
    {
        public string id;
        public Kind kind;
        public State state;
    }
    public bool Check(out string issue)
    {
        try
        {
            if(!save || save.machineUpgrades!=this || !save.research || !save.construction || !save.power ||
                !save.conveyors || !save.power.generator || !save.inventory || art==null || art.Length!=8 || art.Any(s=>!s))
                throw new InvalidDataException("Missing Day 9-11 references or tier art");
            tree=new ResearchTree();
            JsonUtility.FromJsonOverwrite(save.research.definitions.text,tree);
            tree.Validate();
            rules.Validate(tree);
            issue="Tier costs, technologies, power and art";
            return true;
        }
        catch(Exception ex){issue=ex.Message;return false;}
    }
    void Awake(){if(!Check(out var error)){enabled=false;Debug.LogError(error,this);}}
    void OnEnable()=>RefactoryUILayout.RegisterModal(this,()=>selected!=null || closedFrame==Time.frameCount);

    sealed class Target
    {
        public string id;
        public Kind kind;
        public FactoryMachine m;
        public RefactoryRefineryV030 r;
        public BasicGenerator g;
        public BasicBattery b;
        public Component Component=>m?(Component)m:r?(Component)r:g?(Component)g:b;
        public ProductionControl Control=>m?m.control:r?r.control:null;
        public State Current=>m?m.rank:r?r.rank:g?g.rank:b.rank;
        public bool Busy=>m?m.IsProducing:r && (r.Processing || r.Queued>0);
        public string Name=>Loc.T(m?m.machineName:kind.ToString());
        public void Set(State state)
        {
            if(m)m.rank=state;else if(r)r.rank=state;else if(g)g.rank=state;else b.rank=state;
            if(state.stats!=null && Control!=null)
            {
                Control.inputCapacity=state.stats.input;
                Control.outputCapacity=state.stats.output;
            }
        }
        public string Stats(TierRules.Level level)
        {
            if(g)return $"{level?.generator??g.output:0.#} PU";
            if(b)return $"{level?.capacity??b.tier.capacity:0.#} EU   /   +{level?.rate??b.tier.chargeLimit:0.#}   -{level?.rate??b.tier.dischargeLimit:0.#} PU";
            float draw=(m?m.BaseDemand:r.powerUnits)*(level?.demand??1);
            return $"{level?.speed??1:0.##}x speed    {draw:0.##} PU    IN {level?.input??Control.inputCapacity}   OUT {level?.output??Control.outputCapacity}";
        }
    }
    IEnumerable<Target> Roster()
    {
        foreach(var m in save.machines)
        {
            Kind kind;
            if(m.Station is HydroponicStation)kind=Kind.Farm;
            else if(m.Station is FoodProcessor)kind=Kind.Processor;
            else if(m.recipeId=="metal_plate_recipe")kind=Kind.Furnace;
            else if(m.recipeId=="weapon_part_recipe")kind=Kind.Assembler;
            else if(m.recipeId=="armor_plate_recipe")kind=Kind.Press;
            else continue;
            yield return new Target{m=m,kind=kind,id="m/"+RefactorySaveV030.MachineKey(m)};
        }
        if(save.refinery)yield return new Target{r=save.refinery,id="refinery",kind=Kind.Refinery};
        yield return new Target{g=save.power.generator,id="main",kind=Kind.Generator};
        foreach(var g in save.power.extraGenerators)yield return new Target{g=g,id="g/"+g.builtId,kind=Kind.Generator};
        foreach(var b in save.power.batteries)yield return new Target{b=b,id="b/"+b.batteryId,kind=Kind.Battery};
    }
    public List<Entry> Capture()=>Roster().Where(t=>t.Current.index>0)
        .Select(t=>new Entry{id=t.id,kind=t.kind,state=t.Current}).ToList();

    public void Read(List<Entry> entries,ResearchTree.State research,ConveyorNetwork.State network,bool apply)
    {
        var roster=Roster().ToDictionary(t=>t.id);
        var seen=new HashSet<string>();
        if(entries!=null)foreach(var e in entries)
        {
            if(e==null || string.IsNullOrEmpty(e.id) || !seen.Add(e.id) || !roster.TryGetValue(e.id,out var t) ||
               t.kind!=e.kind || e.state==null || e.state.index==0)throw new InvalidDataException("Invalid upgraded machine");
            e.state.Bind(rules,t.kind,research?.completed);
        }
        if(network?.tiles!=null)foreach(var tile in network.tiles)
        {
            if(tile==null)throw new InvalidDataException("Missing belt");
            tile.rank??=new State();
            tile.rank.Bind(rules,Kind.Belt,research?.completed);
        }
        if(!apply)return;
        foreach(var t in roster.Values)if(!seen.Contains(t.id))t.Set(new State());
        if(entries!=null)foreach(var e in entries)roster[e.id].Set(e.state);
        foreach(var t in roster.Values)Decorate(t);
    }

    void Decorate(Target t)
    {
        var root=t.Component.transform;
        var child=root.Find(Overlay);
        if(t.Current.index==0){if(child)child.gameObject.SetActive(false);return;}
        if(!child)
        {
            child=new GameObject(Overlay).transform;
            child.SetParent(root,false);
            var trim=child.gameObject.AddComponent<SpriteRenderer>();
            var original=root.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(s=>s!=trim && s.sprite)??trim;
            trim.sortingLayerID=original.sortingLayerID;
            trim.sortingOrder=Math.Max(4,original.sortingOrder+1);
            var bounds=original.sprite?original.sprite.bounds.size:Vector3.one;
            float size=Mathf.Min(2,Mathf.Max(.55f,Mathf.Max(bounds.x,bounds.y)*Mathf.Abs(original.transform.lossyScale.x)));
            child.localScale=new Vector3(size/(2*Mathf.Max(.001f,Mathf.Abs(root.lossyScale.x))),
                size/(2*Mathf.Max(.001f,Mathf.Abs(root.lossyScale.y))),1);
            if(original!=trim)child.position=original.bounds.center;
        }
        child.gameObject.SetActive(true);
        child.GetComponent<SpriteRenderer>().sprite=art[t.Current.index-1];
    }
    public static void ResetClone(Transform root)
    {
        var trim=root.Find(Overlay);
        if(trim)trim.gameObject.SetActive(false);
    }
    Vector2 priceScroll;
    Target selected;
    int closedFrame=-1;
    void Close(){selected=null;closedFrame=Time.frameCount;}
    void Update()
    {
        var kb=Keyboard.current;
        if(!save || kb==null || !save.playerController.isActiveAndEnabled || save.runManager.IsInDungeon ||
            save.stats.IsDead || !RefactoryUILayout.CanDraw(this) || FactoryAutomationPanel.HandlesInput || ConveyorSystem.HandlesInput)
        {if(selected!=null)Close();return;}
        var pos=save.stats.transform.position;
        if(selected!=null)
        {
            if(!selected.Component || Vector2.Distance(pos,selected.Component.transform.position)>2.6f ||
                kb.escapeKey.wasPressedThisFrame || kb.hKey.wasPressedThisFrame)Close();
            return;
        }
        if(!kb.hKey.wasPressedThisFrame)return;
        float best=2.6f;
        foreach(var t in Roster())
        {
            float d=Vector2.Distance(pos,t.Component.transform.position);
            if(d<best){best=d;selected=t;}
        }
        priceScroll=Vector2.zero;
        if(selected==null)GameplayFeedback.Show(Loc.T("Move closer to a machine"));
    }
    void OnGUI()
    {
        var t=selected;
        if(t==null || !t.Component || !RefactoryUILayout.CanDraw(this))return;
        using(RefactoryUILayout.Begin(this))
        {
            GUI.BeginGroup(RefactoryUILayout.Centered(620,430));
            var state=t.Current;
            int next=state.index+1;
            var level=rules.Get(next);
            GUI.Box(new Rect(0,0,620,430),"");
            var style=new GUIStyle(GUI.skin.label){fontSize=17};
            void Line(float y,string text)=>GUI.Label(new Rect(34,y,560,30),text,style);
            GUI.DrawTexture(new Rect(26,18,32,32),art[7].texture);
            GUI.DrawTexture(new Rect(534,18,40,40),art[4+state.index].texture);
            Line(22,"       "+t.Name+"     /     Tier "+state.Name);
            Line(74,Loc.T("Now      ")+t.Stats(state.stats));
            if(level!=null)
            {
                GUI.color=next==1?Color.cyan:new Color(.83f,.65f,1);
                Line(108,"Tier "+TierRules.Label(next)+"     "+t.Stats(level));
                GUI.color=Color.white;
                string tech=TierRules.Tech(t.kind,next);
                Line(154,Loc.T(tree.Find(tech).title)+(save.research.IsResearched(tech)?Loc.T("   /   unlocked"):Loc.T("   /   locked")));
                priceScroll=GUI.BeginScrollView(new Rect(30,190,560,100),priceScroll,
                    new Rect(0,0,530,Math.Max(96,29*rules.PriceFor(t.kind,next).Length)));
                float y=0;
                foreach(var c in rules.PriceFor(t.kind,next))
                {
                    GUI.Label(new Rect(4,y,520,28),ItemDatabase.DisplayName(c.itemId)+"     "+save.inventory.GetItemCount(c.itemId)+" / "+c.amount,style);
                    y+=29;
                }
                GUI.EndScrollView();
                string blocked=rules.Block(state,t.kind,next,t.Busy,save.research.IsResearched,save.inventory);
                if(t.b && t.b.ExactEnergy>level.capacity)blocked=Loc.T("Discharge battery first");
                if(t.Control!=null && ((t.m?t.m.Inbox:t.r.Inbox).Total>level.input ||
                   (t.m?t.m.AvailableOutput:t.r.AvailableOutput)>level.output))blocked=Loc.T("Empty buffers first");
                Line(300,Loc.T(blocked)??Loc.T("Ready to upgrade"));
                GUI.enabled=blocked==null;
                if(GUI.Button(new Rect(34,354,320,46),Loc.T("Upgrade to Tier ")+TierRules.Label(next)) &&
                    rules.Buy(state,t.kind,next,t.Busy,save.research.IsResearched,save.inventory,()=>t.Set(state)))
                {
                    RefactorySaveV030.MarkChanged();
        GJGameMusic.Play(SoundCue.Upgrade);
        save.power.PreviewAllocation();
                    Decorate(t);
                }
                GUI.enabled=true;
            }
            else Line(155,Loc.T("Maximum tier"));
            if(GUI.Button(new Rect(380,354,200,46),Loc.T("Close   /   H   Esc")))Close();
            GUI.EndGroup();
        }
    }
}
