using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent,RequireComponent(typeof(DungeonGenerator))]
public sealed class EnemyExpansion : MonoBehaviour
{
    public TextAsset definitions;
    public GameObject template,pickup;
    public AudioClip alert,warning,defeat;
    public EnemyRoster Roster {get;private set;}
    public static readonly string[] Frames={"Idle","Breathe","Step","Stride","Attack","Hit","Down","Fade"};
    public static readonly string[] Signs={"Elite","Warning","Crystal","Aim","Bar"};
    public static string Key(string name)=>"IndustrialEnemies/"+name;
    readonly Dictionary<string,Sprite[]> frames=new Dictionary<string,Sprite[]>();
    public Sprite[] Art(string id)=>frames[id];
    readonly Dictionary<string,Sprite> signs=new Dictionary<string,Sprite>();
    public Sprite Sign(string name)=>signs[name];

    public bool Check(out string result)
    {
        try
        {
            if(!definitions || !template || !pickup || !pickup.GetComponent<ItemPickup>() ||
                !template.GetComponent<EnemyLoot>() || !template.GetComponent<BoxCollider2D>() ||
                !template.GetComponent<Rigidbody2D>() || !template.GetComponent<SpriteRenderer>() ||
                template.GetComponentsInChildren<Enemy>(true).Length!=1 || !template.GetComponent<Enemy>() ||
                template.GetComponent<Enemy>().behavior==EnemyBehavior.Boss)
                throw new InvalidOperationException("Missing or incompatible Enemy template / pickup");
            var roster=JsonUtility.FromJson<EnemyRoster>(definitions.text);
            roster.Validate(id=>!string.IsNullOrEmpty(id) && ItemDatabase.Find(id)!=null);
            frames.Clear();
            Sprite Load(string key)
            {
                var image=RefactorySpriteCatalog.Load(Key(key));
                if(!image)throw new InvalidOperationException("Missing sprite "+Key(key));
                return image;
            }
            foreach(string sign in Signs)signs[sign]=Load(sign);
            foreach(var d in roster.enemies)
            {
                var set=new Sprite[Frames.Length];
                for(int i=0;i<set.Length;i++)set[i]=Load(d.id+"_"+Frames[i]);
                frames.Add(d.id,set);
            }
            Roster=roster;
            result="Six enemy variants, loot, template and 53 sprites";
            return true;
        }
        catch(Exception ex){result=ex.Message;return false;}
    }
    void Awake()
    {
        if(!Check(out var error)){enabled=false;Debug.LogError(error,this);}
    }
}
