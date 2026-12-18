using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Tile = ConveyorNetwork.Tile;

[DefaultExecutionOrder(-400), DisallowMultipleComponent]
public sealed class ConveyorSystem : MonoBehaviour, IFactoryLoad, ConveyorNetwork.IPorts
{
    public RefactorySaveV030 checkpoint;
    public bool decorateWalls=true;
        public Transform baseRoom;
    public Camera worldCamera;
    [Range(.1f,20)] public float tilesPerSecond = 2;
    [Range(1,20)] public int sourceSpacing = 2;
    [Min(0)] public int scrapCost = 1;
    [Min(0)] public float powerPerTile = .5f;
    public int priority = -10;
    public Sprite straight, corner, arrow, input, output, preview, crate;
    public Sprite[] frames;
    public const float Size = .5f;
    public int Priority => priority;
    public bool Supplied { get; set; }
    public bool RequestingPower => isActiveAndEnabled && Active > 0;
    public float DemandUnits => Active>0 ? network.ActivePower : 0;
    int targetTier=1;
    public Sprite Trim(int index)=>checkpoint.machineUpgrades && index>0?checkpoint.machineUpgrades.art[index+1]:null;
    int activeFrame = -1, activeCount;
    int Active
    {
        get
        {
            if (activeFrame != Time.frameCount)
            {
                activeCount = network.ActiveTiles(Mathf.Max(0,powerPerTile));
                activeFrame = Time.frameCount;
            }
            return activeCount;
        }
    }

    sealed class Port
    {
        public string id;
        public Transform at;
        public ConveyorInbox inbox;
        public FactoryMachine machine;
        public RefactoryRefineryV030 refinery;
        public BaseStorageChest storage;
    }

    readonly Dictionary<string,Port> ports = new Dictionary<string,Port>(StringComparer.Ordinal);
    ConveyorNetwork network;
    ConveyorView view;
    bool building;
    static ConveyorSystem current;
    int exitFrame = -1;
    public static bool HandlesInput => BaseConstruction.HandlesInput || current != null && current.isActiveAndEnabled &&
        (current.building || current.exitFrame == Time.frameCount);
    int direction, turn;
    string message = "";
    float until;
    Vector2Int cursor;
    bool valid;
    Port nearby;

    void Awake()
    {
        current = this;
        network = new ConveyorNetwork(this);
        view = new ConveyorView(this);
        if(decorateWalls && baseRoom)IndustrialTrim.Base(baseRoom);
        RefreshPorts();
    }

    internal ConveyorNetwork.Tile ReadTile(int x,int y)=>network.At(x,y);
        public bool Occupied(int x,int y) => network.At(x,y)!=null;
    public void RefreshPorts()
    {
        ports.Clear();
        activeFrame=-1;
        checkpoint.construction?.RegisterChests((key,storage) =>
            ports.Add(key,new Port { id=key, at=storage.transform, storage=storage }));
        foreach (var m in checkpoint.machines)
        {
            string key = RefactorySaveV030.MachineKey(m);
            ports.Add(key,new Port { id=key, at=m.transform, machine=m, inbox=m.Inbox });
        }
        var r = checkpoint.refinery;
        if (r != null) ports.Add("refinery", new Port {id="refinery", at=r.transform, refinery=r, inbox=r.Inbox});
        ports.Add("storage",new Port {id="storage", at=checkpoint.storage.transform, storage=checkpoint.storage});
    }

    public void DisconnectInvalid(string id)
    {
        ports.TryGetValue(id,out var p);
        network.DisconnectInvalid(id, tile=>p!=null && Vector2.Distance(World(tile.x,tile.y),p.at.position)<=2.05f, view.Mark);
        activeFrame=-1;
    }

    public long Delivered => network?.Delivered ?? 0;
    public bool HasOutput(string key,string filter)
    {
        var p = ports[key];
        if (p.storage != null) return p.storage.BeltItem(filter,false) != null;
        return p.machine != null ? p.machine.CanExtract : p.refinery.HasBeltOutput;
    }
    public string Take(string key,string filter)
    {
        var p = ports[key];
        if (p.storage != null) return p.storage.BeltItem(filter,true);
        return p.machine != null ? p.machine.TakeBeltOutput() : p.refinery.TakeBeltOutput();
    }
    public bool Accept(string key, string id, bool commit)
    {
        var p = ports[key];
        if (p.storage != null) return p.storage.ReceiveBeltItem(id,commit);
        if (p.machine != null) return p.machine.ReceiveBeltItem(id,commit);
        return p.refinery.ReceiveBeltItem(id,commit);
    }

    public ConveyorNetwork.State Capture()
    {
        var s = network.Capture();
        foreach (var p in ports.Values)
            if (p.inbox != null)
                foreach (var pair in p.inbox.items)
                    s.inputs.Add(new ConveyorNetwork.Buffer {key=p.id,item=pair.Key,amount=pair.Value});
        return s;
    }

