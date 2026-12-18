using System;
using System.Collections.Generic;
using System.IO;

[Serializable]
public sealed class BiomeCatalog
{
    [Serializable] public sealed class Drop
    {
        public string id;
        public int weight;
    }
    [Serializable] public sealed class Variation
    {
        public string category,title,floor,prop;
        public bool anomaly,growth,deposit,container,pulse;
    }
    [Serializable] public sealed class Weight
    {
        public string id;
        public float multiplier;
    }
    [Serializable] public sealed class Profile
    {
        public string id,title,description,resources,icon,wall,corner,door,ambient,glow;
        public int minimum,recommended;
        public float damage,safeTime,warningTime,activeTime,growthSeconds,lightStrength;
        public bool particles;
        public float chestChance,enemyChance,enemyShare;
        public Variation[] rooms;
        public Weight[] weights;
        public Drop[] chests,enemies,deposits,containers;
        [NonSerialized] public EnemyRoster roster;
        public bool Available(int level)=>level>=minimum;
        public Variation For(string category)
        {
            foreach(var v in rooms)if(v.category==category)return v;
            return null;
        }
        public EnemyRoster Customize(EnemyRoster source)
        {
            if(weights.Length==0)return source;
            var copy=new EnemyRoster{healthStep=source.healthStep,damageStep=source.damageStep,
                share=enemyShare,shareStep=0,maxShare=enemyShare,enemies=new EnemyRoster.Definition[source.enemies.Length]};
            for(int i=0;i<source.enemies.Length;i++)
            {
                var d=source.enemies[i];
                float factor=1;
                foreach(var w in weights)if(w.id==d.id)factor=w.multiplier;
                copy.enemies[i]=d.WithWeight(d.weight*factor);
            }
            return copy;
        }
    }
    public Profile[] biomes;
    public Profile Find(string id)=>Array.Find(biomes,p=>p.id==id);
    public static bool Battle(string kind)=>kind=="Battle" || kind=="Ambush" || kind=="Ruins" || kind=="Elite";
    public static string Roll(Drop[] table,float sample)
    {
        int total=0;
        foreach(var d in table)total+=d.weight;
        int n=(int)(Math.Min(.999999f,Math.Max(0,sample))*total);
        foreach(var d in table){n-=d.weight;if(n<0)return d.id;}
        return null;
    }
    public void Validate(Func<string,bool> item,Func<string,bool> art)
    {
        void Need(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
        bool Unit(float value)=>value>=0 && value<=1;
        Need(biomes!=null && biomes.Length==2 && !string.IsNullOrWhiteSpace(biomes[0].id) && biomes[0].minimum==1 &&
             !string.IsNullOrWhiteSpace(biomes[1].id) && biomes[0].id!=biomes[1].id,"Missing default or crystal biome");
        foreach(var p in biomes)
        {
            Need(p.minimum>=1 && p.recommended>=p.minimum && !string.IsNullOrWhiteSpace(p.title) &&
                !string.IsNullOrWhiteSpace(p.description) && !string.IsNullOrWhiteSpace(p.resources) &&
                art(p.icon) && Unit(p.chestChance) && Unit(p.enemyChance) && Unit(p.enemyShare) && Unit(p.lightStrength),
                "Invalid biome settings "+p.id);
            var ids=new HashSet<string>();
            foreach(var w in p.weights)
                Need(Array.IndexOf(EnemyRoster.Ids,w.id)>=0 && ids.Add(w.id) && w.multiplier>=0 && w.multiplier<=20,"Invalid biome weights");
            if(p.rooms.Length==0 && p==biomes[0])continue;
            Need(art(p.wall) && art(p.corner) && art(p.door) && p.damage>=0 && p.damage<=100 &&
                p.safeTime>=.3f && p.warningTime>=.4f && p.activeTime>=.2f && p.growthSeconds>=1,"Invalid effects");
            foreach(var group in new[]{p.chests,p.enemies,p.deposits,p.containers})
            {
                Need(group!=null && group.Length>0 && group.Length<=64,"Missing loot table");
                ids.Clear();
                foreach(var d in group)Need(item(d.id) && ids.Add(d.id) && d.weight>0 && d.weight<10000,"Invalid biome loot "+d.id);
            }
            ids.Clear();
            foreach(var v in p.rooms)
                Need(ids.Add(v.category) && !string.IsNullOrWhiteSpace(v.title) && art(v.floor) && art(v.prop) &&
                    (!(v.anomaly || v.growth) || Battle(v.category)),"Invalid room variation "+v.category);
            var kinds=Enum.GetNames(typeof(DungeonRoomKind));
            Need(ids.Count==kinds.Length,"Unexpected room mapping");
            foreach(string kind in kinds)Need(ids.Contains(kind),"Missing room "+kind);
        }
    }
}
