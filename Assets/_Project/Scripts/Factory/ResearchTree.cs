using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public sealed class ResearchTree
{
    [Serializable] public sealed class Tech
    {
        public string id,title,description;
        public int category,cost,bonus;
        public float seconds;
        public string[] requires,unlocks;
        public bool planned;
    }
    public string[] categories;
    public Tech[] technologies;
    public enum Status { Locked, Available, Researching, Completed }

    [Serializable] public sealed class State
    {
        public int version=1,points,creditedRuns,priority;
        public List<string> completed=new List<string>();
        public string active="",labId="";
        public float remaining,duration,watts;
        public bool ready;
    }

    [NonSerialized] readonly Dictionary<string,Tech> byId=new Dictionary<string,Tech>(StringComparer.Ordinal);
    [NonSerialized] readonly Dictionary<string,int> depths=new Dictionary<string,int>();
    State state=new State();
    public int Points=>state.points;
    public void AwardBoss(int amount)=>state.points=(int)Math.Min(int.MaxValue,(long)Points+Math.Max(0,amount));
    public string Active=>state.active;
    public float Remaining=>state.remaining;
    public float Duration=>state.duration;
    public bool Busy=>!string.IsNullOrEmpty(Active);
    public bool Ready=>state.ready;
    public void Acknowledge()=>state.ready=false;
    public Tech Find(string id)=>!string.IsNullOrEmpty(id) && byId.TryGetValue(id,out var t)?t:null;
    public int Depth(Tech t)=>depths[t.id];

    public void Validate()
    {
        byId.Clear();depths.Clear();
        if(categories==null || categories.Length!=6 || categories.Any(string.IsNullOrWhiteSpace) ||
            categories.Distinct().Count()!=categories.Length || technologies==null || technologies.Length==0)
            throw new InvalidOperationException("Invalid research categories or empty catalog");
        foreach(var t in technologies)
        {
            if(t==null || string.IsNullOrWhiteSpace(t.id) || string.IsNullOrWhiteSpace(t.title) ||
                string.IsNullOrWhiteSpace(t.description) || (uint)t.category>=categories.Length ||
                t.cost<=0 || t.bonus<0 || !(t.seconds>0 && t.seconds<=1000000) || t.requires==null ||
                t.unlocks==null || t.unlocks.Any(string.IsNullOrWhiteSpace) || !byId.TryAdd(t.id,t))
                throw new InvalidOperationException("Invalid or duplicate technology: "+t?.id);
        }
        var path=new HashSet<string>();
        int Visit(string id)
        {
            var t=Find(id) ?? throw new InvalidOperationException("Missing prerequisite: "+id);
            if(depths.TryGetValue(id,out int cached))return cached;
            if(!path.Add(id))throw new InvalidOperationException("Circular research dependency: "+id);
            int depth=0;
            foreach(string prerequisite in t.requires)depth=Math.Max(depth,Visit(prerequisite)+1);
            path.Remove(id);
            return depths[id]=depth;
        }
        foreach(var t in technologies)Visit(t.id);
    }

    public bool Completed(string id)=>state.completed.Contains(id);
    public bool Unlocks(string key)
    {
        if(string.IsNullOrEmpty(key))return false;
        foreach(var id in state.completed)if(Array.IndexOf(byId[id].unlocks,key)>=0)return true;
        return false;
    }
    public Status GetStatus(string id)
    {
        var t=Find(id);
        if(t==null)return Status.Locked;
        if(Completed(id))return Status.Completed;
        if(Active==id)return Status.Researching;
        foreach(string parent in t.requires)if(!Completed(parent))return Status.Locked;
        return Status.Available;
    }
    public bool Start(string id)
    {
        var t=Find(id);
        if(Busy || t==null || GetStatus(id)!=Status.Available || Points<t.cost)return false;
        state.points-=t.cost;
        state.active=id;state.duration=state.remaining=t.seconds;state.ready=false;
        return true;
    }
    public bool Advance(float seconds,bool supplied)
    {
        if(!Busy || !supplied || !(seconds>0))return false;
        state.remaining=Math.Max(0,state.remaining-seconds);
        if(Remaining>0)return false;
        var t=byId[Active];
        state.completed.Add(t.id);
        state.points=(int)Math.Min(int.MaxValue,(long)Points+t.bonus);
        state.active="";state.duration=0;state.ready=true;
        return true;
    }
    // A monotonic expedition number makes replaying the success event harmless.
    public bool Credit(int success,int amount)
    {
        if(success<=state.creditedRuns || amount<0)return false;
        state.creditedRuns=success;
        state.points=(int)Math.Min(int.MaxValue,(long)Points+amount);
        return true;
    }
    public bool ConvertData(Inventory inventory,int amount)
    {
        if(inventory==null || amount<=0 || amount>int.MaxValue-Points ||
           !inventory.RemoveItem("research_data",1))return false;
        state.points+=amount;
        return true;
    }
    public State Capture(string labId,float watts,int priority) => new State{
        points=Points,creditedRuns=state.creditedRuns,completed=new List<string>(state.completed),
        active=Active,remaining=Remaining,duration=Duration,ready=Ready,
        labId=labId??"",watts=watts,priority=priority};
    public void CheckState(State s,int successes,string labId)
    {
        if(s==null || s.version!=1 || s.points<0 || s.creditedRuns!=successes ||
            s.completed==null || s.completed.Count!=s.completed.Distinct().Count() ||
            (s.labId??"")!=(labId??"") || !(s.watts>0 && s.watts<=1000000))
            throw new InvalidOperationException("Invalid research checkpoint or laboratory");
        foreach(string id in s.completed)
        {
            var t=Find(id);
            if(t==null || !t.requires.All(s.completed.Contains))throw new InvalidOperationException("Invalid completed technology "+id);
        }
        if(!string.IsNullOrEmpty(s.active))
        {
            var t=Find(s.active);
            if(t==null || string.IsNullOrEmpty(labId) || s.completed.Contains(s.active) || s.ready ||
               !t.requires.All(s.completed.Contains) || !(s.remaining>0 && s.remaining<=s.duration && s.duration<=1000000))
                throw new InvalidOperationException("Invalid active project");
        }
        else if(s.remaining!=0 || s.duration!=0)throw new InvalidOperationException("Unexpected remaining research time");
    }
    public void Restore(State s,int successes,string labId)
    {
        if(s!=null)CheckState(s,successes,labId);
        state=s??new State{creditedRuns=successes};
    }
}