    public void Validate(ConveyorNetwork.State s) =>
        ConveyorNetwork.Validate(s,Inside,(key,x,y)=>ports.ContainsKey(key) && Vector2.Distance(World(x,y),ports[key].at.position)<=2.05f,
            key=>!string.IsNullOrEmpty(key) && ports.TryGetValue(key,out var p) && p.inbox!=null);

    public void Restore(ConveyorNetwork.State s)
    {
        network.Restore(s);
        foreach (var p in ports.Values) p.inbox?.items.Clear();
        if (s != null) foreach (var input in s.inputs) ports[input.key].inbox.items.Add(input.item,input.amount);
        view.Rebuild(network.Tiles);
        activeFrame = -1;
    }

    // Half-tile centres between the existing inner wall faces (-9..9, -11..5).
    bool Inside(int x,int y) => checkpoint.construction != null ? checkpoint.construction.Contains(x,y) :
        x >= -18 && x < 18 && y >= -22 && y < 10;
    public Vector3 World(int x,int y) => baseRoom.TransformPoint(new Vector3((x+.5f)*Size,(y+.5f)*Size,0));

    bool Free(int x,int y)
    {
        if (!Inside(x,y) || network.At(x,y)!=null || (checkpoint.construction && checkpoint.construction.Reserved(x,y))) return false;
        Vector3 point = World(x,y);
        if (Physics2D.OverlapBox(point, Vector2.one * (Size-.015f),0) != null) return false;
        foreach (var p in ports.Values)
            if (Vector2.Distance(p.at.position,point)<1.17f) return false;
        return true;
    }

    Port Closest(Vector3 point)
    {
        Port best = null;
        float range = 2.05f;
        foreach (var p in ports.Values)
        {
            float distance = Vector2.Distance(point,p.at.position);
            if (distance < range) { range = distance; best = p; }
        }
        return best;
    }

    void Note(string text) { message = text; until = Time.unscaledTime+2; }
    void Exit()
    {
        RefactorySaveV030.MarkChanged();
        building=false;
        exitFrame=Time.frameCount;
        view.HidePreview();
    }

