using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Kind=BaseConstruction.Kind;
using Rank=TierRules.Kind;

// Project the saved roster without moving scene objects, creating clones or invoking Awake.
public sealed partial class RefactorySaveV030
{
    sealed class Draft
    {
        public readonly ConstructionGrid area=new ConstructionGrid();
        public readonly Dictionary<string,FactoryMachine> machines=new Dictionary<string,FactoryMachine>();
        public readonly Dictionary<string,Vector2> ports=new Dictionary<string,Vector2>();
        public readonly Dictionary<string,Rank> ranks=new Dictionary<string,Rank>();
        public readonly Dictionary<string,float> cells=new Dictionary<string,float>();
        public readonly HashSet<Vector2Int> occupied=new HashSet<Vector2Int>();
        public string lab;
        public void Machine(string id,FactoryMachine machine,Vector2 at)
        {
            Need(machine && !string.IsNullOrWhiteSpace(id) && machines.TryAdd(id,machine),"Missing or duplicate machine "+id);
            ports.Add(id,at);
            if(machine.GetComponent<HydroponicStation>())ranks.Add("m/"+id,Rank.Farm);
            else if(machine.GetComponent<FoodProcessor>())ranks.Add("m/"+id,Rank.Processor);
            else if(machine.recipeId=="metal_plate_recipe")ranks.Add("m/"+id,Rank.Furnace);
            else if(machine.recipeId=="weapon_part_recipe")ranks.Add("m/"+id,Rank.Assembler);
            else if(machine.recipeId=="armor_plate_recipe")ranks.Add("m/"+id,Rank.Press);
        }
        public void Cell(string id,BasicBattery b)
        {
            Need(b && b.tier!=null && ValidFloat(b.tier.capacity,1,float.MaxValue) && !string.IsNullOrWhiteSpace(id)
                && cells.TryAdd(id,b.tier.capacity),"Invalid or duplicate battery "+id);
            ranks.Add("b/"+id,Rank.Battery);
        }
    }

    Draft Project(Data d)
    {
        var p=new Draft();
        p.ports.Add("storage",storage.transform.position);
        if(refinery){p.ports.Add("refinery",refinery.transform.position);p.ranks.Add("refinery",Rank.Refinery);}
        if(power)p.ranks.Add("main",Rank.Generator);
        if(!construction)
        {
            Need(!d.hasConstruction,"Install construction before loading this checkpoint");
            foreach(var m in machines)p.Machine(MachineKey(m),m,m.transform.position);
            if(power)foreach(var b in power.batteries)p.Cell(b.batteryId,b);
            return p;
        }
        var homes=construction.starters.ToDictionary(t=>t.key);
        foreach(var pair in homes)
        {
            var obj=pair.Value.obj;
            Need(obj,"Missing original "+pair.Key);
            if(obj.TryGetComponent<FactoryMachine>(out var m))p.Machine(pair.Key,m,obj.transform.position);
            if(obj.TryGetComponent<BasicBattery>(out var b))p.Cell(b.batteryId,b);
        }
        if(!d.hasConstruction)return p;
        var layout=d.layout;
        Need(layout!=null && layout.parts!=null && layout.zones>=0 && layout.zones<=7,"Invalid construction data");
        if(layout.schema!=1)throw new NotSupportedException("Unsupported construction schema "+layout.schema);
        int Depth(int i)=>(layout.zones&(1<<i))!=0?construction.zones[i].depth:0;
        p.area.west=Depth(0);p.area.east=Depth(1);p.area.north=Depth(2);
        var ids=new HashSet<string>();
        var floors=new HashSet<Vector2Int>();
        foreach(var r in layout.parts)
        {
            Need(r!=null && !string.IsNullOrWhiteSpace(r.id) && ids.Add(r.id) && (uint)r.kind<construction.catalog.Length &&
                (uint)r.turn<4 && p.area.Contains(r.x,r.y),"Invalid or duplicate construction record "+r?.id);
            var def=construction.catalog[(int)r.kind];
            Need(def!=null && def.kind==r.kind && def.width>0 && def.width<=12 && def.height>0 && def.height<=12,"Unknown definition "+r.kind);
            var rect=BaseConstruction.Footprint(def,r.x,r.y,r.turn);
            foreach(var q in rect.allPositionsWithin)
                Need(p.area.Contains(q.x,q.y) && !ConstructionGrid.Protected(q.x,q.y) &&
                    (r.kind==Kind.Floor?floors:p.occupied).Add(q),"Invalid building footprint "+r.id);
            Vector2 at=conveyors.baseRoom.TransformPoint((Vector3)(rect.center*ConveyorSystem.Size));
            if(r.original)
            {
                Need(homes.TryGetValue(r.id,out var home) && home.kind==r.kind && home.obj!=upgrades.gameObject &&
                    !(r.refund?.Length>0),"Unknown original "+r.id);
                Need(!(r.stacks?.Count>0),"Unexpected starter storage");
                if(p.machines.ContainsKey(r.id))p.ports[r.id]=at;
                continue;
            }
            string prefix=BaseConstruction.Prefix(r.kind);
            Need(!homes.ContainsKey(r.id) && r.id.StartsWith(prefix,StringComparison.Ordinal) &&
                Guid.TryParseExact(r.id.Substring(prefix.Length),"N",out _),"Invalid constructed ID "+r.id);
            if(r.refund?.Length>0)Need(BaseConstruction.ValidCost(r.refund),"Invalid construction receipt "+r.id);
            if(r.kind!=Kind.Chest)Need(!(r.stacks?.Count>0),"Unexpected storage on "+r.id);
            switch(r.kind)
            {
                case Kind.Floor:case Kind.Wall:case Kind.Door:break;
                case Kind.Lab:Need(p.lab==null && research,"Missing research or duplicate laboratory");p.lab=r.id;break;
                case Kind.Chest:
                    Need(r.stacks!=null && def.template && def.template.GetComponent<BaseStorageChest>(),"Missing chest data");
                    ValidateAmounts(r.stacks.Select(i=>(i?.itemId,i?.amount??0)),false);
                    p.ports.Add(r.id,at);break;
                case Kind.Generator:
                    Need(def.template && def.template.GetComponent<BasicGenerator>(),"Missing generator definition");
                    p.ranks.Add("g/"+r.id,Rank.Generator);break;
                case Kind.Battery:p.Cell(r.id,def.template.GetComponent<BasicBattery>());break;
                default:p.Machine(r.id,def.template.GetComponent<FactoryMachine>(),at);break;
            }
        }
        foreach(var pair in homes)
        {
            if(ids.Contains(pair.Key))continue;
            var at=conveyors.baseRoom.InverseTransformPoint(construction.Home(pair.Value))/ConveyorSystem.Size;
            Need(!p.occupied.Contains(new Vector2Int(Mathf.FloorToInt(at.x),Mathf.FloorToInt(at.y))),
                "Building overlaps original station "+pair.Key);
        }
        return p;
    }

