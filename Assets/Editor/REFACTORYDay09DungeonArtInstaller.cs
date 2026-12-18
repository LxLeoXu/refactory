#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Idempotent scene-only installer. Does not touch generated room prefabs or scripts.</summary>
public static class REFACTORYDay09DungeonArtInstaller
{
    private const string ArtPath = "Assets/_Project/Art/Textures/";

    [MenuItem("Tools/REFACTORY/v0.3/Day 9 - Install Dungeon Art")]
    private static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Day 9: Stop Play Mode before installing.");
            return;
        }

        DungeonGenerator generator = Object.FindFirstObjectByType<DungeonGenerator>(FindObjectsInactive.Include);
        if (generator == null)
        {
            Debug.LogError("Day 9: No DungeonGenerator in the current scene. Open LevelScene first.");
            return;
        }

        // Validate ALL required sprites before changing a scene object.
        string[] filenames = { "D09_Panel", "D09_Grate", "D09_Crack", "D09_Coolant",
            "D09_Rivets", "D09_Warning", "D09_Ruins", "D09_Marker" };
        Sprite[] sprites = new Sprite[filenames.Length];
        for (int i = 0; i < filenames.Length; i++)
        {
            string path = ArtPath + filenames[i] + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Day 9: Missing texture: " + path + ". Extract the full ZIP to the Unity project root.");
                return;
            }
            bool change = importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.filterMode != FilterMode.Point || importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                Mathf.Abs(importer.spritePixelsPerUnit - 32f) > 0.01f;
            if (change)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprites[i] == null)
            {
                Debug.LogError("Day 9: Unable to import sprite: " + path);
                return;
            }
        }

        RefactoryDungeonArtV030 visual = generator.GetComponent<RefactoryDungeonArtV030>();
        if (visual == null)
            visual = Undo.AddComponent<RefactoryDungeonArtV030>(generator.gameObject);

        Undo.RecordObject(visual, "Day 9: Install Dungeon Art");
        visual.panel = sprites[0];
        visual.grate = sprites[1];
        visual.crack = sprites[2];
        visual.coolant = sprites[3];
        visual.rivets = sprites[4];
        visual.warning = sprites[5];
        visual.ruins = sprites[6];
        visual.marker = sprites[7];
        EditorUtility.SetDirty(visual);
        EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
        Debug.Log("REFACTORY Day 9: Dungeon Art installed on '" + generator.name +
            "'. Enter Play Mode, use the physical gate, and inspect generated Room/.../V030_DungeonDecor.");
    }

    [MenuItem("Tools/REFACTORY/v0.3/Day 9 - Verify Setup")]
    private static void Verify()
    {
        DungeonGenerator generator = Object.FindFirstObjectByType<DungeonGenerator>(FindObjectsInactive.Include);
        if (generator == null)
        {
            Debug.LogWarning("Day 9: DungeonGenerator not found in current scene.");
            return;
        }
        RefactoryDungeonArtV030 visual = generator.GetComponent<RefactoryDungeonArtV030>();
        if (visual == null)
        {
            Debug.LogWarning("Day 9: No RefactoryDungeonArtV030 on " + generator.name + ". Run Install Dungeon Art.");
            return;
        }
        bool ready = visual.panel && visual.grate && visual.crack && visual.coolant &&
            visual.rivets && visual.warning && visual.ruins && visual.marker;
        Debug.Log(ready
            ? "Day 9: All sprite references assigned. Runtime decorations appear when rooms are generated."
            : "Day 9: Component exists, but some sprites are unassigned. Re-run Install Dungeon Art.");
    }
}
#endif
