using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// REFACTORY v0.3 - Day 9: non-destructive visuals for procedurally generated rooms.
/// Add this ON THE OBJECT which owns DungeonGenerator (not under its generated children).
/// Never changes existing floors, wall sprites, colliders, or DungeonGenerator logic.
/// </summary>
[DisallowMultipleComponent]
public sealed class RefactoryDungeonArtV030 : MonoBehaviour
{
    [Header("Decals from Assets/_Project/Art/Textures")]
    public Sprite panel;
    public Sprite grate;
    public Sprite crack;
    public Sprite coolant;
    public Sprite rivets;
    public Sprite warning;
    public Sprite ruins;
    public Sprite marker;

    [Header("Visual Density")]
    [Range(0.01f, 0.13f)] public float decalDensity = 0.07f;
    [Range(3, 32)] public int maxDecalsPerRoom = 22;
    [Min(0.5f)] public float edgePadding = 1.7f;
    [Min(0.1f)] public float scanInterval = 0.4f;
    public bool placeCornerMarkers = true;
    public bool includeWallIndicators = true;

    private const string DecorName = "V030_DungeonDecor";
    private Coroutine scanner;

    private void OnEnable()
    {
        if (Application.isPlaying)
            scanner = StartCoroutine(WatchGeneratedRooms());
    }

    private void OnDisable()
    {
        if (scanner != null) StopCoroutine(scanner);
        scanner = null;
    }

