using System;
using System.Collections.Generic;
using System.IO;

[Serializable]
public sealed class OvermindRules
{
    public const string Id="crystal_overmind";
    public string title="The Crystal Overmind";
    public int minimum=3;
    public float health=1200,healthGrowth=.06f,damageGrowth=.035f;
    public float intro=1.8f,transition=1.6f,zoneRadius=1.22f,beamWidth=.85f,supportTime=7;
    public int points=40;
    [Serializable] public sealed class Stage
    {
        public string name;
        public float threshold,warning,active,recovery,damage;
        public int rays,zones,robots;
        public Stage(string label,float hp,float wind,float duration,float rest,float hit,int lines,int spots,int helpers)
        {
            name=label;threshold=hp;warning=wind;active=duration;recovery=rest;damage=hit;rays=lines;zones=spots;robots=helpers;
        }
    }
    public Stage[] phases={
        new Stage("Dormant Core",1,1.35f,.48f,1.6f,10,3,1,0),
        new Stage("Crystal Awakening",.70f,1.18f,.72f,1.35f,13,4,3,1),
        new Stage("Overload",.35f,1,.9f,1.15f,16,5,4,2)};
    [Serializable] public sealed class Prize
    {
        public string item;
        public int min,max;
        public Prize(string key,int low,int high){item=key;min=low;max=high;}
    }
    public Prize[] rewards={new Prize("unstable_core",1,1),new Prize("charged_crystal",3,5),
        new Prize("ancient_circuit",1,2),new Prize("crystal_shard",8,15)};
    public bool Matches(string biome,int level)=>biome=="crystal_infestation" && level>=minimum;
    public float Scaled(float value,float growth,int level)=>value*(1+Math.Max(0,level-minimum)*growth);
    public void Validate(Func<string,bool> valid)
    {
        bool Range(float n,float a,float b)=>n>=a && n<=b;
        if(string.IsNullOrWhiteSpace(title)||minimum<3||minimum>100||!Range(health,1,1000000)||
            !Range(healthGrowth,0,1)||!Range(damageGrowth,0,1)||!Range(intro,1,10)||!Range(transition,.7f,8)||
            !Range(zoneRadius,.6f,1.6f)||!Range(beamWidth,.3f,1.2f)||!Range(supportTime,3,20)||
            points<0||points>100000||phases==null||phases.Length!=3||rewards==null||rewards.Length==0)
            throw new InvalidDataException("Invalid Overmind settings");
        float previous=2;
        foreach(var p in phases)
        {
            if(p==null||string.IsNullOrWhiteSpace(p.name)||!(p.threshold>0 && p.threshold<previous)||
                !Range(p.warning,.9f,10)||!Range(p.active,.2f,3)||!Range(p.recovery,.7f,10)||!Range(p.damage,1,1000)||
                p.rays<1||p.rays>6||p.zones<1||p.zones>4||p.robots<0||p.robots>2)
                throw new InvalidDataException("Invalid Overmind phase");
            previous=p.threshold;
        }
        if(phases[0].threshold!=1)throw new InvalidDataException("First phase must start at full HP");
        var seen=new HashSet<string>();
        foreach(var p in rewards)
            if(p==null||string.IsNullOrWhiteSpace(p.item)||!seen.Add(p.item)||!valid(p.item)||p.min<1||p.max<p.min||p.max>10000)
                throw new InvalidDataException("Invalid Overmind reward");
    }
    public enum Mode { Intro, Warning, Active, Recovery, Transition, Down }
    public enum Pattern { Spokes, Crystals, Support }
    public sealed class Sequence
    {
        readonly OvermindRules rules;
        public int Phase {get;private set;}
        public Stage Current=>rules.phases[Phase];
        public Mode State {get;private set;}
        public Pattern Attack {get;private set;}
        public float Until {get;private set;}
        int turn;
        public Sequence(OvermindRules data,float now){rules=data;Until=now+data.intro;}
        public bool Hit(float fraction,float now)
        {
            if(State==Mode.Down)return false;
            if(fraction<=0){State=Mode.Down;return true;}
            if(State==Mode.Transition || Phase>=2 || fraction>rules.phases[Phase+1].threshold)return false;
            Phase++;turn=0;State=Mode.Transition;Until=now+rules.transition;
            return true;
        }
        public void Suspend(float now)
        {
            if(State==Mode.Down || State==Mode.Transition)return;
            State=Mode.Recovery;Until=now+Current.recovery;
        }
        public bool Tick(float now,float fraction=1)
        {
            if(State==Mode.Down || now<Until)return false;
            // One large hit may cross both thresholds. Finish the first shift and recovery first.
            if(State==Mode.Recovery && Hit(fraction,now))return true;
            switch(State)
            {
                case Mode.Warning:
                    State=Mode.Active;Until=now+(Attack==Pattern.Support?rules.supportTime:Current.active);break;
                case Mode.Active:case Mode.Transition:
                    State=Mode.Recovery;Until=now+Current.recovery;break;
                default:
                    Attack=(Pattern)(turn++%(Current.robots>0?3:2));
                    State=Mode.Warning;Until=now+Current.warning;break;
            }
            return true;
        }
    }

    [Serializable] public sealed class Progress
    {
        public string id=Id;
        public int wins;
        public bool defeated,firstClaimed;
        public void Validate()
        {
            if(id!=Id || wins<0 || defeated!=(wins>0) || firstClaimed!=defeated)
                throw new InvalidDataException("Invalid Overmind history");
        }
        public Progress Copy()=>(Progress)MemberwiseClone();
    }
    // One instance per room. The original chest rolls and extra items share one balance.
    public sealed class Cache
    {
        readonly SortedDictionary<string,int> remaining=new SortedDictionary<string,int>(StringComparer.Ordinal);
        public bool Won {get;private set;}
        public bool Empty=>remaining.Count==0;
        bool busy;
        public void Add(string id,int amount)
        {
            remaining.TryGetValue(id,out int n);
            remaining[id]=checked(n+amount);
        }
        public bool Win(OvermindRules rules,Progress history,Func<int,int,int> roll,Action<int> grant)
        {
            if(Won)return false;
            Won=true;
            foreach(var prize in rules.rewards)Add(prize.item,roll(prize.min,prize.max+1));
            history.defeated=true;
            if(history.wins<int.MaxValue)history.wins++;
            history.firstClaimed=true;
            grant(rules.points);
            return true;
        }
        public int Transfer(Func<string,int,int> accept)
        {
            if(!Won || busy || Empty)return 0;
            busy=true;
            int moved=0;
            try
            {
                foreach(string id in new List<string>(remaining.Keys))
                {
                    int n=remaining[id],got=Math.Clamp(accept(id,n),0,n);
                    if(got==n)remaining.Remove(id);else remaining[id]=n-got;
                    moved+=got;
                }
            }
            finally{busy=false;}
            return moved;
        }
    }
}
