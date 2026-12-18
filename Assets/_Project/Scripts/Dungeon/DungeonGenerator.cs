using System.Collections.Generic;
using UnityEngine;

// Connected dungeon layout, configurable traversal rooms and isolated generation randomness.
public class DungeonGenerator : MonoBehaviour
{
    [Header("Room content / future themes")]
    public DungeonContentProfile contentProfile;
    public int LastSeed { get; private set; }
    public System.Collections.Generic.IReadOnlyList<Room> GeneratedRooms => generatedRooms;
    readonly List<Room> generatedRooms = new List<Room>();

    [Header("Dungeon")]
    public bool generateOnStart = true;
    [Min(2)] public int roomCount = 10;
    public Vector2 roomSize = new Vector2(20f, 12f); // stredna velkost / povodne nastavenie
    [Tooltip("0 = iny nahodny dungeon pri kazdom behu")]
    public int seed = 0;

    [Header("Rozne velkosti miestnosti")]
    public bool useVariableRoomSizes = true;
    public Vector2 smallRoomSize = new Vector2(16f, 10f);
    public Vector2 largeRoomSize = new Vector2(28f, 18f);

    [Header("Referencie")]
    public Transform player;
    public CameraFollow cameraFollow;

    [Header("Nepriatelia")]
    public GameObject[] enemyPrefabs;
    public GameObject bossPrefab;
    public Vector2Int enemiesPerRoom = new Vector2Int(2, 5);

    [Header("Truhlice a typy miestnosti")]
    public GameObject chestPrefab;
    [Range(0f, 1f)] public float chestChanceInBattle = 0.25f;
    [Range(0f, 1f)] public float eliteRoomChance = 0.25f;
    [Range(0f, 1f)] public float ruinsRoomChance = 0.2f;
    [Range(0f, 1f)] public float ambushRoomChance = 0.2f;
    public bool useDungeonTileArt = true;
    public bool generateObstacles = true;
    public bool generateTraps = true;

    [Header("Postupna obtiaznost - kazda nova vyprava")]
    [Tooltip("Kazde zavolanie Generate() znamena dalsiu vypravu.")]
    public bool increaseDifficultyEachRun = true;
    [Min(1)] public int maxDifficultyLevel = 6;
    [Min(0)] public int extraRoomsPerRun = 2;
    [Min(2)] public int maxTotalRooms = 18;
    [Min(0)] public int extraEnemiesPerRun = 1;
    [Min(1)] public int depthStepsForExtraEnemy = 3;
    [Min(1)] public int maxEnemiesPerRoom = 12;
    [Range(0f, 0.25f)] public float eliteChanceIncreasePerRun = 0.05f;

    public int CurrentDungeonLevel { get; private set; }
    int generatedRunCount;
    public int NextLevel=>increaseDifficultyEachRun?Mathf.Clamp(generatedRunCount+1,1,Mathf.Max(1,maxDifficultyLevel)):1;

    [Header("Farby (ak nie su textury)")]
    public Color floorColor = new Color(0.18f, 0.18f, 0.22f);
    public Color wallColor = new Color(0.45f, 0.45f, 0.50f);
    public Color doorColor = new Color(0.65f, 0.40f, 0.20f);

    private static readonly Vector2Int[] Dirs = {
        Vector2Int.up, Vector2Int.down, Vector2Int.right, Vector2Int.left
    };

    void Start()
    {
        if (generateOnStart) Generate();
    }

    [ContextMenu("Regenerate")]
    public void Generate()
    {
        if(contentProfile==null) contentProfile=Resources.Load<DungeonContentProfile>("DungeonContentProfile");
        LastSeed=seed!=0 ? seed : Random.Range(1,int.MaxValue);
        var previousRandom=Random.state;
        try { Random.InitState(LastSeed); GenerateInternal(); }
        finally { Random.state=previousRandom; }
    }