    private IEnumerator WatchGeneratedRooms()
    {
        while (true)
        {
            // Rooms appear only when DungeonGenerator.Generate() runs (e.g. at the gate).
            // Only direct children are considered; no Find() across the whole scene.
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform room = transform.GetChild(i);
                if (!room.gameObject.activeInHierarchy || !room.name.StartsWith("Room ", StringComparison.Ordinal))
                    continue;
                if (room.Find(DecorName) != null) continue;

                Transform floor = room.Find("Floor");
                if (floor == null) continue;
                SpriteRenderer floorRenderer = floor.GetComponent<SpriteRenderer>();
                if (floorRenderer == null || floorRenderer.sprite == null) continue;

                Decorate(room, floor, floorRenderer);
            }
            yield return new WaitForSeconds(Mathf.Max(0.1f, scanInterval));
        }
    }

    private void Decorate(Transform room, Transform floor, SpriteRenderer floorRenderer)
    {
        // Be robust to either a tiled Room floor or an older scaled SpriteRenderer floor.
        Vector2 size = floorRenderer.drawMode == SpriteDrawMode.Simple
            ? Vector2.Scale(floorRenderer.sprite.bounds.size, new Vector2(
                Mathf.Abs(floor.localScale.x), Mathf.Abs(floor.localScale.y)))
            : floorRenderer.size;
        if (size.x < 4f || size.y < 4f) return;

        string kind = GetKind(room.name);
        Color accent = GetAccent(kind);
        int seed = StableHash(room.name + "#" + transform.name);
        System.Random random = new System.Random(seed);

        GameObject root = new GameObject(DecorName);
        root.transform.SetParent(room, false);
        root.transform.localPosition = Vector3.zero;

        int order = floorRenderer.sortingOrder + 1;
        int layer = floorRenderer.sortingLayerID;
        float halfX = size.x * 0.5f - edgePadding;
        float halfY = size.y * 0.5f - edgePadding;
        float baseX = floor.localPosition.x;
        float baseY = floor.localPosition.y;

        int count = Mathf.Clamp(Mathf.RoundToInt(size.x * size.y * decalDensity), 3,
            Mathf.Max(3, maxDecalsPerRoom));

        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(-halfX, halfX, (float)random.NextDouble());
            float y = Mathf.Lerp(-halfY, halfY, (float)random.NextDouble());

            // Avoid floor landmarks, chest position, entrances, and central battle/spawn area.
            if ((Mathf.Abs(x) < 2.0f && Mathf.Abs(y) < 2.2f) ||
                (Mathf.Abs(x) > halfX - 1f && Mathf.Abs(y) < 2.5f) ||
                (Mathf.Abs(y) > halfY - 1f && Mathf.Abs(x) < 2.5f))
                continue;

            Sprite sprite = PickDecal(random, kind);
            if (sprite == null) continue;

            Color tint = Color.Lerp(Color.white, accent, 0.17f);
            tint.a = 0.75f;
            if (sprite == coolant) tint = new Color(0.55f, 0.9f, 0.90f, 0.52f);
            if (sprite == warning) tint = new Color(1f, 0.86f, 0.54f, 0.90f);

            float scale = sprite == coolant ? 1.7f : sprite == panel ? 1.3f : 1f;
            Spawn(root.transform, "Decal_" + i, sprite, new Vector2(baseX + x, baseY + y),
                scale, tint, order, layer, random);
        }

        if (placeCornerMarkers && warning != null)
        {
            // Hazard/wayfinding cues near room corners, well clear of doorway centres.
            for (int k = 0; k < 4; k++)
            {
                float x = (k % 2 == 0 ? -1f : 1f) * (size.x * 0.5f - 1.3f);
                float y = (k < 2 ? -1f : 1f) * (size.y * 0.5f - 1.3f);
                Color markerTint = accent;
                markerTint.a = kind == "Boss" || kind == "Elite" ? 0.94f : 0.55f;
                Spawn(root.transform, "Corner_" + k, warning,
                    new Vector2(baseX + x, baseY + y), 1.05f,
                    markerTint, order, layer, random);
            }
        }

        if (marker != null && kind != "Battle")
        {
            // Small room-type sign near an outer corner; no collision or gameplay effect.
            Color labelTint = accent;
            labelTint.a = 0.94f;
            Spawn(root.transform, "RoomTypeSignal_" + kind, marker,
                new Vector2(baseX - size.x * 0.5f + 2.1f, baseY + size.y * 0.5f - 2.0f),
                1.25f, labelTint, order, layer, random);
        }

        if (includeWallIndicators && rivets != null)
        {
            // One small wall readout. Its sorting layer follows the existing wall art.
            for (int i = 0; i < room.childCount; i++)
            {
                Transform wall = room.GetChild(i);
                if (wall.name != "Wall") continue;
                SpriteRenderer wallRenderer = wall.GetComponent<SpriteRenderer>();
                if (wallRenderer == null) continue;
                Vector2 wallSize = wallRenderer.drawMode == SpriteDrawMode.Simple
                    ? Vector2.Scale(wallRenderer.sprite.bounds.size,
                        new Vector2(Mathf.Abs(wall.localScale.x), Mathf.Abs(wall.localScale.y)))
                    : wallRenderer.size;
                if (wallSize.x <= 5f || wallSize.x <= wallSize.y * 2f) continue;
                Color light = accent;
                light.a = 0.65f;
                Spawn(root.transform, "WallIndicator", rivets,
                    new Vector2(wall.localPosition.x, wall.localPosition.y),
                    0.85f, light, wallRenderer.sortingOrder + 1,
                    wallRenderer.sortingLayerID, random);
                break;
            }
        }
    }

    private Sprite PickDecal(System.Random random, string kind)
    {
        int value = random.Next(100);
        if (kind == "Ruins" && value < 32 && ruins != null) return ruins;
        if ((kind == "Boss" || kind == "Elite" || kind == "Trap") &&
            value < 36 && warning != null) return warning;
        if (kind == "Rest" && value < 35 && coolant != null) return coolant;
        if (value < 23) return crack;
        if (value < 47) return grate;
        if (value < 71) return panel;
        if (value < 86) return coolant;
        return rivets;
    }

    private static string GetKind(string name)
    {
        int start = name.LastIndexOf('(');
        int end = name.LastIndexOf(')');
        return start >= 0 && end > start ? name.Substring(start + 1, end - start - 1) : "Battle";
    }

    private static Color GetAccent(string kind)
    {
        switch (kind)
        {
            case "Boss": return new Color(1f, 0.35f, 0.24f);
            case "Elite": return new Color(1f, 0.59f, 0.23f);
            case "Trap": return new Color(1f, 0.60f, 0.27f);
            case "Ambush": return new Color(0.98f, 0.41f, 0.33f);
            case "Treasure": return new Color(1f, 0.84f, 0.42f);
            case "Supply": return new Color(0.48f, 0.90f, 0.71f);
            case "Rest": return new Color(0.45f, 0.93f, 0.63f);
            case "Ruins": return new Color(0.74f, 0.64f, 0.47f);
            case "Maze": return new Color(0.55f, 0.70f, 0.90f);
            case "Start": return new Color(0.37f, 0.82f, 1f);
            default: return new Color(0.60f, 0.76f, 0.91f);
        }
    }

    private static void Spawn(Transform root, string name, Sprite sprite, Vector2 position,
        float scale, Color color, int order, int layerId, System.Random random)
    {
        GameObject decoration = new GameObject(name);
        decoration.transform.SetParent(root, false);
        decoration.transform.localPosition = position;
        decoration.transform.localScale = new Vector3(scale, scale, 1f);
        decoration.transform.localRotation = Quaternion.Euler(0, 0, random.Next(4) * 90f);
        SpriteRenderer renderer = decoration.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingLayerID = layerId;
        renderer.sortingOrder = order;
        // Visual-only child: deliberately no Collider2D or Rigidbody2D.
    }

    private static int StableHash(string value)
    {
        unchecked
        {
            int hash = (int)2166136261;
            foreach (char character in value)
                hash = (hash ^ character) * 16777619;
            return hash;
        }
    }
}