    static void ValidateAmounts(IEnumerable<(string id,int amount)> values,bool unique)
    {
        var sums=new Dictionary<string,long>();
        foreach(var (id,amount) in values)
        {
            Need(!string.IsNullOrWhiteSpace(id) && id.Length<=256 && ItemDatabase.Find(id)!=null,"Unknown item ID "+id);
            bool exists=sums.TryGetValue(id,out long n);
            Need(amount>0 && (!unique || !exists) && n+amount<=int.MaxValue,"Invalid quantity for "+id);
            sums[id]=n+amount;
        }
    }

    void CheckNetwork(Data d,Draft p)
    {
        if(d.hasResearch)
        {
            if(d.researchState!=null && d.researchState.version>1)throw new NotSupportedException("Future research version");
            research.ValidateCheckpoint(d.researchState,d.successes,p.lab);
        }
        else Need(p.lab==null,"Missing laboratory history");
        var keys=new HashSet<string>();
        var tech=d.hasResearch?d.researchState.completed:null;
        if(d.tiers!=null)foreach(var t in d.tiers)
        {
            Need(machineUpgrades && t!=null && !string.IsNullOrEmpty(t.id) && keys.Add(t.id) &&
                p.ranks.TryGetValue(t.id,out var kind) && t.kind==kind && t.state!=null && t.state.index>0,"Invalid tier "+t?.id);
            t.state.Bind(machineUpgrades.rules,t.kind,tech);
            if(t.kind==Rank.Battery)p.cells[t.id.Substring(2)]=t.state.stats.capacity;
        }
        var batteries=new HashSet<string>();
        if(d.batteries!=null)foreach(var b in d.batteries)
            Need(d.hasPower && b!=null && !string.IsNullOrEmpty(b.id) && batteries.Add(b.id) &&
                p.cells.TryGetValue(b.id,out float cap) && b.energy>=0 && b.energy<=cap,"Invalid battery ID or energy "+b?.id);
        if(d.revision>0 || d.hasConstruction || batteries.Count>0)
            Need(batteries.Count==p.cells.Count,"Missing battery record");
        if(!d.hasConveyors)
        {
            Need(!(d.belts?.tiles?.Count>0 || d.belts?.inputs?.Count>0),"Unregistered conveyor data");
            return;
        }
        Need(conveyors && d.belts!=null,"Missing conveyor system");
        ConveyorNetwork.Validate(d.belts,(x,y)=>p.area.Contains(x,y) && !p.occupied.Contains(new Vector2Int(x,y)),
            (id,x,y)=>p.ports.TryGetValue(id,out var at) && Vector2.Distance(conveyors.World(x,y),at)<=2.05f,
            id=>!string.IsNullOrEmpty(id) && (p.machines.ContainsKey(id) || id=="refinery" && refinery));
        foreach(var tile in d.belts.tiles)
        {
            tile.rank??=new TierRules.State();
            Need(machineUpgrades || tile.rank.index==0,"Missing conveyor tier system");
            tile.rank.Bind(machineUpgrades?machineUpgrades.rules:null,Rank.Belt,tech);
        }
        foreach(var group in d.belts.inputs.GroupBy(b=>b.key))
        {
            var c=group.Key=="refinery"?d.refinery?.control:d.machines.Find(m=>m.key==group.Key)?.control;
            // Legacy pre-automation ports could hold more than today's capacity.
            // Keep the entire batch. ProductionControl.Receive blocks new deposits until it drains.
            Need((d.revision==0 || c!=null) && group.Sum(b=>(long)b.amount)<=int.MaxValue,"Invalid input buffer "+group.Key);
        }
    }

    static CraftingRecipe Recipe(CraftingSystem crafting,string id)
    {
        var recipe=crafting?crafting.recipes?.Find(r=>r!=null && r.id==id):null;
        if(recipe!=null)return recipe;
        var json=Resources.Load<TextAsset>("recipes");
        return json?Array.Find(JsonUtility.FromJson<CraftingRecipeCollection>(json.text).recipes,r=>r.id==id):null;
    }
}
