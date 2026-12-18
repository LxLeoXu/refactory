#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Safe, repeatable scene installation. Never disables the existing Furnace/FactoryMachine.
public static class REFACTORYDay08RefineryInstaller
{
    private const string AssetPath = "Assets/_Project/Art/Textures/RefineryTerminal_V030.png";

    [MenuItem("Tools/REFACTORY/v0.3/Day 8 - Install Refinery Terminal")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Day 8: Exit Play Mode before installing.");
            return;
        }
        GameObject baseRoom = GameObject.Find("BaseRoom");
        if (baseRoom == null)
        {
            Debug.LogError("Day 8: BaseRoom not found in active scene.");
            return;
        }
        Transform stations = baseRoom.transform.Find("Stations");
        if (stations == null)
        {
            Debug.LogError("Day 8: BaseRoom/Stations not found.");
            return;
        }
        CraftingSystem craft = Object.FindFirstObjectByType<CraftingSystem>(FindObjectsInactive.Include);
        if (craft == null)
        {
            Debug.LogError("Day 8: CraftingSystem not found. Existing crafting system is required.");
            return;
        }
        Sprite sprite = ImportSprite(AssetPath);
        if (sprite == null)
        {
            Debug.LogError("Day 8: Missing PNG. Extract the complete ZIP into Unity project root.");
            return;
        }
        Transform terminal = stations.Find("RefineryTerminal_V030");
        if (terminal == null)
        {
            GameObject newObj = new GameObject("RefineryTerminal_V030");
            Undo.RegisterCreatedObjectUndo(newObj, "Create Day 8 refinery terminal");
            newObj.transform.SetParent(stations, false);
            terminal = newObj.transform;
            Transform spawn = baseRoom.transform.Find("BaseSpawn");
            // Starting point only: move it in Scene View if the base layout differs.
            if (spawn != null)
                terminal.position = spawn.position + new Vector3(-3.2f, 1f, 0f);
            else
                terminal.position = baseRoom.transform.position + new Vector3(-4f, -3f, 0f);
        }

        SpriteRenderer sr = terminal.GetComponent<SpriteRenderer>();
        if (sr == null) sr = Undo.AddComponent<SpriteRenderer>(terminal.gameObject);
        Undo.RecordObject(sr, "Set refinery graphics");
        sr.sprite = sprite;
        sr.sortingOrder = 8;
        EditorUtility.SetDirty(sr);

        RefactoryRefineryV030 refinery = terminal.GetComponent<RefactoryRefineryV030>();
        if (refinery == null) refinery = Undo.AddComponent<RefactoryRefineryV030>(terminal.gameObject);
        Undo.RecordObject(refinery, "Configure refinery terminal");
        refinery.crafting = craft;
        refinery.recipeId = "metal_plate_recipe";
        refinery.processingSeconds = 5f;
        refinery.maxJobs = 4;
        EditorUtility.SetDirty(refinery);

        EditorSceneManager.MarkSceneDirty(baseRoom.scene);
        Selection.activeGameObject = terminal.gameObject;
        Debug.Log("REFACTORY Day 8: RefineryTerminal_V030 ready. Move terminal to free floor area, then Ctrl+S. Press R nearby in Play Mode.");
    }

    private static Sprite ImportSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        bool wrong = importer.textureType != TextureImporterType.Sprite ||
            importer.spritePixelsPerUnit != 32f || importer.filterMode != FilterMode.Point ||
            importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed;
        if (wrong)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