    void GenerateInternal()
    {
        generatedRooms.Clear();
        // Pri opakovanych vypravach odstranime stary dungeon bez docasnych dvojitych colliderov.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject oldRoom = transform.GetChild(i).gameObject;
            oldRoom.SetActive(false);
            if (Application.isPlaying) Destroy(oldRoom);
            else DestroyImmediate(oldRoom);
        }

        // RunManager.StartRun() vola Generate() pri kazdej vyprave.
        // Pocitadlo patri instancii generatora, nie statickej premennej.
        generatedRunCount++;
        CurrentDungeonLevel = increaseDifficultyEachRun
            ? Mathf.Clamp(generatedRunCount, 1, Mathf.Max(1, maxDifficultyLevel))
            : 1;
        int targetRoomCount = Mathf.Min(
            Mathf.Max(2, maxTotalRooms),
            Mathf.Max(2, roomCount) + (CurrentDungeonLevel - 1) * Mathf.Max(0, extraRoomsPerRun));

        var plan=DungeonLayout.Build(targetRoomCount,LastSeed);
        var depth=plan.depth;
        var cells=plan.cells;
        var origin=Vector2Int.zero;
        var bossCell=plan.boss;
        var bossPack=GetComponent<BossExpansion>();
        bool crystalBoss=bossPack && bossPack.isActiveAndEnabled && bossPack.rules.Matches(bossPack.biomes.Active?.id,CurrentDungeonLevel);

        // Dalsie typy: pri >= 10 miestnostiach su zarucene Treasure, Rest,
        // Supply, Ambush, Ruins aj aspon jedna obycajna Battle room.
        List<Vector2Int> available = new List<Vector2Int>();
        foreach (Vector2Int c in cells)
            if (c != origin && c != bossCell) available.Add(c);

        for (int i = available.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Vector2Int tmp = available[i]; available[i] = available[j]; available[j] = tmp;
        }

        Dictionary<Vector2Int, DungeonRoomKind> special = new Dictionary<Vector2Int, DungeonRoomKind>();
        var guaranteed = new List<DungeonRoomKind> { DungeonRoomKind.Battle };
        if(generateTraps && (contentProfile==null || contentProfile.enableTrapRooms)) guaranteed.Add(DungeonRoomKind.Trap);
        if(generateObstacles && (contentProfile==null || contentProfile.enableMazeRooms)) guaranteed.Add(DungeonRoomKind.Maze);
        guaranteed.AddRange(new[]{DungeonRoomKind.Treasure,DungeonRoomKind.Rest,DungeonRoomKind.Supply,DungeonRoomKind.Ambush,DungeonRoomKind.Ruins});
        int countGuaranteed = Mathf.Min(available.Count, guaranteed.Count);
        for (int i = 0; i < countGuaranteed; i++) special[available[i]] = guaranteed[i];
        for (int i = countGuaranteed; i < available.Count; i++)
        {
            float eliteChance = Mathf.Clamp01(eliteRoomChance + (CurrentDungeonLevel-1)*eliteChanceIncreasePerRun);
            float trapChance=generateTraps && (contentProfile==null || contentProfile.enableTrapRooms) ? (contentProfile!=null ? contentProfile.trapWeight : 0.18f) : 0f;
            float mazeChance=generateObstacles && (contentProfile==null || contentProfile.enableMazeRooms) ? (contentProfile!=null ? contentProfile.mazeWeight : 0.14f) : 0f;
            float total=eliteChance+ruinsRoomChance+ambushRoomChance+trapChance+mazeChance;
            float roll=Random.value*Mathf.Max(1f,total+0.1f);
            DungeonRoomKind kind=roll<eliteChance ? DungeonRoomKind.Elite
                : (roll-=eliteChance)<ruinsRoomChance ? DungeonRoomKind.Ruins
                : (roll-=ruinsRoomChance)<ambushRoomChance ? DungeonRoomKind.Ambush
                : (roll-=ambushRoomChance)<trapChance ? DungeonRoomKind.Trap
                : (roll-=trapChance)<mazeChance ? DungeonRoomKind.Maze : DungeonRoomKind.Battle;
            special[available[i]] = kind;
        }

