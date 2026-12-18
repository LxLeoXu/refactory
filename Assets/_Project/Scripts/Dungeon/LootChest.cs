using UnityEngine;
using UnityEngine.InputSystem;

public enum LootChestTier { Normal, Treasure, Rest, Elite, Boss }

// E otvorenie -> 1-3 itemy vypadnu na zem -> zbieranie cez existujuci ItemPickup.
public class LootChest : MonoBehaviour
{
        void OnEnable()=>RefactoryEnemyLootArtV030.Track(this,true);
    void OnDisable()=>RefactoryEnemyLootArtV030.Track(this,false);
    [Header("Interakcia")]
    public float interactionDistance = 2.5f;
    public LootChestTier tier = LootChestTier.Normal;

    [Header("Odmien")]
    public int minRewards = 1;
    public int maxRewards = 3;
    [Min(0f)] public float rewardScatterRadius = 1.2f;

    [Header("Nepovinne: mozes pouzit svoj pickup prefab")]
    public GameObject pickupPrefab;

    BiomeCatalog.Profile biome;
    public bool ResearchContainer {get;private set;}
    public void SetBiome(BiomeCatalog.Profile profile,bool research)
    {
        biome=profile;ResearchContainer=research;
    }
    bool opened;
    Room coreRoom;
    public bool CoreCache=>coreRoom!=null;
    public void SetCore(Room owner)
    {
        if(coreRoom)return;
        coreRoom=owner;
        interactionDistance=1.7f;
        RollContents();
        UpdateSprite();
    }
    public bool IsOpened => opened;
    Transform player;
    SpriteRenderer spriteRenderer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = 4;
        UpdateSprite();
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    public void SetTier(LootChestTier newTier)
    {
        tier = newTier;
        if (tier == LootChestTier.Treasure || tier == LootChestTier.Elite || tier == LootChestTier.Boss)
        {
            minRewards = 2;
            maxRewards = 3;
        }
        else if (tier == LootChestTier.Rest)
        {
            minRewards = 1;
            maxRewards = 2;
        }
        UpdateSprite();
    }

    void UpdateSprite()
    {
        if (spriteRenderer == null) return;
        if(coreRoom){spriteRenderer.sprite=BossExpansion.Art(opened?"Empty":"Cache");return;}
        if(ResearchContainer)
        {
            spriteRenderer.sprite=DungeonBiomes.Art(opened?"Opened":"Container");
            return;
        }
        Sprite sprite = RefactorySpriteCatalog.Load(
            opened ? "DungeonTiles/chest_open" : "DungeonTiles/chest_closed");
        if (sprite != null) spriteRenderer.sprite = sprite;
    }

    void Update()
    {
        if (!RefactoryUILayout.CanDraw(this) || opened || Keyboard.current == null) return;
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (player == null || !CanInteract(player))
            return;
        PlayerStats stats = player.GetComponent<PlayerStats>();
        if (stats != null && stats.IsDead) return;
        if (Keyboard.current.eKey.wasPressedThisFrame) Open();
    }

    public void Open()
    {
        if (opened || !RefactoryUILayout.CanDraw(this)) return;
        if (player == null) player = GameObject.FindGameObjectWithTag("Player")?.transform;
        var stats = player != null ? player.GetComponent<PlayerStats>() : null;
        if (stats == null || stats.IsDead || !CanInteract(player)) return;
        if(coreRoom)
        {
            var pack=coreRoom.Overmind;
            int moved=coreRoom.Prizes.Transfer(pack.save.inventory.TryAddItem);
            opened=coreRoom.Prizes.Empty;
            UpdateSprite();
            if(moved>0){pack.Cue(pack.collect,SoundCue.Chest);RefactoryCombatFeelV030.Fx(transform.position,Color.cyan,6);}else GJGameMusic.Play(SoundCue.Invalid);
            GameplayFeedback.Show(opened?Loc.T("Overmind cache collected"):Loc.T("Free space and press E to collect the rest."));
            return;
        }
        opened = true;
        GJGameMusic.Play(SoundCue.Chest,transform.position);RefactoryCombatFeelV030.Fx(transform.position,Color.yellow,5);
        UpdateSprite();
        int count=RollContents();
        GameplayFeedback.Show(tier == LootChestTier.Boss ? Loc.T("Boss odmena: garantovane vylepsenie!") : Loc.T("Truhlica otvorena: ") + count + Loc.T(" odmien"));
    }