    void Update()
    {
        if (Time.timeScale <= 0) { if (building) Exit(); return; }
        if (Supplied && Active > 0) network.Advance(Time.deltaTime,Mathf.Clamp(tilesPerSecond,.1f,20),Mathf.Clamp(sourceSpacing,1,20));
        if (BaseConstruction.HandlesInput) { if (building) Exit(); return; }
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb==null || mouse==null || checkpoint.runManager.IsInDungeon || checkpoint.stats.IsDead ||
            !checkpoint.playerController.isActiveAndEnabled || !RefactoryUILayout.CanDraw(this))
        {
            if (building) Exit();
            return;
        }
        if (building && (kb.escapeKey.wasPressedThisFrame || kb.vKey.wasPressedThisFrame)) { Exit(); return; }
        if (!building && kb.vKey.wasPressedThisFrame) building=true;
        if (!building) return;
        bool edit=kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        if (!edit && kb.rKey.wasPressedThisFrame) direction=(direction+3)%4;
        if (!edit && kb.tKey.wasPressedThisFrame) turn=turn==0?1:turn==1?-1:0;
        var pixel = mouse.position.ReadValue();
        var point = baseRoom.InverseTransformPoint(worldCamera.ScreenToWorldPoint(
            new Vector3(pixel.x,pixel.y,Mathf.Abs(worldCamera.transform.position.z-baseRoom.position.z))));
        cursor = new Vector2Int(Mathf.FloorToInt(point.x/Size),Mathf.FloorToInt(point.y/Size));
        int x=cursor.x, y=cursor.y;
        nearby=Closest(World(x,y));
        var tile=network.At(x,y);
        valid=Free(x,y);
        if (pixel.y > Screen.height - 128*RefactoryUILayout.Scale || !worldCamera.pixelRect.Contains(pixel))
        {
            view.HidePreview();
            return;
        }
        var inv=checkpoint.inventory;
        int cost=Mathf.Max(0,scrapCost);
        bool canBuy=cost==0 || inv.HasItem("scrap",cost);
        var tiers=checkpoint.machineUpgrades;
        if(tiers && kb.hKey.wasPressedThisFrame)targetTier=3-targetTier;
        if(tiers && tile!=null && edit && mouse.leftButton.wasPressedThisFrame)
        {
            var state=tile.rank;
            var kind=TierRules.Kind.Belt;
            string issue=tiers.rules.Block(state,kind,targetTier,false,checkpoint.research.IsResearched,inv);
            if(issue!=null)Note(issue);
            else if(tiers.rules.Buy(state,kind,targetTier,false,checkpoint.research.IsResearched,inv,()=>activeFrame=-1))
            {
                view.Mark(tile);
            RefactorySaveV030.MarkChanged();
            GJGameMusic.Play(SoundCue.Upgrade);
                Note("Belt "+state.Name);
            }
        }
        else if (edit && tile!=null && (kb.rKey.wasPressedThisFrame || kb.tKey.wasPressedThisFrame))
        {
            if (tile.quantity>0) Note("Najprv uvolni obsadeny pas");
            else
            {
                if (kb.rKey.wasPressedThisFrame) tile.direction=(tile.direction+3)%4;
                if (kb.tKey.wasPressedThisFrame) tile.turn=tile.turn==0?1:tile.turn==1?-1:0;
                view.Remove(tile);
                view.Add(tile);
            }
        }
        else if (mouse.leftButton.wasPressedThisFrame && valid)
        {
            if (cost==0 || inv.RemoveItem("scrap",cost))
            {
                tile=new Tile{x=x,y=y,direction=direction,turn=turn,paid=cost,fromX=x,fromY=y};
                network.Add(tile);
                GJGameMusic.Play(SoundCue.Build);
                view.Add(tile);
            }
            else {GJGameMusic.Play(SoundCue.Invalid);Note("Chyba scrap");}
        }
        else if (tile!=null && mouse.rightButton.wasPressedThisFrame)
        {
            if (network.Remove(tile,inv)) { view.Remove(tile); tile=null; }
            else Note("Uvolni miesto v batohu. Pas aj naklad zostali na mieste.");
        }
        else if (tile!=null && (kb.iKey.wasPressedThisFrame || kb.oKey.wasPressedThisFrame))
        {
            bool outgoing=kb.oKey.wasPressedThisFrame;
            string old=outgoing?tile.source:tile.destination;
            string key=string.IsNullOrEmpty(old)?nearby?.id:null;
            if (key==null && string.IsNullOrEmpty(old)) Note("Presun kurzor na pas vedla stroja");
            else
            {
                tile.filter=null;
                if (outgoing) { tile.source=key; tile.destination=null; }
                else { tile.destination=key; tile.source=null; }
                view.Mark(tile);
            RefactorySaveV030.MarkChanged();
            GJGameMusic.Play(SoundCue.Upgrade);
                Note(key==null?"Odpojene":(outgoing?"Zo stroja: ":"Do stroja: ")+ports[key].at.name);
            }
        }
        else if (tile!=null && !string.IsNullOrEmpty(tile.source) && ports[tile.source].storage && kb.fKey.wasPressedThisFrame)
        {
            tile.filter=ports[tile.source].storage.NextFilter(tile.filter);
            RefactorySaveV030.MarkChanged();
            Note("Filter: "+(string.IsNullOrEmpty(tile.filter)?"Vsetko":ItemDatabase.DisplayName(tile.filter)));
        }
        else if (kb.xKey.wasPressedThisFrame && nearby?.inbox!=null)
        {
            Note(nearby.inbox.Recover(inv) ? "Vstup vyzdvihnuty" : "Vstup prazdny alebo plny batoh");
        }
        view.Preview(World(x,y),direction,turn,valid && canBuy,tile!=null);
    }

    void LateUpdate() => view.Draw(network.Tiles,network.Phase, Supplied && Time.timeScale>0);

    void OnGUI()
    {
        if (!building || !RefactoryUILayout.CanDraw(this)) return;
        using (RefactoryUILayout.Begin(this))
        {
            float x=(RefactoryUILayout.Width-790)/2;
            GUI.Box(new Rect(x,6,790,118),Loc.T("PAS  /  ")+scrapCost+Loc.T(" scrap     LMB poloz    RMB odstran    R otoc    T tvar    Shift uprav    V / Esc koniec"));
            GUI.Label(new Rect(x+20,32,755,23),Loc.T("O zo stroja / skladu     I do stroja / skladu     F filter skladu    X vybrat vstup"));
            var tile=network.At(cursor.x,cursor.y);
            var tiers=checkpoint.machineUpgrades;
            if(tiers)
            {
                string price="";
                foreach(var c in tiers.rules.PriceFor(TierRules.Kind.Belt,targetTier))
                    price+="   "+c.itemId+" "+checkpoint.inventory.GetItemCount(c.itemId)+"/"+c.amount;
                var level=tiers.rules.Get(targetTier);
                GUI.Label(new Rect(x+20,85,755,24),$"Belt {tile?.rank.Name??"I"}    H select {TierRules.Label(targetTier)}    Shift + LMB upgrade    {level.beltSpeed} tiles/s   {level.beltPower} PU   Logistics {TierRules.Label(targetTier)}"+price);
            }
            string key=tile?.source;
            if (string.IsNullOrEmpty(key)) key=tile?.destination;
            string info=string.IsNullOrEmpty(key)?nearby?.at.name:
                (string.IsNullOrEmpty(tile.source)?Loc.T("Do: "):Loc.T("Z: "))+ports[key].at.name;
            if (!string.IsNullOrEmpty(tile?.filter)) info+=" / "+ItemDatabase.DisplayName(tile.filter);
            GUI.Label(new Rect(x+20,58,755,24),Time.unscaledTime<until?message:
                $"{network.Tiles.Count} ks   |   {DemandUnits:0.#} PU   {(Active>0&&!Supplied?Loc.T("BEZ PRUDU"):"")}   {info}   "+
                (tile?.quantity==1?ItemDatabase.DisplayName(tile.item):""));
        }
    }

    void OnDisable() { building=false; view?.HidePreview(); }
    void OnDestroy() { if (current==this) current=null; view?.Dispose(); }
}
