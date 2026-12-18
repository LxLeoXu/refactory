using System.Collections.Generic;
using UnityEngine;

public enum RoomType { Start, Normal, Boss }

public partial class Room : MonoBehaviour
{
    public Vector2Int gridPos;
    public RoomType type;
    internal BossExpansion Overmind;
    internal int BossLevel;
    internal OvermindRules.Cache Prizes;
    public bool IsCleared { get; private set; }

    const float WallThickness = 1f;
    const float DoorWidth = 3f;

    Vector2 size;
    bool[] connected;                                   // poradie: N, S, E, W
    readonly GameObject[] doors = new GameObject[4];

    GameObject[] enemyPrefabs;
    GameObject bossPrefab;
    Vector2Int enemyRange;
    CameraFollow cameraFollow;

    readonly List<GameObject> alive = new List<GameObject>();
    bool entered;
    public bool HasEntered => entered;
    public Vector2 Size => size;
    public bool HasExit(int direction) => connected != null && direction >= 0 && direction < connected.Length && connected[direction];
    bool locked;

    static Sprite whiteSprite;

    static Sprite White
    {
        get
        {
            if (whiteSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), tex.width);   // 1 sprite = 1 unit
            }
            return whiteSprite;
        }
    }

    public void Init(Vector2Int gridPos, RoomType type, Vector2 size, bool[] connected,
        GameObject[] enemyPrefabs, GameObject bossPrefab, Vector2Int enemyRange,
        CameraFollow cameraFollow, Color floorColor, Color wallColor, Color doorColor)
    {
        this.gridPos = gridPos;
        this.type = type;
        this.size = size;
        this.connected = connected;
        this.enemyPrefabs = enemyPrefabs;
        this.bossPrefab = bossPrefab;
        this.enemyRange = enemyRange;
        this.cameraFollow = cameraFollow;

        Build(floorColor, wallColor, doorColor);
    }

    void Build(Color floorColor, Color wallColor, Color doorColor)
    {
        float hw = size.x / 2f;
        float hh = size.y / 2f;
        float t = WallThickness;
        float gap = DoorWidth;

        Box("Floor", Vector2.zero, size, floorColor, -10, false);

        // steny s dierou uprostred každej strany
        float segW = (size.x - gap) / 2f;
        float segH = (size.y - gap) / 2f;
        float sx = gap / 2f + segW / 2f;
        float sy = gap / 2f + segH / 2f;

        foreach (int s in new[] { 1, -1 })
        {
            Box("Wall", new Vector2(sx, s * (hh - t / 2f)), new Vector2(segW, t), wallColor, -5, true);
            Box("Wall", new Vector2(-sx, s * (hh - t / 2f)), new Vector2(segW, t), wallColor, -5, true);
            Box("Wall", new Vector2(s * (hw - t / 2f), sy), new Vector2(t, segH), wallColor, -5, true);
            Box("Wall", new Vector2(s * (hw - t / 2f), -sy), new Vector2(t, segH), wallColor, -5, true);
        }

        // dvere vypĺňajú diery. Bez susedy = trvalá stena, so susedom = otvorené, kým sa nezamkne
        doors[0] = Box("Door_N", new Vector2(0, hh - t / 2f), new Vector2(gap, t), connected[0] ? doorColor : wallColor, -5, true);
        doors[1] = Box("Door_S", new Vector2(0, -(hh - t / 2f)), new Vector2(gap, t), connected[1] ? doorColor : wallColor, -5, true);
        doors[2] = Box("Door_E", new Vector2(hw - t / 2f, 0), new Vector2(t, gap), connected[2] ? doorColor : wallColor, -5, true);
        doors[3] = Box("Door_W", new Vector2(-(hw - t / 2f), 0), new Vector2(t, gap), connected[3] ? doorColor : wallColor, -5, true);

        for (int i = 0; i < 4; i++)
            doors[i].SetActive(!connected[i]);

        // trigger vnútri miestnosti (menší ako miestnosť, aby sa spustil až keď je hráč poriadne vnútri)
        BoxCollider2D trigger = gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = size - Vector2.one * (2f * t + 2f);
    }

    GameObject Box(string name, Vector2 localPos, Vector2 boxSize, Color color, int order, bool solid)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = new Vector3(boxSize.x, boxSize.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = White;
        sr.color = color;
        sr.sortingOrder = order;

        if (solid)
        {
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
        }
        return go;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        ApplyCameraBounds();

        if (entered) return;
        entered = true;
        if(Variation!=null && type!=RoomType.Boss)GameplayFeedback.Show(Variation.title);

        if (type == RoomType.Start)
        {
            IsCleared = true;
            return;
        }

        SpawnEnemies(other.transform);

        if (alive.Count > 0) Lock(true);
        else IsCleared = true;
    }

    void Update()
    {
        TickBiome();
        if (!locked) return;

        alive.RemoveAll(e => e == null);
        if (alive.Count == 0)
        {
            IsCleared = true;
            Lock(false);
            GJGameMusic.Play(SoundCue.Door,transform.position);
            GameplayFeedback.Show(type == RoomType.Boss ? Loc.T("BOSS PORAZENY - vyzdvihni odmenu, potom sa vrat do factory") : Loc.T("Miestnost vycistena"));
        }
    }

    public void ApplyCameraBounds()
    {
        if (cameraFollow == null) return;
        Vector2 c = transform.position;
        cameraFollow.SetBounds(c - size / 2f, c + size / 2f);
    }

    void Lock(bool state)
    {
        locked = state;
        for(int i=0;i<4;i++)if(thresholds[i])thresholds[i].color=state?new Color(1,.4f,.26f):new Color(.43f,1,.9f);
        for (int i = 0; i < 4; i++)
            if (connected[i]) doors[i].SetActive(state);
    }

    EnemyExpansion expansion;
    int expedition;
    bool eliteRoom;
    readonly Collider2D[] contacts=new Collider2D[12];
    public void SetExpansion(EnemyExpansion pack,int level,bool elite)
    {
        expansion=pack;expedition=level;eliteRoom=elite;
    }
    void SpawnEnemies(Transform player)
    {
        if(type==RoomType.Boss && Overmind){alive.Add(Overmind.Spawn(this));return;}
        if (type == RoomType.Boss && bossPrefab != null)
        {
            Spawn(bossPrefab, Vector2.zero);
            return;
        }

        if (enemyPrefabs == null || enemyPrefabs.Length == 0) return;
        var validPrefabs=new List<GameObject>();
        foreach(var prefab in enemyPrefabs) if(prefab!=null) validPrefabs.Add(prefab);
        if(validPrefabs.Count==0) return;
        Physics2D.SyncTransforms();

        RoomRoutes routes=null;
        var stats=player.GetComponentInParent<PlayerStats>();
        if(expansion && expansion.Roster!=null && stats)
        {
            routes=new RoomRoutes(transform.position,size);
            foreach(var col in GetComponentsInChildren<Collider2D>())
                if(col.enabled && !col.isTrigger)
                {
                    if(growth && col.gameObject==growth.gameObject)routes.BlockGrowth(col.bounds.min,col.bounds.max);
                    else routes.Block(col.bounds.min,col.bounds.max);
                }
            routes.Track(player.position,Time.time);
            if(growth){activeRoutes=routes;visitor=player;}
        }
        bool eliteUsed=false;
        int count = Random.Range(enemyRange.x, enemyRange.y + 1);
        if (type == RoomType.Boss) count *= 2;

        float mx = size.x / 2f - WallThickness - 2f;
        float my = size.y / 2f - WallThickness - 2f;

        for (int i = 0; i < count; i++)
        {
            var variant=routes==null?null:(Biome?.roster??expansion.Roster).Pick(expedition,eliteRoom,eliteUsed,Random.value,Random.value);
            Vector2 pos = Vector2.zero;
            bool found=false;
            for (int tries = 0; tries < 40; tries++)
            {
                pos = new Vector2(Random.Range(-mx, mx), Random.Range(-my, my));
                float dist = Vector2.Distance((Vector2)transform.position + pos, player.position);
                if (dist>4f && AvoidAnomaly(pos) && (routes==null || routes.Reachable(transform.TransformPoint(pos))) && IsSpawnPositionClear(pos)) { found=true; break; }
            }
            if(!found)continue;
            GameObject unit;
            if(variant==null)unit=Spawn(validPrefabs[Random.Range(0,validPrefabs.Count)],pos);
            else
            {
                unit=Spawn(expansion.template,pos);
                unit.GetComponent<Enemy>().Configure(expansion,variant,expedition,routes,stats.transform,stats);
                eliteUsed|=variant.elite;
            }
            if(expansion && Biome!=null && Biome.enemyChance>0 && Random.value<Biome.enemyChance &&
               unit.TryGetComponent<EnemyLoot>(out var loot))
            {
                loot.itemId=BiomeCatalog.Roll(Biome.enemies,Random.value);
                loot.pickupPrefab=expansion.pickup;loot.roomParent=transform;
                loot.minAmount=loot.maxAmount=1;
            }
        }
    }

    public bool IsSpawnPositionClear(Vector2 localPos)
    {
        Vector2 world=transform.TransformPoint(localPos);
        var filter=new ContactFilter2D{useTriggers=false};
        return Physics2D.OverlapBox(world,new Vector2(1.8f,1.8f),0f,filter,contacts)==0;
    }

    GameObject Spawn(GameObject prefab, Vector2 localPos)
    {
        GameObject e = Instantiate(prefab, transform);
        e.transform.localPosition = localPos;
        alive.Add(e);
        Physics2D.SyncTransforms();
        return e;
    }
}
