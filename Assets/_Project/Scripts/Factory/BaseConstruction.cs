using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

[DefaultExecutionOrder(-700),DisallowMultipleComponent]
public sealed partial class BaseConstruction : MonoBehaviour
{
    public enum Kind { Floor, Wall, Door, Chest, Farm, Processor, Generator, Battery, Furnace, Assembler, Press, Lab = 11 }
    [Serializable] public sealed class Definition
    {
        public Kind kind;
        public string title;
        public int width,height;
        public RecipeIngredient[] cost;
        public GameObject template;
        public Sprite icon;
        public Definition(Kind k,string name,int w,int h,params RecipeIngredient[] price)
        { kind=k;title=name;width=w;height=h;cost=price; }
    }
    public static RecipeIngredient Cost(string id,int n) => new RecipeIngredient{itemId=id,amount=n};
    public static Definition[] Defaults() => new[]{
        new Definition(Kind.Floor,"Industrial foundation",1,1,Cost("iron",2),Cost("scrap",1)),
        new Definition(Kind.Wall,"Industrial wall",2,1,Cost("metal_plate",2)),
        new Definition(Kind.Door,"Sliding door",4,1,Cost("metal_plate",4),Cost("scrap",2)),
        new Definition(Kind.Chest,"Storage chest",4,4,Cost("iron",5),Cost("scrap",3)),
        new Definition(Kind.Farm,"Hydroponics",4,4,Cost("metal_plate",8),Cost("scrap",4)),
        new Definition(Kind.Processor,"Food processor",4,4,Cost("metal_plate",10),Cost("weapon_part",2)),
        new Definition(Kind.Generator,"Basic generator",4,4,Cost("metal_plate",12),Cost("scrap",5)),
        new Definition(Kind.Battery,"Basic battery",3,3,Cost("metal_plate",6),Cost("crystal",3)),
        new Definition(Kind.Furnace,"Furnace",4,4,Cost("metal_plate",6),Cost("scrap",3)),
        new Definition(Kind.Assembler,"Assembler",4,4,Cost("metal_plate",8),Cost("weapon_part",1)),
        new Definition(Kind.Press,"Armor press",4,4,Cost("metal_plate",10),Cost("scrap",4))};
    [Serializable] public sealed class Zone
    {
        public string title;
        [Range(12,48)] public int depth;
        public RecipeIngredient[] cost;
        public BoxCollider2D wall;
        public Zone(string name,int size,int price)
        { title=name;depth=size;cost=new[]{Cost("metal_plate",price),Cost("scrap",price)}; }
    }
    [Serializable] public sealed class Starter
    {
        public GameObject obj;
        public string key;
        public Kind kind;
    }
    [Serializable] public sealed class Record
    {
        public string id;
        public Kind kind;
        public int x,y,turn;
        public bool original,online;
        public RecipeIngredient[] refund;
        public List<BaseStorageChest.StoredStack> stacks;
    }
    [Serializable] public sealed class Layout
    {
        public int schema=1, zones;
        public List<Record> parts=new List<Record>();
    }
    public RefactorySaveV030 save;
    public Definition[] catalog=Defaults();
    public Zone[] zones={new Zone("West / Production",24,8),new Zone("East / Logistics",24,8),new Zone("North / Annex",20,12)};
    public Starter[] starters;
    public Sprite reinforced,edge,corner,preview,marker,openDoor;
    [Range(0,100)] public int refundPercent=100;
    public CraftingSystem crafting;
    const float S=ConveyorSystem.Size;
    readonly ConstructionGrid area=new ConstructionGrid();
    Transform Room => save.conveyors.baseRoom;
    int unlocked;
    sealed class Part
    {
        public Record data;
        public GameObject obj;
        public RectInt cells;
        public BoxCollider2D door;
        public SpriteRenderer art;
    }
    readonly List<Part> parts=new List<Part>(), doors=new List<Part>();
    readonly Dictionary<Vector2Int,Part> solids=new Dictionary<Vector2Int,Part>(), floors=new Dictionary<Vector2Int,Part>();
    readonly Dictionary<string,(Vector3 position,Quaternion rotation)> homes=new Dictionary<string,(Vector3,Quaternion)>();
    FactoryMachine[] initialMachines;
    BasicBattery[] initialCells;
    internal Vector3 Home(Starter t)=>homes.TryGetValue(t.key,out var home)?home.position:t.obj.transform.position;
    public bool Contains(int x,int y) => area.Contains(x,y);
    public bool Reserved(int x,int y) => solids.ContainsKey(new Vector2Int(x,y));
    public void RegisterChests(Action<string,BaseStorageChest> add)
    {
        foreach(var p in parts) if(p.data.kind==Kind.Chest) add(p.data.id,p.obj.GetComponent<BaseStorageChest>());
    }
    public bool Check(out string issue)
    {
        issue="Missing checkpoint, camera, construction sprites or base references";
        if (!save || !save.power || !save.conveyors || !save.conveyors.baseRoom || !save.conveyors.worldCamera ||
            !save.conveyors.worldCamera.GetComponent<CameraFollow>() || !crafting || !reinforced || !edge || !corner || !preview || !marker || !openDoor) return false;
        issue="Invalid expansion zones, wall references or prices";
        if(zones==null || zones.Length!=3 || zones.Any(z=>z==null || !z.wall || !z.wall.enabled ||
            z.depth<12 || z.depth>48 || !ValidCost(z.cost)) || zones.Select(z=>z.wall).Distinct().Count()!=3) return false;
        issue="Invalid construction definition or missing template";
        if(catalog==null || catalog.Length!=(save.research?(int)Kind.Lab+1:(int)Kind.Lab)) return false;
        for(int i=0;i<catalog.Length;i++)
        {
            var d=catalog[i];
            if(d==null || (int)d.kind!=i || d.width<1 || d.height<1 || d.width>12 || d.height>12 ||
                !d.icon || !ValidCost(d.cost) || (i>=3 && d.kind!=Kind.Lab && !d.template)) return false;
            if(i>=3 && !(d.kind switch {
                Kind.Lab => d.width==4 && d.height==4 && save.research!=null,
                Kind.Chest => d.template.GetComponent<BaseStorageChest>()!=null,
                Kind.Generator => d.template.GetComponent<BasicGenerator>()!=null,
                Kind.Battery => d.template.GetComponent<BasicBattery>()!=null,
                _ => d.template.GetComponent<FactoryMachine>()!=null })) return false;
        }
        issue="Missing or duplicate starting machine IDs";
        if(starters==null || starters.Any(t=>t==null || !t.obj || string.IsNullOrEmpty(t.key)) ||
            starters.Select(t=>t.key).Distinct().Count()!=starters.Length ||
            starters.Select(t=>t.obj).Distinct().Count()!=starters.Length ||
            save.machines.Any(m=>!starters.Any(t=>t.obj==m.gameObject)) ||
            !starters.Any(t=>t.obj==save.power.generator.gameObject) ||
            save.power.batteries.Any(b=>!starters.Any(t=>t.obj==b.gameObject))) return false;
        issue="OK";return true;
    }
    internal static bool ValidCost(RecipeIngredient[] cost) => cost!=null && cost.Length>0 &&
        cost.All(i=>i!=null && !string.IsNullOrEmpty(i.itemId) && ItemDatabase.Find(i.itemId)!=null && i.amount>0 && i.amount<=100000) &&
        cost.Select(i=>i.itemId).Distinct().Count()==cost.Length;
    void Awake()
    {
        if(!Check(out var error)){Debug.LogError(error,this);enabled=false;return;}
        initialMachines=save.machines;
        initialCells=save.power.batteries;
        foreach(var t in starters)
        {
            var tr=t.obj.transform;
            homes.Add(t.key,(tr.position,tr.rotation));
            if(t.obj.TryGetComponent<FactoryMachine>(out var m)) m.constructionId=t.key;
        }
        CreateMaps();
        current=this;
    }
    void Refresh()
    {
        var machines=new List<FactoryMachine>(initialMachines);
        var cells=new List<BasicBattery>(initialCells);
        var sources=new List<BasicGenerator>();
        foreach(var p in parts)
        {
            if(p.data.original || !p.obj) continue;
            if(p.obj.TryGetComponent<FactoryMachine>(out var m))machines.Add(m);
            if(p.obj.TryGetComponent<BasicBattery>(out var b))cells.Add(b);
            if(p.obj.TryGetComponent<BasicGenerator>(out var g))sources.Add(g);
        }
        save.machines=machines.ToArray();
        save.power.batteries=cells.ToArray();
        save.power.extraGenerators=sources.ToArray();
        save.power.RefreshRoster();
        save.conveyors.RefreshPorts();
    }
    public Layout Capture()
    {
        var state=new Layout{zones=unlocked};
        foreach(var p in parts)
        {
            var r=p.data;
            if(r.kind==Kind.Generator)r.online=p.obj.GetComponent<BasicGenerator>().generating;
            if(r.kind==Kind.Chest)r.stacks=p.obj.GetComponent<BaseStorageChest>().storedItems;
            state.parts.Add(r);
        }
        return state;
    }
    public void ResetLayout()
    {
        if(initialMachines==null)return;
        if(save.research)save.research.Detach();
        foreach(var p in parts) if(p.obj && !p.data.original) RemoveObject(p.obj);
        foreach(var t in starters)
        {
            var home=homes[t.key];
            t.obj.transform.SetPositionAndRotation(home.position,home.rotation);
        }
        parts.Clear();doors.Clear();floors.Clear();solids.Clear();
        foundationMap.ClearAllTiles();
        SetZones(0);
        Refresh();
    }
    static void RemoveObject(GameObject obj){obj.SetActive(false);Destroy(obj);}
    public void Restore(Layout state,ConveyorNetwork.State belts)
    {
        if(initialMachines==null || !enabled || state==null || state.schema!=1 || state.parts==null || state.zones<0 || state.zones>7)
            throw new System.IO.InvalidDataException("Invalid construction layout");
        ResetLayout();
        SetZones(state.zones);
        var ids=new HashSet<string>();
        var tiles=new HashSet<Vector2Int>();
        if(belts?.tiles!=null) foreach(var t in belts.tiles)tiles.Add(new Vector2Int(t.x,t.y));
        foreach(var r in state.parts)
        {
            if(r==null || string.IsNullOrEmpty(r.id) || !ids.Add(r.id) || (uint)r.kind>=catalog.Length ||
                r.turn<0 || r.turn>3 || !Contains(r.x,r.y)) throw new System.IO.InvalidDataException("Invalid building");
            var d=catalog[(int)r.kind];
            var home=r.original?starters.FirstOrDefault(t=>t.key==r.id && t.kind==r.kind):null;
            if(r.original ? home==null || home.obj==save.upgrades.gameObject : (!r.id.StartsWith(Prefix(r.kind),StringComparison.Ordinal) ||
                !Guid.TryParseExact(r.id.Substring(Prefix(r.kind).Length),"N",out _) ||
                (r.refund!=null && r.refund.Length>0 && !ValidCost(r.refund))))
                throw new System.IO.InvalidDataException("Invalid building identity or refund");
            var rect=Footprint(d,r.x,r.y,r.turn);
            foreach(var q in rect.allPositionsWithin)
                if(!Contains(q.x,q.y) || ConstructionGrid.Protected(q.x,q.y) ||
                   (r.kind==Kind.Floor?floors.ContainsKey(q):solids.ContainsKey(q)||tiles.Contains(q)))
                    throw new System.IO.InvalidDataException("Overlapping construction");
            if(r.kind==Kind.Chest && (r.stacks==null || r.stacks.Any(i=>i==null || i.amount<=0 || ItemDatabase.Find(i.itemId)==null)))
                throw new System.IO.InvalidDataException("Invalid storage");
            Spawn(r,home?.obj);
        }
        Refresh();
    }
    internal static string Prefix(Kind k) => k==Kind.Chest?"chest:":"built:";
    internal static RectInt Footprint(Definition d,int x,int y,int turn) => (turn&1)==0 ?
        new RectInt(x,y,d.width,d.height):new RectInt(x,y,d.height,d.width);
    Vector3 Center(RectInt r) => Room.TransformPoint((Vector3)(r.center*S));
    void Index(Part p,bool add)
    {
        var map=p.data.kind==Kind.Floor?floors:solids;
        foreach(var q in p.cells.allPositionsWithin) if(add)map.Add(q,p);else map.Remove(q);
    }
    void Spawn(Record r,GameObject existing=null)
    {
        var d=catalog[(int)r.kind];
        var p=new Part{data=r,cells=Footprint(d,r.x,r.y,r.turn),obj=existing};
        if(r.kind==Kind.Floor) foundationMap.SetTile(new Vector3Int(r.x,r.y,0),floorTile);
        else if(r.kind==Kind.Wall || r.kind==Kind.Door)
        {
            p.obj=new GameObject(d.title);
            p.obj.transform.SetParent(Room,false);
            p.art=p.obj.AddComponent<SpriteRenderer>();p.art.sprite=d.icon;p.art.sortingOrder=3;
            var box=p.obj.AddComponent<BoxCollider2D>();box.size=new Vector2(d.width*S,d.height*S);
            if(r.kind==Kind.Door){p.door=box;doors.Add(p);}
        }
        else if(r.kind==Kind.Lab)
        {
            if(!save.research || save.research.Lab || existing)throw new System.IO.InvalidDataException("Invalid laboratory");
            p.obj=new GameObject(d.title);
            p.obj.transform.SetParent(Room,false);
            p.obj.AddComponent<SpriteRenderer>().sortingOrder=3;
            p.obj.AddComponent<BoxCollider2D>().size=new Vector2(1.86f,1.76f);
            save.research.Attach(p.obj,r.id);
        }
        else if(!existing)
        {
            p.obj=Instantiate(d.template,Room);
            MachineUpgrades.ResetClone(p.obj.transform);
            p.obj.name=d.title+" "+r.id.Substring(r.id.Length-6);
            if(p.obj.TryGetComponent<FactoryMachine>(out var m))
            {
                m.constructionId=r.id;
                m.inventory=save.inventory;m.player=save.stats.transform;m.crafting=crafting;
                m.control=new ProductionControl();
                if(m.Station!=null)m.Station.Select(m.Station.Recipes[0].id);
            }
            if(p.obj.TryGetComponent<BasicBattery>(out var b))
            { b.grid=save.power;b.batteryId=r.id;b.Restore(0,true); }
            if(p.obj.TryGetComponent<BasicGenerator>(out var g))
            { g.builtId=r.id;g.grid=save.power;g.generating=r.online; }
            if(p.obj.TryGetComponent<BaseStorageChest>(out var c))
            {
                c.storedItems=r.stacks??new List<BaseStorageChest.StoredStack>();
                c.inventory=save.inventory;c.player=save.stats.transform;
            }
        }
        if(p.obj)p.obj.transform.SetPositionAndRotation(Center(p.cells),Quaternion.Euler(0,0,-90*r.turn));
        Index(p,true);parts.Add(p);
    }
}