        // TRIK: vsetky miestnosti v tom istom STLpCI maju rovnaku sirku
        // a v tom istom RIADKU rovnaku vysku. Dvere preto presne licuju,
        // hoci jednotlive miestnosti maju rozne rozmery. Ziadne medzery!
        Dictionary<int, float> widths = new Dictionary<int, float>();
        Dictionary<int, float> heights = new Dictionary<int, float>();
        foreach (Vector2Int c in cells)
        {
            if (!widths.ContainsKey(c.x))
                widths.Add(c.x, PickDimension(smallRoomSize.x, roomSize.x, largeRoomSize.x));
            if (!heights.ContainsKey(c.y))
                heights.Add(c.y, PickDimension(smallRoomSize.y, roomSize.y, largeRoomSize.y));
        }

        // One-unit passages accommodate the player's 0.65-unit collision footprint.
        // Expand the complete row/column so shared door centres still line up.
        Vector2 mazeMinimum=contentProfile!=null ? contentProfile.minimumMazeSize : new Vector2(26f,20f);
        float pitch=Mathf.Clamp(contentProfile!=null ? contentProfile.mazeCellSize : 1f,1f,3f);
        foreach(var pair in special)
            if(pair.Value==DungeonRoomKind.Maze)
            {
                widths[pair.Key.x]=Mathf.Max(widths[pair.Key.x],mazeMinimum.x,5f*pitch+4f);
                heights[pair.Key.y]=Mathf.Max(heights[pair.Key.y],mazeMinimum.y,5f*pitch+4f);
            }

        if(crystalBoss)
        {
            widths[bossCell.x]=Mathf.Max(widths[bossCell.x],22);
            heights[bossCell.y]=Mathf.Max(heights[bossCell.y],16);
        }
        Dictionary<Vector2Int, Vector2> positions = new Dictionary<Vector2Int, Vector2>();
        Dictionary<Vector2Int, Vector2> sizes = new Dictionary<Vector2Int, Vector2>();
        foreach (Vector2Int c in cells)
        {
            Vector2 actualSize = new Vector2(widths[c.x], heights[c.y]);
            sizes[c] = actualSize;
            positions[c] = new Vector2(AxisCenter(c.x, widths), AxisCenter(c.y, heights));
        }

        if (useDungeonTileArt) CreateBackground(cells, positions, sizes);

