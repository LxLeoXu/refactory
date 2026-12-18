using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Index 0 is the original prefab configuration. The upgrade list starts at index 1 (II).
[Serializable]
public sealed class TierRules
{
    [Serializable] public sealed class Level
    {
        public float speed, demand, generator, capacity, rate, beltSpeed, beltPower;
        public int input, output;
        public RecipeIngredient[] production, source, cell, belt;
        public Level(float multiplier,float watts,int slots,int pu,int eu,int transfer,int tiles,float draw,
            RecipeIngredient[] machineCost,RecipeIngredient[] generatorCost,RecipeIngredient[] batteryCost,RecipeIngredient[] tileCost)
        {
            speed=multiplier; demand=watts; input=output=slots; generator=pu; capacity=eu;
            rate=transfer; beltSpeed=tiles; beltPower=draw;
            production=machineCost; source=generatorCost; cell=batteryCost; belt=tileCost;
        }
    }
    public enum Kind { Furnace, Assembler, Press, Farm, Processor, Refinery, Generator, Battery, Belt }
    [Serializable] public sealed class Price
    {
        public Kind kind;
        public int tier=2;
        public RecipeIngredient[] cost;
    }
    static RecipeIngredient[] Cost(int plates,int scrap,int crystals)
    {
        var list=new List<RecipeIngredient>();
        void Add(string id,int amount){if(amount>0)list.Add(new RecipeIngredient{itemId=id,amount=amount});}
        Add("metal_plate",plates); Add("scrap",scrap); Add("crystal",crystals);
        return list.ToArray();
    }
    public Level second=new Level(1.5f,1.25f,40,250,1500,60,4,.8f,Cost(8,5,3),Cost(15,10,5),Cost(10,0,6),Cost(1,0,0));
    public Level third=new Level(2,1.5f,80,500,4000,100,6,1.2f,Cost(16,10,8),Cost(30,20,12),Cost(20,0,12),Cost(2,0,1));
    public Price[] overrides=Array.Empty<Price>();
    [UnityEngine.Range(0,100)] public int refundPercent=50;
    public Level Get(int index)=>index==1?second:index==2?third:null;
    public static string Label(int index)=>index==2?"III":index==1?"II":"I";
    public static string Tech(Kind kind,int index)
    {
        switch(kind)
        {
            case Kind.Generator:return index==1?"advanced_energy":"advanced_energy_3";
            case Kind.Battery:return "energy_storage_"+(index+1);
            case Kind.Belt:return "logistics_"+(index+1);
            case Kind.Farm:case Kind.Processor:return "hydroponics_"+(index+1);
            default:return "industrial_engineering_"+(index+1);
        }
    }
    public RecipeIngredient[] PriceFor(Kind kind,int index)
    {
        foreach(var p in overrides)if(p.kind==kind && p.tier==index+1)return p.cost;
        var level=Get(index);
        return kind==Kind.Generator?level.source:kind==Kind.Battery?level.cell:kind==Kind.Belt?level.belt:level.production;
    }
    static void CheckCost(RecipeIngredient[] cost)
    {
        if(cost==null || cost.Length==0 || cost.Length>128 || cost.Any(c=>c==null || string.IsNullOrEmpty(c.itemId) ||
            ItemDatabase.Find(c.itemId)==null || c.amount<=0 || c.amount>100000) ||
            cost.Select(c=>c.itemId).Distinct().Count()!=cost.Length)throw new InvalidDataException("Invalid upgrade materials");
    }
    public void Validate(ResearchTree tree)
    {
        var keys=new HashSet<(Kind,int)>();
        if(refundPercent<0 || refundPercent>100 || overrides==null)throw new InvalidDataException("Invalid upgrade settings");
        foreach(var p in overrides)
        {
            if(p==null || !Enum.IsDefined(typeof(Kind),p.kind) || p.tier<2 || p.tier>3 || !keys.Add((p.kind,p.tier)))
                throw new InvalidDataException("Invalid or duplicate cost override");
            CheckCost(p.cost);
        }
        foreach(var l in new[]{second,third})
        {
            if(l==null || !(l.speed>0 && l.speed<=100 && l.demand>0 && l.demand<=100 && l.generator>0 &&
                l.generator<=1e6 && l.capacity>0 && l.capacity<=1e7 && l.rate>0 && l.rate<=1e6 &&
                l.beltSpeed>0 && l.beltSpeed<=20 && l.beltPower>0 && l.beltPower<=1000 &&
                l.input>0 && l.input<=100000 && l.output>0 && l.output<=100000))
                throw new InvalidDataException("Invalid machine tier statistics");
            foreach(var price in new[]{l.production,l.source,l.cell,l.belt})CheckCost(price);
        }
        foreach(Kind kind in Enum.GetValues(typeof(Kind)))
            if(tree.Find(Tech(kind,1))==null || tree.Find(Tech(kind,2))?.requires.Contains(Tech(kind,1))!=true)
                throw new InvalidDataException("Missing upgrade research for "+kind);
    }

