#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// REFACTORY v0.3 - Day 1.
/// Adds a SOUTHERN extension to the existing BaseRoom without changing factory stations,
/// prefab assets, scripts or the original floor. Run ONCE in Edit Mode.
/// Requires a scene object named BaseRoom with BaseGeometry/Floor.
/// </summary>
public static class REFACTORYBaseExpander
{
    // Change this number if you want more/less space. 0.50 = +50% floor height.
    private const float ExtraHeightFraction = 0.50f;
    private const int MaxFloorTiles = 900;
    private const string ExpansionName = "BaseExpansion_Day01";
    private const string MenuPath = "Tools/REFACTORY/v0.3/Day 1 - Expand Base South";

    [MenuItem(MenuPath)]
    public static void ExpandBase()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("REFACTORY", "Stop Play Mode before changing the scene.", "OK");
            return;
        }

        Transform room = FindBaseRoom();
        if (room == null)
        {
            EditorUtility.DisplayDialog("REFACTORY", "Cannot find an active scene object named BaseRoom. Open LevelScene first.", "OK");
            return;
        }

        if (room.Find(ExpansionName) != null)
        {
            EditorUtility.DisplayDialog("REFACTORY", "BaseExpansion_Day01 already exists. The tool will not expand the room twice. Use Ctrl+Z to undo the previous run.", "OK");
            return;
        }

        Transform geometry = room.Find("BaseGeometry");
        Transform floor = geometry != null ? geometry.Find("Floor") : null;
        if (floor == null || !TryGetRenderBounds(floor, out Bounds floorBounds))
        {
            EditorUtility.DisplayDialog("REFACTORY", "Cannot measure BaseGeometry/Floor. It needs a visible SpriteRenderer, TilemapRenderer or another Renderer (including children). No changes made.", "OK");
            return;
        }

        SpriteRenderer tileSample = FindFloorTileSample(room, floor);
        if (tileSample == null || tileSample.sprite == null)
        {
            EditorUtility.DisplayDialog("REFACTORY", "No sprite found for the extension floor. Check BasePolishDecor/01_Floor_Overlays/Clean_Metal_Floor, or Floor. No changes made.", "OK");
            return;
        }

        float extraHeight = floorBounds.size.y * ExtraHeightFraction;
        float tileWidth = Mathf.Abs(tileSample.sprite.bounds.size.x * tileSample.transform.lossyScale.x);
        float tileHeight = Mathf.Abs(tileSample.sprite.bounds.size.y * tileSample.transform.lossyScale.y);
        bool canUseTiledRenderer = CanUseTiledRenderer(tileSample.sprite);

        if (!canUseTiledRenderer)
        {
            if (tileWidth < 0.01f || tileHeight < 0.01f)
            {
                EditorUtility.DisplayDialog("REFACTORY", "Floor tile has invalid dimensions. No changes made.", "OK");
                return;
            }
            int columns = Mathf.CeilToInt(floorBounds.size.x / tileWidth);
            int rows = Mathf.CeilToInt(extraHeight / tileHeight);
            if ((long)columns * rows > MaxFloorTiles)
            {
                EditorUtility.DisplayDialog("REFACTORY", "Extension would create too many separate sprites (" + ((long)columns * rows) + "). Set the source PNG Mesh Type to Full Rect so a single tiled SpriteRenderer can be used, then try again.", "OK");
                return;
            }
        }

        string info = "Expand BaseRoom down by " + Mathf.RoundToInt(ExtraHeightFraction * 100f) + "% of the current floor height?\n\n" +
                      "The tool will create a floor extension, move Wall_S, attempt to extend Wall_E/Wall_W, " +
                      "move BaseSpawn and create a DungeonEntrancePlaceholder.\n\n" +
                      "Existing stations and scripts will NOT be changed.\n\n" +
                      "Make a backup of LevelScene or a Git commit before applying.";

        if (!EditorUtility.DisplayDialog("REFACTORY v0.3 - Day 1", info, "Expand Base", "Cancel"))
            return;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("REFACTORY - Expand Base South");

        GameObject expansion = new GameObject(ExpansionName);
        Undo.RegisterCreatedObjectUndo(expansion, "Create base extension");
        expansion.transform.SetParent(room, true);

        Vector3 newFloorCenter = new Vector3(floorBounds.center.x, floorBounds.min.y - extraHeight / 2f, floorBounds.center.z);
        int tileCount = BuildFloor(expansion.transform, tileSample, floor.GetComponentInChildren<SpriteRenderer>(true),
                                   floorBounds, extraHeight, newFloorCenter, canUseTiledRenderer);

        Transform south = geometry.Find("Wall_S");
        if (south != null)
        {
            Undo.RecordObject(south, "Move south wall");
            south.position += Vector3.down * extraHeight;
        }
        else Debug.LogWarning("REFACTORY: Wall_S not found. Move/build the south wall manually.");

        BuildWallExtension(expansion.transform, geometry.Find("Wall_W"), floorBounds.min.y, extraHeight, "WestWallExtension");
        BuildWallExtension(expansion.transform, geometry.Find("Wall_E"), floorBounds.min.y, extraHeight, "EastWallExtension");

        Transform spawn = room.Find("BaseSpawn");
        if (spawn != null)
        {
            Undo.RecordObject(spawn, "Move base spawn");
            Vector3 p = spawn.position;
            // Keeps the existing Z layer and puts the player in the new southern area.
            spawn.position = new Vector3(floorBounds.center.x, floorBounds.min.y - extraHeight * 0.35f, p.z);
        }
        else Debug.LogWarning("REFACTORY: BaseSpawn not found. Set the player spawn manually.");

        GameObject entrance = new GameObject("DungeonEntrancePlaceholder");
        Undo.RegisterCreatedObjectUndo(entrance, "Create dungeon entrance marker");
        entrance.transform.SetParent(expansion.transform, true);
        entrance.transform.position = new Vector3(floorBounds.center.x,
            floorBounds.min.y - extraHeight + Mathf.Min(1f, extraHeight * 0.20f), room.position.z);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(room.gameObject.scene);
        Selection.activeGameObject = expansion;
        EditorGUIUtility.PingObject(expansion);
        Debug.Log("REFACTORY DAY 1: Base extension created. New floor height +" +
                  Mathf.RoundToInt(ExtraHeightFraction * 100f) + "%. Floor tiles: " + tileCount +
                  ". Check wall colliders, BaseSpawn, decorations and scene-specific generation in Play Mode. Save with Ctrl+S after verifying.", room);
    }

    private static Transform FindBaseRoom()
    {
        Transform current = Selection.activeTransform;
        while (current != null)
        {
            if (current.name == "BaseRoom" && current.gameObject.scene.IsValid()) return current;
            current = current.parent;
        }
        foreach (Transform transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (transform.name == "BaseRoom" && transform.gameObject.scene.IsValid()) return transform;
        }
        return null;
    }

    private static bool TryGetRenderBounds(Transform root, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return found && bounds.size.x > 0.01f && bounds.size.y > 0.01f;
    }

    private static SpriteRenderer FindFloorTileSample(Transform room, Transform floor)
    {
        Transform overlays = room.Find("BasePolishDecor/01_Floor_Overlays/Clean_Metal_Floor");
        SpriteRenderer candidate = overlays != null ? overlays.GetComponentInChildren<SpriteRenderer>(true) : null;
        return candidate != null && candidate.sprite != null ? candidate : floor.GetComponentInChildren<SpriteRenderer>(true);
    }

    private static bool CanUseTiledRenderer(Sprite sprite)
    {
        string path = AssetDatabase.GetAssetPath(sprite);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        TextureImporterSettings settings = new TextureImporterSettings();
importer.ReadTextureSettings(settings);

return settings.spriteMeshType == SpriteMeshType.FullRect;
    }

    private static int BuildFloor(Transform parent, SpriteRenderer sample, SpriteRenderer originalFloor,
                                  Bounds floorBounds, float extraHeight, Vector3 center, bool useTiled)
    {
        int sortLayer = originalFloor != null ? originalFloor.sortingLayerID : sample.sortingLayerID;
        int sortOrder = originalFloor != null ? originalFloor.sortingOrder : sample.sortingOrder - 1;

        if (useTiled)
        {
            GameObject go = CreateSpriteObject("ExtendedFloor_Tiled", parent, sample, sortLayer, sortOrder);
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            // New objects use scale 1 in world units: SpriteRenderer.size is in local units.
            SetWorldScale(go.transform, Vector3.one);
            sr.size = new Vector2(floorBounds.size.x, extraHeight);
            CenterSpriteBounds(go.transform, sr, center);
            return 1;
        }

        // For sprites that are NOT imported as Full Rect, use true unscaled sprite tiles.
        float tileWidth = Mathf.Abs(sample.sprite.bounds.size.x * sample.transform.lossyScale.x);
        float tileHeight = Mathf.Abs(sample.sprite.bounds.size.y * sample.transform.lossyScale.y);
        int columns = Mathf.CeilToInt(floorBounds.size.x / tileWidth);
        int rows = Mathf.CeilToInt(extraHeight / tileHeight);
        int total = 0;
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                GameObject tile = CreateSpriteObject("Floor_" + row + "_" + column, parent, sample, sortLayer, sortOrder);
                SetWorldScale(tile.transform, AbsScale(sample.transform.lossyScale));
                Vector3 target = new Vector3(
                    floorBounds.min.x + tileWidth * (column + 0.5f),
                    floorBounds.min.y - tileHeight * (row + 0.5f),
                    center.z);
                CenterSpriteBounds(tile.transform, tile.GetComponent<SpriteRenderer>(), target);
                total++;
            }
        }
        return total;
    }

    private static void BuildWallExtension(Transform parent, Transform wall, float previousBottom, float extraHeight, string name)
    {
        if (wall == null)
        {
            Debug.LogWarning("REFACTORY: " + name + " could not be created - source wall missing.");
            return;
        }

        SpriteRenderer sample = wall.GetComponentInChildren<SpriteRenderer>(true);
        if (sample == null || sample.sprite == null || !CanUseTiledRenderer(sample.sprite))
        {
            Debug.LogWarning("REFACTORY: " + name + " skipped. The source wall needs a SpriteRenderer with a Full Rect sprite. Extend the wall and its collider manually.");
            return;
        }

        Bounds b = sample.bounds;
        GameObject go = CreateSpriteObject(name, parent, sample, sample.sortingLayerID, sample.sortingOrder);
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        SetWorldScale(go.transform, Vector3.one);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(b.size.x, extraHeight);
        Vector3 target = new Vector3(b.center.x, previousBottom - extraHeight * 0.5f, b.center.z);
        CenterSpriteBounds(go.transform, sr, target);

        // A non-trigger 2D boundary prevents the player from leaving the expanded room.
        BoxCollider2D collider = Undo.AddComponent<BoxCollider2D>(go);
        collider.size = sr.size;
        collider.offset = Vector2.zero;
    }

    private static GameObject CreateSpriteObject(string name, Transform parent, SpriteRenderer template, int sortingLayerId, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create base sprite");
        go.transform.SetParent(parent, true);
        SpriteRenderer sr = Undo.AddComponent<SpriteRenderer>(go);
        sr.sprite = template.sprite;
        sr.color = template.color;
        sr.flipX = template.flipX;
        sr.flipY = template.flipY;
        sr.sharedMaterial = template.sharedMaterial;
        sr.sortingLayerID = sortingLayerId;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private static Vector3 AbsScale(Vector3 scale)
    {
        return new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
    }

    private static void SetWorldScale(Transform transform, Vector3 targetWorldScale)
    {
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(
            targetWorldScale.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
            targetWorldScale.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
            targetWorldScale.z / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
    }

    private static void CenterSpriteBounds(Transform transform, SpriteRenderer sprite, Vector3 targetCenter)
    {
        // Handles sprites whose pivot is not centered.
        transform.position += targetCenter - sprite.bounds.center;
    }
}
#endif