        var expansion=GetComponent<EnemyExpansion>();
        var selector=GetComponent<DungeonBiomes>();
        var profile=selector?selector.Active:null;
        bool themed=profile!=null && profile.rooms.Length>0;
        bool tiles=useDungeonTileArt || themed;
        Room startRoom = null;
        foreach (Vector2Int c in cells)
        {
            DungeonRoomKind kind = c == origin ? DungeonRoomKind.Start
                : c == bossCell ? DungeonRoomKind.Boss : special[c];
            RoomType roomType = kind == DungeonRoomKind.Start ? RoomType.Start
                : kind == DungeonRoomKind.Boss ? RoomType.Boss : RoomType.Normal;

            bool[] connected = new bool[4];
            for (int i = 0; i < 4; i++) connected[i] = depth.ContainsKey(c + Dirs[i]);

            GameObject go = new GameObject("Room " + c.x + "," + c.y + " (" + kind + ")");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = positions[c];

            bool peaceful = kind == DungeonRoomKind.Treasure || kind == DungeonRoomKind.Rest
                || kind == DungeonRoomKind.Supply || kind == DungeonRoomKind.Maze;
            GameObject[] enemies = peaceful ? new GameObject[0] : enemyPrefabs;
            Vector2Int amount = peaceful ? Vector2Int.zero : enemiesPerRoom;
            if (kind == DungeonRoomKind.Trap) amount = new Vector2Int(2, 3);
            if (kind == DungeonRoomKind.Elite) amount += new Vector2Int(2, 2);
            if (kind == DungeonRoomKind.Ambush) amount += new Vector2Int(3, 3);
            if (kind == DungeonRoomKind.Ruins) amount += new Vector2Int(1, 1);

            // V kazdej dalsej vyprave narasta pocet nepriatelov.
            // Dalej od startu (podla depth) ich je o nieco viac.
            // Mierumilovne miestnosti nechavame prazdne, bossa urcuje Room.cs.
            if (!peaceful && kind != DungeonRoomKind.Start && kind != DungeonRoomKind.Boss)
            {
                int extra = (CurrentDungeonLevel - 1) * Mathf.Max(0, extraEnemiesPerRun)
                    + depth[c] / Mathf.Max(1, depthStepsForExtraEnemy);
                int cap = Mathf.Max(1, maxEnemiesPerRoom);
                if (kind == DungeonRoomKind.Trap) cap = Mathf.Min(cap, 4);
                int low = Mathf.Clamp(Mathf.Min(amount.x, amount.y) + extra, 1, cap);
                int high = Mathf.Clamp(Mathf.Max(amount.x, amount.y) + extra, low, cap);
                amount = new Vector2Int(low, high);
            }

            Room room = go.AddComponent<Room>();
            room.Init(c, roomType, sizes[c], connected, enemies, bossPrefab, amount,
                cameraFollow, floorColor, wallColor, doorColor);

            if(!peaceful && roomType==RoomType.Normal && expansion && expansion.isActiveAndEnabled)
                room.SetExpansion(expansion,CurrentDungeonLevel,kind==DungeonRoomKind.Elite);

            // Room.Build() uklada skutocne rozmery sten do localScale.
            // Ulozime ich SKOR, nez DungeonRoomExtras nastavi tiled sprity.
            Dictionary<Transform, Vector2> roomGeometry = tiles
                ? CaptureRoomGeometry(go.transform)
                : null;

            DungeonRoomExtras extras = go.AddComponent<DungeonRoomExtras>();
            extras.Setup(room, kind, chestPrefab, tiles, chestChanceInBattle,
                sizes[c], generateObstacles && (!themed || kind==DungeonRoomKind.Boss) && !(crystalBoss && kind==DungeonRoomKind.Boss), generateTraps, contentProfile, unchecked(LastSeed ^ c.x*73856093 ^ c.y*19349663));
            generatedRooms.Add(room);

            // Bez ohladu na to, ci Extras nastavil scale na 0.32,
            // obnovime presnu velkost stien, dveri a podlahy aj ich colliderov.
            if (useDungeonTileArt)
                RestoreRoomGeometry(roomGeometry);

            if(profile!=null)room.Dress(profile,kind,generateObstacles,generateTraps);
            room.Detail(peaceful || kind==DungeonRoomKind.Start);
            if(crystalBoss && roomType==RoomType.Boss)bossPack.Prepare(room,CurrentDungeonLevel);
            if (kind == DungeonRoomKind.Start) startRoom = room;
        }

