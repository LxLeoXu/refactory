using System.Collections.Generic;
using UnityEngine;
using Tile = ConveyorNetwork.Tile;

internal sealed class ConveyorView
{
    sealed class Visual
    {
        public SpriteRenderer belt, arrow, port, cargo, trim, blocked;
        public int frame;
        public string id;
    }
    readonly ConveyorSystem system;
    readonly Transform root;
    readonly Dictionary<Tile,Visual> visuals = new Dictionary<Tile,Visual>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    readonly Visual ghost;
    readonly SpriteRenderer outline;

    public ConveyorView(ConveyorSystem system)
    {
        this.system=system;
        root=new GameObject("Conveyor visuals").transform;
        root.SetParent(system.baseRoom,false);
        ghost=Create();
        outline=Sprite("Placement",root,system.preview,8);
        HidePreview();
    }

    static SpriteRenderer Sprite(string name,Transform parent,Sprite image,int order)
    {
        var r=new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent,false);
        r.sprite=image;
        r.sortingOrder=order;
        return r;
    }

    Visual Create()
    {
        var v=new Visual();
        v.belt=Sprite("Belt",root,system.straight,0);
        v.arrow=Sprite("Direction",v.belt.transform,system.arrow,1);
        v.port=Sprite("Port",v.belt.transform,null,2);
        return v;
    }

    void Orient(Visual v,Vector3 position,int direction,int turn)
    {
        v.belt.sprite=turn==0?system.straight:system.corner;
        v.belt.transform.position=position;
        v.belt.transform.rotation=Quaternion.Euler(0,0,90*direction);
        v.belt.flipY=turn<0;
    }

    public void Add(Tile t)
    {
        lastPhase=-1;
        var v=Create();
        visuals.Add(t,v);
        Orient(v,system.World(t.x,t.y),t.direction,t.turn);
        Mark(t);
    }

    public void Mark(Tile t)
    {
        var v=visuals[t];
        if(t.rank.index>0)
        {
            if(!v.trim)v.trim=Sprite("Rails",v.belt.transform,null,1);
            v.trim.sprite=system.Trim(t.rank.index);
        }
        v.port.sprite=!string.IsNullOrEmpty(t.source)?system.output:
            !string.IsNullOrEmpty(t.destination)?system.input:null;
    }

    void Release(Visual v)
    {
        if (v.cargo==null) return;
        v.cargo.enabled=false;
        pool.Push(v.cargo);
        v.cargo=null;
        v.id=null;
    }

    public void Remove(Tile t)
    {
        var v=visuals[t];
        Release(v);
        Object.Destroy(v.belt.gameObject);
        visuals.Remove(t);
    }

    public void Rebuild(IReadOnlyList<Tile> tiles)
    {
        foreach (var t in new List<Tile>(visuals.Keys)) Remove(t);
        foreach (var t in tiles) Add(t);
    }

    float nextAudio;
    static Vector3 Direction(int d)=>new Vector3(ConveyorNetwork.DX[d],ConveyorNetwork.DY[d],0);
    Vector3 Position(Tile t,Visual v)
    {
        Vector3 b=v.belt.transform.position;
        if(t.fromX==t.x && t.fromY==t.y)return b;
        Vector3 a=system.World(t.fromX,t.fromY);
        var prev=system.ReadTile(t.fromX,t.fromY);
        float u=Mathf.Clamp01(t.progress);
        Vector3 diff=b-a;
        if(PolishOptions.Reduced || (t.turn==0 && (prev==null || prev.turn==0)))return a+u*diff;
        // A shared tangent at each tile center rounds a turn without extrapolating cargo.
        float size=diff.magnitude;
        Vector3 start=prev==null?diff:(Direction(prev.Entry)+Direction(prev.direction))*(size*.5f);
        Vector3 end=(Direction(t.Entry)+Direction(t.direction))*(size*.5f);
        return a+diff*(u*u*(3-2*u))+start*(u*(1-u)*(1-u))-end*(u*u*(1-u));
    }
    float lastPhase = -1;
    
    public void Draw(IReadOnlyList<Tile> tiles,float phase,bool running)
    {
        if(Time.timeScale<=0 && lastPhase>=0)return;
        lastPhase=phase;
        
        for(int i=0;i<tiles.Count;i++)
        {
            var t=tiles[i];
            var v=visuals[t];
            bool jam=t.stalled && t.quantity>0;
            if(jam && !v.blocked)
            {
                v.blocked=Sprite("Backpressure",v.belt.transform,RefactorySpriteCatalog.Load("Trim/Blocked"),4);
                v.blocked.transform.localScale=Vector3.one*.36f;
                v.blocked.transform.localPosition=new Vector3(.28f,.28f,0);
            }
            if(v.blocked){v.blocked.enabled=jam;v.blocked.transform.rotation=Quaternion.identity;}
            v.arrow.color=jam?new Color(1,.52f,.18f):!running && t.quantity>0?Color.red:Color.white;
            v.port.color=string.IsNullOrEmpty(t.source)?new Color(.65f,1,1):new Color(1,.86f,.55f);
            int frame=running && !jam && t.quantity!=0 && !PolishOptions.Reduced ? ((int)(t.progress*8))%4 : 0;
            if(running && !jam && t.quantity>0 && nextAudio<Time.time && v.belt.isVisible)
            {nextAudio=Time.time+1;GJGameMusic.Play(SoundCue.Belt,v.belt.transform.position);}
            if (frame!=v.frame)
            {
                v.frame=frame;
                v.belt.sprite=frame==0 ? (t.turn==0?system.straight:system.corner) :
                    system.frames[(frame-1)*2+(t.turn==0?0:1)];
            }
            if (t.quantity==0) { Release(v); continue; }
            if (v.cargo==null)
            {
                v.cargo=pool.Count>0?pool.Pop():Sprite("Cargo",root,null,3);
                v.cargo.enabled=true;
            }
            if (v.id!=t.item)
            {
                v.id=t.item;
                var icon=RefactorySpriteCatalog.Load("ItemIcons/"+t.item);
                if (icon==null) icon=system.crate;
                v.cargo.sprite=icon;
                v.cargo.transform.localScale=Vector3.one*(.31f/Mathf.Max(.001f,Mathf.Max(icon.bounds.size.x,icon.bounds.size.y)));
            }
            v.cargo.transform.position=Position(t,v);
        }
    }

    public void Preview(Vector3 pos,int direction,int turn,bool valid,bool occupied)
    {
        ghost.belt.gameObject.SetActive(!occupied);
        Orient(ghost,pos,direction,turn);
        ghost.belt.sortingOrder=6;
        ghost.arrow.sortingOrder=7;
        ghost.belt.color=valid?new Color(.5f,1,.8f,.8f):new Color(1,.3f,.23f,.7f);
        outline.enabled=true;
        outline.color=valid?new Color(.3f,1,.83f):new Color(1,.32f,.16f);
        ghost.arrow.color=valid?Color.white:Color.red;
        outline.transform.position=pos;
    }
    // On scene unload the preview sprites can be destroyed before ConveyorSystem.OnDisable runs.
    public void HidePreview() { if (ghost.belt) ghost.belt.gameObject.SetActive(false); if (outline) outline.enabled=false; }
    public void Dispose() { if (root!=null) Object.Destroy(root.gameObject); }
}
