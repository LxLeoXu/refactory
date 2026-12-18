using System;
using System.Collections.Generic;
using UnityEngine;

// Logical sprite keys are independent of texture locations. The Resources asset
// holds serialized references so these sprites are also included in player builds.
public sealed class RefactorySpriteCatalog : ScriptableObject
{
    [Serializable]
    public struct Entry { public string key; public Sprite sprite; }
    public Entry[] entries = Array.Empty<Entry>();
    static RefactorySpriteCatalog instance;
    static Dictionary<string, Sprite> lookup;
    static bool attemptedLoad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache() { instance = null; lookup = null; attemptedLoad = false; }

    public static Sprite Load(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (!attemptedLoad)
        {
            attemptedLoad = true;
            instance = Resources.Load<RefactorySpriteCatalog>("RefactorySpriteCatalog");
            lookup = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            if (instance == null) Debug.LogError("RefactorySpriteCatalog asset is missing from Resources.");
            else foreach (var entry in instance.entries)
            {
                if (string.IsNullOrEmpty(entry.key)) continue;
                if (!lookup.TryAdd(entry.key, entry.sprite)) Debug.LogError("Duplicate sprite catalog key: " + entry.key);
            }
        }
        if (lookup.TryGetValue(key, out var sprite)) return sprite;
        // A catalog entry can replace any of these small shared pickup sprites.
        if (!key.StartsWith("ItemIcons/", StringComparison.Ordinal)) return null;
        string id = key.Substring("ItemIcons/".Length);
        if (ItemDatabase.Find(id)?.IsFood != true) return null;
        return lookup[key] = FoodIcon(id);
    }

    static Sprite FoodIcon(string id)
    {
        string[] rows;
        Color32 accent;
        switch (id)
        {
            case "mushroom":
                rows = new[] { "...####...", "..#++ox#..", ".#+xxxxo#.", "#xxoxxxxx#", "#++++++++#", ".###++###.", "...#++#...", "...#oo#...", "..#oooo#..", "...####..." };
                accent = new Color32(231,83,60,255); break;
            case "energy_bar":
                rows = new[] { "..........", "..........", "##########", "#o#xx++#o#", "#+#x++x#+#", "#o#++xx#o#", "##########", "..........", "..........", ".........." };
                accent = new Color32(255,172,46,255); break;
            case "canned_food":
                rows = new[] { "..######..", ".#++++++#.", ".#oooooo#.", ".#xxxxxx#.", ".#x++++x#.", ".#xx++xx#.", ".#xxxxxx#.", ".#oooooo#.", ".#++++++#.", "..######.." };
                accent = new Color32(219,100,35,255); break;
            case "food_ration":
                rows = new[] { "..........", ".########.", ".#oooooo#.", ".#xxxxxx#.", ".#++xx++#.", ".#xx++xx#.", ".#xxxxxx#.", ".#oooooo#.", ".########.", ".........." };
                accent = new Color32(119,187,86,255); break;
            default:
                rows = new[] { "...####...", "...#oo#...", "..#++++#..", ".#xxxxxx#.", ".#xx++xx#.", ".#x++++x#.", ".#xx++xx#.", ".#xxxxxx#.", ".#oooooo#.", "..######.." };
                accent = new Color32(41,197,201,255); break;
        }
        var pixels = new Color32[100];
        for (int y=0; y<10; y++)
        for (int x=0; x<10; x++)
        {
            char c = rows[9-y][x];
            pixels[y*10+x] = c=='#' ? new Color32(24,30,44,255) : c=='+' ? new Color32(255,242,196,255)
                : c=='o' ? new Color32(140,158,166,255) : c=='x' ? accent : default;
        }
        var texture = new Texture2D(10,10,TextureFormat.RGBA32,false) { name=id, filterMode=FilterMode.Point };
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,10,10),Vector2.one*.5f,10f,0,SpriteMeshType.FullRect);
    }
}