    [Serializable] public sealed class Receipt
    {
        public string id;
        public int paid, refund;
    }
    [Serializable] public sealed class State
    {
        public int index;
        public Receipt[] payments;
        [NonSerialized] public Level stats;
        public string Name=>Label(index);
        public float Speed=>stats?.speed??1;
        public float Demand=>stats?.demand??1;
        public void Refund(Dictionary<string,int> returns)
        {
            if(payments==null)return;
            foreach(var r in payments)if(r.refund>0)
            {
                returns.TryGetValue(r.id,out int n);
                returns[r.id]=checked(n+r.refund);
            }
        }
        public void Bind(TierRules rules,Kind kind,List<string> completed)
        {
            if(index<0 || index>2 || (index==0 && payments?.Length>0) ||
               (index>0 && (rules==null || payments==null || payments.Length<index || completed==null)))
                throw new InvalidDataException("Invalid machine tier");
            for(int i=1;i<=index;i++)if(!completed.Contains(Tech(kind,i)))throw new InvalidDataException("Unresearched tier");
            if(payments!=null && payments.Length>index*128)throw new InvalidDataException("Too many upgrade payments");
            if(payments!=null)foreach(var p in payments)
                if(p==null || string.IsNullOrEmpty(p.id) || ItemDatabase.Find(p.id)==null || p.paid<=0 ||
                    p.paid>100000 || p.refund<0 || p.refund>p.paid)throw new InvalidDataException("Invalid upgrade payment");
            stats=rules?.Get(index);
        }
    }

    public string Block(State state,Kind kind,int target,bool busy,Func<string,bool> known,Inventory inventory)
    {
        if(target!=state.index+1 || Get(target)==null)return "Maximum tier or invalid step";
        if(busy)return "Stop production and finish queued jobs";
        if(!known(Tech(kind,target)))return "Research required";
        foreach(var c in PriceFor(kind,target))if(inventory.GetItemCount(c.itemId)<c.amount)return "Missing materials";
        return null;
    }
    public bool Buy(State state,Kind kind,int target,bool busy,Func<string,bool> known,Inventory inventory,Action apply)
    {
        if(Block(state,kind,target,busy,known,inventory)!=null)return false;
        var cost=PriceFor(kind,target);
        CheckCost(cost);
        var paid=new List<Receipt>(state.payments??Array.Empty<Receipt>());
        foreach(var c in cost)paid.Add(new Receipt{id=c.itemId,paid=c.amount,refund=c.amount*Math.Clamp(refundPercent,0,100)/100});
        var all=paid.ToArray();
        return inventory.TryBuildExchange(cost.ToDictionary(c=>c.itemId,c=>c.amount),new Dictionary<string,int>(),()=>{
            if(state.index!=target-1)return false;
            state.index=target; state.stats=Get(target); state.payments=all;
            apply();
            return true;
        });
    }
}
