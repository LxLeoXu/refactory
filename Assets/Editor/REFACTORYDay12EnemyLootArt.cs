using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class REFACTORYDay12EnemyLootArt
{
    private const string Menu = "Tools/REFACTORY/v0.3/";
    private const string RootName = "REFACTORY_Day12_Art";
    private static readonly string[] Names = { "Chaser", "Runner", "Shooter", "Tank", "Boss", "Scrap", "Iron", "Crystal", "Potion", "MetalPlate", "ArmorPlate", "WeaponPart", "Chest_Closed", "Chest_Open" };
    private static readonly string[] Fields = { "chaser", "runner", "shooter", "tank", "boss", "scrap", "iron", "crystal", "potion", "metalPlate", "armorPlate", "weaponPart", "chestClosed", "chestOpen" };

    [MenuItem(Menu + "Day 12 - Install Enemy and Loot Art")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Day 12: exit Play Mode before installing."); return; }
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name != "LevelScene")
        { Debug.LogWarning("Day 12: open LevelScene and make it the active scene first."); return; }
        var paths = new string[Names.Length];
        bool missing = false;
        for (int i = 0; i < Names.Length; i++)
        {
            paths[i] = FindTexture("D12_" + Names[i]);
            if (paths[i] == null) missing = true;
        }
        if (missing) { Debug.LogError("Day 12: installation stopped. Fix missing or duplicate PNGs listed above, then retry."); return; }
        var sprites = new Sprite[Names.Length];
        for (int i = 0; i < Names.Length; i++)
        {
            sprites[i] = ImportSprite(paths[i]);
            if (sprites[i] == null) { Debug.LogError("Day 12: failed to import " + paths[i]); return; }
        }
        List<RefactoryEnemyLootArtV030> existing = FindInScene<RefactoryEnemyLootArtV030>(scene);
        if (existing.Count > 1) { Debug.LogError("Day 12: multiple art components found. Keep only one, then retry."); return; }
        RefactoryEnemyLootArtV030 art;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("REFACTORY Day 12 Install");
        if (existing.Count == 1) art = existing[0];
        else
        {
            GameObject root = null;
            foreach (GameObject candidate in scene.GetRootGameObjects()) if (candidate.name == RootName) { root = candidate; break; }
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Create Day 12 art controller");
            }
            art = Undo.AddComponent<RefactoryEnemyLootArtV030>(root);
        }
        Undo.RecordObject(art, "Assign Day 12 sprites");
        var serialized = new SerializedObject(art);
        for (int i = 0; i < Fields.Length; i++) serialized.FindProperty(Fields[i]).objectReferenceValue = sprites[i];
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(art);
        PrefabUtility.RecordPrefabInstancePropertyModifications(art);

        // The older GJPixelArtRuntime also changes ItemPickup sprites repeatedly.
        // Disable ONLY its pickup skinning flag, after explicit confirmation.
        var legacy = new List<MonoBehaviour>();
        foreach (MonoBehaviour component in FindInScene<MonoBehaviour>(scene))
        {
            if (component == null || component.GetType().Name != "GJPixelArtRuntime") continue;
            SerializedProperty flag = new SerializedObject(component).FindProperty("styleItemPickups");
            if (flag != null && flag.propertyType == SerializedPropertyType.Boolean && flag.boolValue) legacy.Add(component);
        }
        if (legacy.Count > 0)
        {
            if (EditorUtility.DisplayDialog("Day 12 - existing pickup art", "The old GJPixelArtRuntime also skins pickups. Disable only its styleItemPickups option to avoid two systems overwriting each other? All other old art features stay enabled.", "Disable old pickup skinning", "Keep old setting"))
            {
                foreach (MonoBehaviour component in legacy)
                {
                    Undo.RecordObject(component, "Disable legacy pickup skinning");
                    var old = new SerializedObject(component);
                    old.FindProperty("styleItemPickups").boolValue = false;
                    old.ApplyModifiedProperties();
                    EditorUtility.SetDirty(component);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                }
            }
            else Debug.LogWarning("Day 12: legacy pickup skinning remains enabled; pickups may flicker. Disable styleItemPickups manually if needed.");
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = art.gameObject;
        Debug.Log("Day 12 installed: 14 sprites assigned. Save LevelScene, enter dungeon and check live counters on " + art.gameObject.name + ".", art);
    }

    [MenuItem(Menu + "Day 12 - Verify Setup")]
    public static void Verify()
    {
        var list = FindInScene<RefactoryEnemyLootArtV030>(SceneManager.GetActiveScene());
        if (list.Count != 1) { Debug.LogWarning("Day 12: expected one art controller, found " + list.Count + ". Run Install in LevelScene."); return; }
        var art = list[0];
        var serialized = new SerializedObject(art);
        int count = 0;
        foreach (string field in Fields)
        {
            if (serialized.FindProperty(field).objectReferenceValue != null) count++;
            else Debug.LogWarning("Day 12: missing sprite reference " + field, art);
        }
        if (count == Fields.Length && art.isActiveAndEnabled)
            Debug.Log("Day 12: Setup OK (14/14 sprites). Runtime test still required.", art);
        else Debug.LogWarning("Day 12: " + count + "/14 sprites assigned; controller active = " + art.isActiveAndEnabled, art);
    }

    private static List<T> FindInScene<T>(Scene scene) where T : Component
    {
        var result = new List<T>();
        if (!scene.IsValid() || !scene.isLoaded) return result;
        foreach (GameObject root in scene.GetRootGameObjects()) result.AddRange(root.GetComponentsInChildren<T>(true));
        return result;
    }

    private static string FindTexture(string name)
    {
        var matches = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.Equals(Path.GetFileName(path), name + ".png", StringComparison.OrdinalIgnoreCase)) matches.Add(path);
        }
        if (matches.Count == 1) return matches[0];
        if (matches.Count == 0) Debug.LogError("Day 12: missing " + name + ".png anywhere in Assets. Extract full ZIP into project root.");
        else Debug.LogError("Day 12: duplicate " + name + ".png: " + string.Join(", ", matches));
        return null;
    }

    private static Sprite ImportSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
