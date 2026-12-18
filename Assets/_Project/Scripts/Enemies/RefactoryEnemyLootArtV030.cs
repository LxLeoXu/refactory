using System;
using System.Collections.Generic;

using UnityEngine;

// Day 12: visual-only skinning for procedural enemies and world pickups.
// Does not write gameplay fields, replace prefabs, or change colliders/transforms.
[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public class RefactoryEnemyLootArtV030 : MonoBehaviour
{
    [Header("Categories")]
    public bool styleEnemies = true;
    public bool stylePickups = true;
    public bool styleDungeonChests = true;
    public bool preserveSpriteSize = true;
    [Min(0.1f)] public float scanInterval = 0.25f;

    [Header("Enemy sprites")]
    public Sprite chaser, runner, shooter, tank, boss;
    [Header("World loot sprites")]
    public Sprite scrap, iron, crystal, potion, metalPlate, armorPlate, weaponPart;
    [Header("Dungeon chest states")]
    public Sprite chestClosed, chestOpen;

    [Header("Play Mode diagnostics (live counts)")]
    [SerializeField] private int styledEnemies;
    [SerializeField] private int styledPickups;
    [SerializeField] private int styledChests;

    private sealed class SkinState
    {
        public Sprite original;
        public Sprite applied;
    }

    private readonly Dictionary<SpriteRenderer, SkinState> states = new();
    private readonly Dictionary<(Sprite source, Sprite original), Sprite> variants = new();
    private readonly List<SpriteRenderer> remove = new();
    private readonly HashSet<SpriteRenderer> visited = new();
    private float nextScan;
    static readonly HashSet<MonoBehaviour> targets=new HashSet<MonoBehaviour>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearTargets()=>targets.Clear();
    internal static void Track(MonoBehaviour item,bool enabled)
    {
        if(enabled)targets.Add(item);else targets.Remove(item);
    }
    private void OnEnable() { nextScan = 0f; }

    private void LateUpdate()
    {
        if (Time.timeScale<=0 || Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + Mathf.Max(0.1f, scanInterval);
        Refresh();
    }

    private void Refresh()
    {
        styledEnemies = styledPickups = styledChests = 0;
        visited.Clear();
        foreach (MonoBehaviour component in targets)
        {
            if (component == null || !component.isActiveAndEnabled) continue;
            string type = component.GetType().Name;
            if (type == "Enemy" && styleEnemies)
            {
                if(component is Enemy enemy && enemy.Industrial)continue;
                // The existing Forge Heart has its own phase visuals. Leave it alone.
                if (component.GetComponent("GJForgeHeartBoss") != null ||
                    component.name.IndexOf("ForgeHeart", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (Apply(component, EnemyArt(component))) styledEnemies++;
            }
            else if (type == "ItemPickup" && stylePickups)
            {
                if (Apply(component, PickupArt(component))) styledPickups++;
            }
            else if (type == "LootChest" && styleDungeonChests)
            {
                if(component is LootChest chest && (chest.ResearchContainer || chest.CoreCache))continue;
                if (Apply(component, ChestArt(component))) styledChests++;
            }
        }
        // Restore when a category is disabled or an object is no longer eligible.
        remove.Clear();
        foreach (var pair in states)
        {
            if (pair.Key == null || !visited.Contains(pair.Key))
            {
                Restore(pair.Key, pair.Value);
                remove.Add(pair.Key);
            }
        }
        foreach (SpriteRenderer renderer in remove) states.Remove(renderer);
    }

    private Sprite EnemyArt(MonoBehaviour component)
    {
        switch(((Enemy)component).behavior)
        {
            case EnemyBehavior.Chaser:return chaser;
            case EnemyBehavior.Runner:return runner;
            case EnemyBehavior.Shooter:return shooter;
            case EnemyBehavior.Tank:return tank;
            case EnemyBehavior.Boss:return boss;
            default:return null;
        }
    }

    private Sprite PickupArt(MonoBehaviour component)
    {
        string id=((ItemPickup)component).itemId;
        if (string.IsNullOrEmpty(id)) return null;
        switch (id.Trim().ToLowerInvariant().Replace(' ', '_'))
        {
            case "scrap": return scrap;
            case "research_data": return RefactorySpriteCatalog.Load("ItemIcons/research_data");
            case "iron": return iron;
            case "crystal": return crystal;
            case "health_potion": case "potion": return potion;
            case "metal_plate": return metalPlate;
            case "armor_plate": return armorPlate;
            case "weapon_part": return weaponPart;
            default: return null; // leave upgrades and other unknown items unchanged
        }
    }

    private Sprite ChestArt(MonoBehaviour component)=>((LootChest)component).IsOpened?chestOpen:chestClosed;

    private static SpriteRenderer FindRenderer(MonoBehaviour component)
    {
        SpriteRenderer root = component.GetComponent<SpriteRenderer>();
        if (root != null) return root;
        SpriteRenderer[] children = component.GetComponentsInChildren<SpriteRenderer>();
        return children.Length == 1 ? children[0] : null;
    }

    private bool Apply(MonoBehaviour component, Sprite source)
    {
        if (source == null) return false;
        SpriteRenderer renderer = FindRenderer(component);
        if (renderer == null || !renderer.enabled || renderer.drawMode != SpriteDrawMode.Simple) return false;
        // Never replace a renderer driven by an Animator or legacy Animation.
        if (renderer.GetComponentInParent<Animator>() != null || renderer.GetComponentInParent<Animation>() != null)
            return false;
        visited.Add(renderer);
        if (!states.TryGetValue(renderer, out SkinState state))
        {
            state = new SkinState { original = renderer.sprite };
            states.Add(renderer, state);
        }
        else if (renderer.sprite != state.applied)
        {
            // Existing chest/pickup code may assign a sprite after spawning or opening.
            state.original = renderer.sprite;
        }
        Sprite replacement = MatchSize(source, state.original);
        if (renderer.sprite != replacement) renderer.sprite = replacement;
        state.applied = replacement;
        return true;
    }

    private Sprite MatchSize(Sprite source, Sprite original)
    {
        if (!preserveSpriteSize || original == null || source == original || source.packed) return source;
        var key = (source, original);
        if (variants.TryGetValue(key, out Sprite existing) && existing != null) return existing;
        // Match the largest local dimension, keep the new art's aspect ratio and old pivot.
        // No changes to the GameObject scale or collider dimensions.
        float extent = Mathf.Max(original.bounds.size.x, original.bounds.size.y);
        Rect rect = source.rect;
        if (extent <= 0.001f || original.rect.width <= 0f || original.rect.height <= 0f) return source;
        float ppu = Mathf.Max(rect.width, rect.height) / extent;
        Vector2 pivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
        pivot.x = Mathf.Clamp01(pivot.x);
        pivot.y = Mathf.Clamp01(pivot.y);
        Sprite variant = Sprite.Create(source.texture, rect, pivot, ppu, 0, SpriteMeshType.FullRect, Vector4.zero, false);
        variant.name = source.name + "_Sized";
        variants[key] = variant;
        return variant;
    }

    private static void Restore(SpriteRenderer renderer, SkinState state)
    {
        if (renderer != null && renderer.sprite == state.applied) renderer.sprite = state.original;
    }

    private void OnDisable()
    {
        foreach (var pair in states) Restore(pair.Key, pair.Value);
        states.Clear();
        styledEnemies = styledPickups = styledChests = 0;
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in variants.Values) if (sprite != null) Destroy(sprite);
        variants.Clear();
    }
}