    int RollContents()
    {
        int count = Random.Range(Mathf.Max(1, minRewards), Mathf.Max(minRewards, maxRewards) + 1);
        for (int i = 0; i < count; i++)
        {
            string id = tier == LootChestTier.Boss && i == 0 ? (Random.value < .5f ? "weapon_upgrade" : "armor_upgrade") : RollItemId();
            bool bonus=biome!=null && (ResearchContainer && i==0 ||
                (tier!=LootChestTier.Boss || i!=0) && Random.value<biome.chestChance);
            if(bonus)id=BiomeCatalog.Roll(ResearchContainer && i==0?biome.containers:biome.chests,Random.value);
            int amount = tier == LootChestTier.Treasure ? Random.Range(2, 5) : Random.Range(1, 4);
            if (bonus || id == "research_data" || ItemDatabase.Find(id)?.IsFood == true || id == "health_potion" || id.EndsWith("_upgrade")) amount = 1;
            Vector2 direction = new Vector2(
                Mathf.Cos(i * Mathf.PI * 2f / count),
                Mathf.Sin(i * Mathf.PI * 2f / count));
            if(coreRoom){coreRoom.Prizes.Add(id,amount);continue;}
            SpawnPickup(id, amount, (Vector2)transform.position + direction * Mathf.Max(0f, rewardScatterRadius));
        }
        return count;
    }

    string RollItemId()
    {
        int value = Random.Range(0, 100);
        if ((tier==LootChestTier.Treasure && value>=30 && value<40) ||
            ((tier==LootChestTier.Elite || tier==LootChestTier.Boss) && value>=13 && value<25))
            return "research_data";
        switch (tier)
        {
            case LootChestTier.Treasure:
                if (value < 10) return "food_ration";
                if (value < 40) return "crystal";
                if (value < 60) return "weapon_part";
                if (value < 75) return "armor_plate";
                if (value < 90) return "health_potion";
                return "weapon_upgrade";
            case LootChestTier.Rest:
                if (value < 25) return "canned_food";
                if (value < 40) return "energy_bar";
                if (value < 55) return "food_ration";
                return value < 80 ? "health_potion" : "crystal";
            case LootChestTier.Boss:
            case LootChestTier.Elite:
                if (value < 8) return "nutrient_pack";
                if (value < 25) return "crystal";
                if (value < 50) return "weapon_part";
                if (value < 75) return "armor_plate";
                if (value < 90) return "health_potion";
                return "armor_upgrade";
            default:
                if (value < 12) return "mushroom";
                if (value < 20) return "canned_food";
                if (value < 25) return "energy_bar";
                if (value < 50) return "iron";
                if (value < 85) return "scrap";
                if (value < 95) return "crystal";
                return "health_potion";
        }
    }

    void SpawnPickup(string id, int amount, Vector2 position)
    {
        // Keep scattered rewards on this side of walls and outside solid props.
        foreach(var hit in Physics2D.LinecastAll(transform.position, position))
            if(!hit.collider.isTrigger && !hit.transform.IsChildOf(transform)) { position=transform.position; break; }
        foreach(var hit in Physics2D.OverlapCircleAll(position,.2f))
            if(!hit.isTrigger && !hit.transform.IsChildOf(transform) && hit.GetComponentInParent<PlayerStats>()==null) { position=transform.position; break; }
        GameObject go;
        if (pickupPrefab != null)
        {
            go = Instantiate(pickupPrefab, position, Quaternion.identity);
        }
        else
        {
            go = new GameObject("Pickup_" + id);
            go.transform.position = position;
            SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = RefactorySpriteCatalog.Load("ItemIcons/" + id);
            sprite.sortingOrder = 6;
            if (sprite.sprite == null)
            {
                Debug.LogWarning("Chest: chyba sprite ItemIcons/" + id);
            }
            go.transform.localScale = Vector3.one * 0.75f;
            CircleCollider2D collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.4f;
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }

        // Drz loot ako dieta miestnosti, aby ho RunManager pri navrate
        // do base vycistil spolu so zvyskom dungeonu.
        if (transform.parent != null) go.transform.SetParent(transform.parent, true);

        ItemPickup pickup = go.GetComponent<ItemPickup>();
        if (pickup == null) pickup = go.AddComponent<ItemPickup>();
        pickup.Setup(id, amount);

        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Sprite matchingIcon = RefactorySpriteCatalog.Load("ItemIcons/" + id);
            if (matchingIcon != null) sr.sprite = matchingIcon;
        }
    }

    public bool CanInteract(Transform actor)
    {
        if(coreRoom && !coreRoom.IsCleared)return false;
        if (actor == null || Vector2.Distance(actor.position, transform.position) > interactionDistance) return false;
        foreach (var hit in Physics2D.LinecastAll(actor.position, transform.position))
        {
            var collider = hit.collider;
            if (collider == null || collider.isTrigger || collider.transform.IsChildOf(actor) || collider.transform.IsChildOf(transform)) continue;
            return false;
        }
        return true;
    }

    void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this)) return;
        using (RefactoryUILayout.Begin(this))
        {
            if (opened || player == null) return;
            if (!CanInteract(player)) return;
            Rect box = new Rect((RefactoryUILayout.Width - 230f) / 2f, RefactoryUILayout.Height - 225f, 230f, 35f);
            GUI.Box(box,coreRoom?Loc.T("[E] Overmind cache"):ResearchContainer?Loc.T("[E] Research container"):Loc.T("[E] Truhlica - ") + tier);
        }
    }
}