        if (startRoom != null)
        {
            if (player != null) player.position = startRoom.transform.position;
            startRoom.ApplyCameraBounds();
            if(cameraFollow)cameraFollow.SnapToTarget();
        }
        Debug.Log("Dungeon V4: seed " + LastSeed + ", vyprava " + generatedRunCount +
            ", obtiaznost " + CurrentDungeonLevel + "/" + maxDifficultyLevel +
            ", miestnosti " + cells.Count + ", boss " + bossCell);
    }

    // Tieto metody upravuju LEN geometriu vytvorenu v Room.Init().
    // Prekazky, truhlice, pasce a nepriatelov nechavaju bez zmeny.
    static Dictionary<Transform, Vector2> CaptureRoomGeometry(Transform roomRoot)
    {
        var originalSizes = new Dictionary<Transform, Vector2>();

        foreach (Transform child in roomRoot)
        {
            bool isFloor = child.name == "Floor";
            bool isWall = child.name == "Wall";
            bool isDoor = child.name.StartsWith("Door_");
            if (!isFloor && !isWall && !isDoor) continue;

            // Room.Box() vytvara 1x1 sprite/collider a rozmery dava do scale.
            originalSizes.Add(child, new Vector2(child.localScale.x, child.localScale.y));
        }

        return originalSizes;
    }

    static void RestoreRoomGeometry(Dictionary<Transform, Vector2> originalSizes)
    {
        if (originalSizes == null) return;

        foreach (var entry in originalSizes)
        {
            Transform part = entry.Key;
            if (part == null) continue;
            Vector2 size = entry.Value;

            // Tiled SpriteRenderer.size je v lokalnych jednotkach,
            // preto musi byt Transform.localScale = (1, 1, 1).
            part.localScale = Vector3.one;

            SpriteRenderer sr = part.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
            }

            // Room.Box() povodne pouzival collider 1x1 so scale.
            // Po zmene scale musime zvacsit collider, aby hrac nepresiel stenou.
            BoxCollider2D collider = part.GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                collider.size = size;
                collider.offset = Vector2.zero;
            }
        }
    }

    float PickDimension(float small, float medium, float large)
    {
        if (!useVariableRoomSizes) return Mathf.Max(10f, medium);
        int roll = Random.Range(0, 3);
        return Mathf.Max(10f, roll == 0 ? small : roll == 1 ? medium : large);
    }

    static float AxisCenter(int index, Dictionary<int, float> dimension)
    {
        if (index == 0) return 0f;
        float center = 0f;
        if (index > 0)
        {
            for (int i = 1; i <= index; i++)
                center += (dimension[i - 1] + dimension[i]) * 0.5f;
        }
        else
        {
            for (int i = -1; i >= index; i--)
                center -= (dimension[i + 1] + dimension[i]) * 0.5f;
        }
        return center;
    }

    void CreateBackground(List<Vector2Int> cells,
        Dictionary<Vector2Int, Vector2> positions, Dictionary<Vector2Int, Vector2> sizes)
    {
        Sprite sprite = RefactorySpriteCatalog.Load("DungeonTiles/background_void");
        if (sprite == null || cells.Count == 0) return;

        Vector2 low = positions[cells[0]] - sizes[cells[0]] * 0.5f;
        Vector2 high = positions[cells[0]] + sizes[cells[0]] * 0.5f;
        foreach (Vector2Int c in cells)
        {
            low = Vector2.Min(low, positions[c] - sizes[c] * 0.5f);
            high = Vector2.Max(high, positions[c] + sizes[c] * 0.5f);
        }
        GameObject bg = new GameObject("DungeonBackground");
        bg.transform.SetParent(transform, false);
        Vector2 start = low - Vector2.one * 10f;
        Vector2 extent = (high - low) + Vector2.one * 20f;
        Vector2 tileSize = sprite.rect.size / sprite.pixelsPerUnit;
        // A single tiled renderer for the whole map can exceed Unity's mesh limit.
        Vector2 chunkSize = tileSize * 24f;
        int columns = Mathf.CeilToInt(extent.x / chunkSize.x);
        int rows = Mathf.CeilToInt(extent.y / chunkSize.y);
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < columns; x++)
        {
            Vector2 offset = new Vector2(x * chunkSize.x, y * chunkSize.y);
            Vector2 size = Vector2.Min(chunkSize, extent - offset);
            if (size.x <= 0f || size.y <= 0f) continue;
            var chunk = new GameObject("Background tiles").AddComponent<SpriteRenderer>();
            chunk.transform.SetParent(bg.transform, false);
            chunk.transform.localPosition = start + offset + size * .5f;
            chunk.sprite = sprite;
            chunk.drawMode = SpriteDrawMode.Tiled;
            chunk.size = size;
            chunk.sortingOrder = -50;
        }
    }

    int CountNeighbours(Vector2Int cell, Dictionary<Vector2Int, int> occupied)
    {
        int n = 0;
        foreach (Vector2Int direction in Dirs)
            if (occupied.ContainsKey(cell + direction)) n++;
        return n;
    }
}
