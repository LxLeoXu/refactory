using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class BaseConstruction
{
    static Dictionary<string,int> Prices(RecipeIngredient[] costs) =>
        costs.ToDictionary(i=>i.itemId,i=>i.amount,StringComparer.Ordinal);
    bool Affordable(RecipeIngredient[] costs)
    {
        foreach(var c in costs) if(!save.inventory.HasItem(c.itemId,c.amount))return false;
        return true;
    }
    void Unlock(int i)
    {
        int flag=1<<i;
        if((unlocked&flag)!=0)return;
        if(!save.inventory.TryBuildExchange(Prices(zones[i].cost),new Dictionary<string,int>(),
            ()=>{SetZones(unlocked|flag);return true;})) Note(Loc.T("Not enough materials"));
        else Note("Zone opened");
    }
    Part At(Vector2Int cell)
    {
        if(solids.TryGetValue(cell,out var p))return p;
        Vector2 world=save.conveyors.World(cell.x,cell.y);
        foreach(var t in starters)
        {
            if(Vector2.Distance(t.obj.transform.position,world)>1.05f || parts.Any(a=>a.obj==t.obj))continue;
            return new Part {obj=t.obj,data=new Record{id=t.key,original=true,kind=t.kind}};
        }
        floors.TryGetValue(cell,out p);
        return p;
    }
    bool IsMovable(Part p)
    {
        if(p==null || !p.obj || p.data.kind==Kind.Wall || p.data.kind==Kind.Door)return false;
        return p.obj!=save.upgrades.gameObject &&
            (!p.obj.TryGetComponent<FactoryMachine>(out var machine) || machine.recipeId!="weapon_upgrade_recipe");
    }
    void SelectMove()
    {
        var p=At(cursor);
        if(!IsMovable(p)){Note("Select a machine, chest or power unit");return;}
        moving=p;
        selected=catalog[(int)p.data.kind];
        turn=p.data.turn;
        Note("Move / click a free site");
    }
    static bool Within(Transform t,GameObject root) => root && (t==root.transform || t.IsChildOf(root.transform));
    readonly Collider2D[] previewHits=new Collider2D[16];
    bool IsClear(RectInt rect,Definition d,GameObject ignore,out string reason)
    {
        if(d.kind==Kind.Lab && (!save.research || (save.research.Lab && save.research.Lab.gameObject!=ignore)))
        {reason="One laboratory per base";return false;}
        reason="Outside unlocked area";
        foreach(var q in rect.allPositionsWithin)
        {
            if(!Contains(q.x,q.y))return false;
            if(ConstructionGrid.Protected(q.x,q.y)){reason="Protected access lane";return false;}
            if((solids.TryGetValue(q,out var occupied) && occupied.obj!=ignore) ||
                (d.kind==Kind.Floor && floors.ContainsKey(q)) || save.conveyors.Occupied(q.x,q.y))
            {reason="Occupied cell";return false;}
        }
        Vector2 center=Center(rect);
        var size=(Vector2)rect.size*S;
        reason="Blocked footprint";
        int hits=Physics2D.OverlapBox(center,size-Vector2.one*.015f,0,new ContactFilter2D{useTriggers=true},previewHits);
        if(hits==previewHits.Length)return false;
        for(int i=0;i<hits;i++) if(!Within(previewHits[i].transform,ignore))return false;
        if(Vector2.Distance(center,save.stats.transform.position)<size.magnitude*.5f+.45f)return false;
        foreach(var t in starters)
            if(t.obj!=ignore && Vector2.Distance(center,t.obj.transform.position)<1.1f+Mathf.Max(size.x,size.y)*.5f)return false;
        if(Vector2.Distance(center,save.storage.transform.position)<1.15f+size.magnitude*.5f ||
           Vector2.Distance(center,save.refinery.transform.position)<1.1f+size.magnitude*.5f)return false;
        if((int)d.kind>=3)
        {
            reason="Leave room to interact";
            foreach(var m in save.machines)
                if(m.gameObject!=ignore && Vector2.Distance(center,m.transform.position)<m.interactionRange+2.5f)return false;
            foreach(var p in parts)
                if(p.obj!=ignore && (int)p.data.kind>=3 && Vector2.Distance(center,p.obj.transform.position)<5f)return false;
            if(Vector2.Distance(save.storage.transform.position,center)<5 ||
                Vector2.Distance(save.refinery.transform.position,center)<5)return false;
        }
        reason="Ready";return true;
    }
    // Rasterise solid collider bounds only on a committed click. Doors and belts are passable.
    bool CanWalk(RectInt rect,GameObject ignore)
    {
        area.Begin();
        var body=save.stats.GetComponent<Collider2D>();
        Vector2 radius=body?(Vector2)body.bounds.extents:new Vector2(.48f,.55f);
        void Block(Vector2 lo,Vector2 hi)
        {
            lo=(lo-radius)/S;hi=(hi+radius)/S;
            area.Block(Mathf.CeilToInt(lo.x-.5f),Mathf.CeilToInt(lo.y-.5f),
                Mathf.CeilToInt(hi.x-.5f),Mathf.CeilToInt(hi.y-.5f));
        }
        foreach(var hit in Physics2D.OverlapBoxAll(Room.position,new Vector2(76,76),0))
        {
            if(hit.isTrigger || Within(hit.transform,ignore) || Within(hit.transform,save.stats.gameObject) ||
                hit is UnityEngine.Tilemaps.TilemapCollider2D || doors.Any(p=>p.door==hit)) continue;
            Block(Room.InverseTransformPoint(hit.bounds.min),Room.InverseTransformPoint(hit.bounds.max));
        }
        Block((Vector2)rect.min*S,(Vector2)rect.max*S);
        Vector2Int Cell(Transform t)=>Vector2Int.FloorToInt((Vector2)Room.InverseTransformPoint(t.position)/S);
        var start=Cell(save.stats.transform);
        var spawn=Cell(save.runManager.baseSpawn);
        if(!area.Flood(start.x,start.y) || !area.Reached(spawn.x,spawn.y) || !area.Reached(0,-17))return false;
        if(area.west>0 && !area.Reached(area.MinX+3,0))return false;
        if(area.east>0 && !area.Reached(area.MaxX-4,6))return false;
        if(area.north>0 && !area.Reached(-6,area.MaxY-4))return false;
        return true;
    }
    void Place(RectInt rect)
    {
        var d=selected;
        if(!IsClear(rect,d,moving?.obj,out string why)){Note(why);return;}
        if(d.kind!=Kind.Floor && d.kind!=Kind.Door && !CanWalk(rect,moving?.obj))
        {Note("Keep a route open / step away from obstacles");return;}
        if(moving!=null)
        {
            var p=moving;
            if(parts.Contains(p))Index(p,false);else parts.Add(p);
            p.data.x=rect.x;p.data.y=rect.y;p.data.turn=turn;p.cells=rect;
            p.obj.transform.SetPositionAndRotation(Center(rect),Quaternion.Euler(0,0,-90*turn));
            Index(p,true);
            save.conveyors.DisconnectInvalid(p.data.id);
            moving=null;selected=null;RefactorySaveV030.MarkChanged();Note("Moved");return;
        }
        var price=Prices(d.cost);
        var r=new Record{id=Prefix(d.kind)+Guid.NewGuid().ToString("N"),kind=d.kind,x=rect.x,y=rect.y,turn=turn,online=true,
            refund=d.cost.Select(c=>Cost(c.itemId,c.amount*Mathf.Clamp(refundPercent,0,100)/100)).Where(c=>c.amount>0).ToArray()};
        if(!save.inventory.TryBuildExchange(price,new Dictionary<string,int>(),()=>{
            Spawn(r);
            if((int)d.kind>=3) Refresh();
            return true;
        })){GJGameMusic.Play(SoundCue.Invalid);Note(Loc.T("Not enough materials"));}
        else {GJGameMusic.Play(SoundCue.Build);Note(Loc.T("Built / ")+Loc.T(d.title));}
    }
    void Demolish()
    {
        var p=At(cursor);
        if(p==null || p.data.original){Note("Empty or protected");return;}
        var r=p.data;
        if(r.kind==Kind.Lab && save.research.Busy){Note("Finish research before dismantling");return;}
        if(r.kind==Kind.Floor && save.conveyors.Occupied(r.x,r.y)){Note("Remove the belt first");return;}
        if(p.obj && p.obj.TryGetComponent<FactoryMachine>(out var m) && (m.IsProducing || m.AvailableOutput!=0 || m.Inbox.Total!=0))
        {Note("Stop and empty the machine first");return;}
        if(p.obj && p.obj.TryGetComponent<BaseStorageChest>(out var c) && c.storedItems.Any(i=>i.amount>0))
        {Note("Empty the chest first");return;}
        if(p.obj && p.obj.TryGetComponent<BasicBattery>(out var b) && b.ExactEnergy>0)
        {Note("Discharge the battery first");return;}
        var refund=r.refund==null?new Dictionary<string,int>():Prices(r.refund);
        if(p.obj)
        {
            if(p.obj.TryGetComponent<FactoryMachine>(out var unit))unit.rank.Refund(refund);
            if(p.obj.TryGetComponent<BasicGenerator>(out var source))source.rank.Refund(refund);
            if(p.obj.TryGetComponent<BasicBattery>(out var cell))cell.rank.Refund(refund);
        }
        if(!save.inventory.TryBuildExchange(new Dictionary<string,int>(),refund,()=>{
            if(r.kind==Kind.Lab)save.research.Detach();
            Index(p,false);parts.Remove(p);doors.Remove(p);
            if(p.obj)RemoveObject(p.obj);
            else foundationMap.SetTile(new Vector3Int(r.x,r.y,0),null);
            if((int)r.kind>=3){Refresh();save.conveyors.DisconnectInvalid(r.id);}
            return true;
        }))Note("Backpack full / nothing removed");
        else Note("Removed / materials returned");
    }
}
