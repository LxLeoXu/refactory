using System;
using System.Collections.Generic;
using System.IO;

// The six entries reuse Enemy. Weights only replace slots already budgeted by DungeonGenerator.
[Serializable]
public sealed class EnemyRoster
{
    [Serializable] public sealed class Definition
    {
        public string id, title, action, common, rare;
        public float hp, damage, speed, weight, growth, alertRange, reach, radius;
        public float windup, recovery, duration, drop, rareChance, size, projectileSpeed;
        public int firstLevel, maxDrop;
        public bool elite;
        public Definition WithWeight(float value)
        {
            var copy=(Definition)MemberwiseClone();
            copy.weight=value;
            return copy;
        }
        public float Health(int level,EnemyRoster roster)=>hp*(1+Math.Max(0,level-1)*roster.healthStep);
        public float Damage(int level,EnemyRoster roster)=>damage*(1+Math.Max(0,level-1)*roster.damageStep);
        public float Weight(int level,bool eliteRoom,bool used)
        {
            if(level<firstLevel || (elite && (!eliteRoom || used)))return 0;
            return weight*(1+growth*(level-firstLevel));
        }
    }
    public Definition[] enemies;
    public float healthStep, damageStep, share, shareStep, maxShare;
    public static readonly string[] Ids={"worker","crawler","drone","guardian","mutant","overseer"};
    public void Validate(Func<string,bool> validItem)
    {
        bool Range(float n,float min,float max)=>n>=min && n<=max;
        if(enemies==null || enemies.Length!=Ids.Length || !Range(share,0,1) || !Range(maxShare,share,1) ||
           !Range(shareStep,0,1) || !Range(healthStep,0,1) || !Range(damageStep,0,1))throw new InvalidDataException("Invalid enemy scaling");
        var seen=new HashSet<string>();
        foreach(var d in enemies)
            if(d==null || Array.IndexOf(Ids,d.id)<0 || !seen.Add(d.id) || string.IsNullOrWhiteSpace(d.title) ||
               !Range(d.hp,1,100000) || !Range(d.damage,.1f,1000) || !Range(d.speed,.1f,12) || !Range(d.size,.5f,1.5f) ||
               !Range(d.weight,0,1000) || !Range(d.growth,0,10) || d.firstLevel<1 || d.firstLevel>100 ||
               !Range(d.alertRange,1,100) || !Range(d.reach,.6f,d.alertRange) || !Range(d.radius,.65f,4) ||
               !Range(d.windup,.25f,10) || !Range(d.recovery,.2f,20) || !Range(d.duration,0,6) ||
               !Range(d.projectileSpeed,1,16) || d.maxDrop<1 || d.maxDrop>10 || !Range(d.drop,0,1) ||
               !Range(d.rareChance,0,1) || !validItem(d.common) || !validItem(d.rare) ||
               (d.action!="melee" && d.action!="shot" && d.action!="pulse" && d.action!="crystal"))
                throw new InvalidDataException("Invalid or duplicate enemy "+d?.id);
    }
    public Definition Pick(int level,bool eliteRoom,bool used,float slot,float roll)
    {
        if(slot>=Math.Min(maxShare,share+Math.Max(0,level-1)*shareStep))return null;
        float sum=0;
        foreach(var d in enemies)sum+=d.Weight(level,eliteRoom,used);
        float at=Math.Min(.999999f,roll)*sum;
        foreach(var d in enemies)
        {
            float w=d.Weight(level,eliteRoom,used);
            if(at<w)return d;
            at-=w;
        }
        return null;
    }
    public enum Phase { Idle, Alert, Move, Attack, Recovery, Defeated }
    public struct Brain
    {
        public Phase phase;
        public float until;
        public bool Detect(float now,float distance,Definition d)
        {
            if(phase!=Phase.Idle || distance>d.alertRange)return false;
            phase=Phase.Alert;until=now+.35f;return true;
        }
        public bool Step(float now,float distance,bool visible,Definition d)
        {
            if(phase==Phase.Idle || phase==Phase.Defeated || now<until)return false;
            if(phase==Phase.Attack)
            {
                phase=Phase.Recovery;until=now+Math.Max(d.duration,d.recovery);
                return true;
            }
            phase=Phase.Move;
            if(visible && distance<=d.reach){phase=Phase.Attack;until=now+d.windup;}
            return false;
        }
    }
}
