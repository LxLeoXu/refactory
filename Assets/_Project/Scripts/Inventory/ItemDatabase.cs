using System;
using System.Collections.Generic;
using UnityEngine;

public enum ItemRarity { Common, Uncommon, Rare, Epic }
[Serializable]
public class ItemData
{
    public string id, name, type, description;
    public int maxStack = 99;
    public ItemRarity rarity;
    [Min(0)] public float hungerRestore;
    [Min(0)] public float healthRestore;
    public bool IsFood => type == "Consumable" && (hungerRestore > 0 || healthRestore > 0);
    public string DescriptionWithEffects => !IsFood ? Loc.T(description) :
        Loc.T(description) + Loc.T("\nPravy klik: +") + hungerRestore.ToString("0.#") + Loc.T(" jedla") +
        (healthRestore > 0 ? " / +" + healthRestore.ToString("0.#") + " HP" : "");
}
[Serializable] public class ItemCollection { public ItemData[] items; }

public class ItemDatabase : MonoBehaviour
{
    public static ItemDatabase Instance { get; private set; }
    static Dictionary<string, ItemData> catalog;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Instance = null; catalog = null; }
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this; EnsureLoaded();
    }
    void OnDestroy() { if (Instance == this) Instance = null; }
    static void EnsureLoaded()
    {
        if (catalog != null) return;
        catalog = new Dictionary<string, ItemData>(StringComparer.Ordinal);
        var file = Resources.Load<TextAsset>("items");
        try
        {
            var data = file != null ? JsonUtility.FromJson<ItemCollection>(file.text) : null;
            if (data?.items != null)
                foreach (var item in data.items)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.id)) continue;
                    if (catalog.ContainsKey(item.id)) { Debug.LogWarning("Duplicate item: " + item.id); continue; }
                    item.maxStack = Mathf.Max(1, item.maxStack); catalog.Add(item.id, item);
                }
            // Optional definitions extend/override JSON without changing existing item IDs.
            foreach (var definition in Resources.LoadAll<ItemDefinition>("ItemDefinitions"))
            {
                var item = definition.data;
                if (item != null && !string.IsNullOrWhiteSpace(item.id) && item.maxStack > 0) catalog[item.id] = item;
            }
        }
        catch (Exception e) { Debug.LogError("Item database: " + e.Message); }
    }
    public static ItemData Find(string id)
    {
        EnsureLoaded(); return id != null && catalog.TryGetValue(id, out var data) ? data : null;
    }
    public ItemData GetItem(string id) => Find(id);
    public static string DisplayName(string id) => Loc.T(Find(id)?.name) ?? id;
    public static int StackLimit(string id) => Mathf.Max(1, Find(id)?.maxStack ?? 99);
    public static Color RarityColor(ItemRarity rarity) => rarity == ItemRarity.Epic ? new Color(.85f,.5f,1f)
        : rarity == ItemRarity.Rare ? new Color(.4f,.8f,1f) : rarity == ItemRarity.Uncommon ? new Color(.5f,1f,.65f) : Color.white;
}
