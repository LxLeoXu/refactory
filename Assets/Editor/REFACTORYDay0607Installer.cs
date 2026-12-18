#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scene-only setup. Idempotent, Undo-supported, does not overwrite scripts or prefabs.
public static class REFACTORYDay0607Installer
{
    private const string TextureFolder = "Assets/_Project/Art/Textures/";

    [MenuItem("Tools/REFACTORY/v0.3/Day 6 - Machine Visual Polish")]
    public static void InstallDay6()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before installing visual polish.");
            return;
        }
        GameObject baseRoom = GameObject.Find("BaseRoom");
        if (baseRoom == null)
        {
            Debug.LogError("Day 6: BaseRoom not found in the active scene.");
            return;
        }
        Transform stations = baseRoom.transform.Find("Stations");
        if (stations == null)
        {
            Debug.LogError("Day 6: BaseRoom/Stations missing.");
            return;
        }
        Sprite border = LoadPixelSprite(TextureFolder + "MachineFrame_V030.png");
        Sprite lamp = LoadPixelSprite(TextureFolder + "MachineSignal_V030.png");
        if (border == null || lamp == null)
        {
            Debug.LogError("Day 6: Missing PNG assets. Extract the entire ZIP into the project root.");
            return;
        }
        string[] names = { "Factory_Furnace", "Factory_Assembler", "Factory_ArmorPress", "Factory_UpgradeStation" };
        Color[] colors = {
            new Color(1f, 0.59f, 0.23f), new Color(0.35f, 0.9f, 0.97f),
            new Color(0.35f, 0.85f, 0.63f), new Color(0.75f, 0.54f, 1f)
        };
        int updated = 0;
        for (int i = 0; i < names.Length; i++)
        {
            Transform station = stations.Find(names[i]);
            if (station == null)
            {
                Debug.LogWarning("Day 6: Could not find " + names[i] + ". Skipping.");
                continue;
            }
            RefactoryMachineVisualV030 fx = station.GetComponent<RefactoryMachineVisualV030>();
            if (fx == null) fx = Undo.AddComponent<RefactoryMachineVisualV030>(station.gameObject);
            SpriteRenderer original = station.GetComponent<SpriteRenderer>();
            if (original == null) original = station.GetComponentInChildren<SpriteRenderer>(true);
            int order = original != null ? original.sortingOrder : 3;
            int sortingLayer = original != null ? original.sortingLayerID : 0;
            SpriteRenderer frameSR = EnsureChild(station, "V030_MachineFrame", border, sortingLayer, order + 2, Vector3.zero);
            SpriteRenderer lampSR = EnsureChild(station, "V030_Indicator", lamp, sortingLayer, order + 3,
                new Vector3(0.67f, 0.67f, 0f));
            Undo.RecordObject(fx, "Configure machine visuals");
            fx.machine = station.GetComponent<FactoryMachine>();
            fx.frame = frameSR;
            fx.indicator = lampSR;
            fx.accent = colors[i];
            EditorUtility.SetDirty(fx);
            PrefabUtility.RecordPrefabInstancePropertyModifications(fx);
            updated++;
        }
        EditorSceneManager.MarkSceneDirty(baseRoom.scene);
        Debug.Log("REFACTORY Day 6: visual polish configured for " + updated + " stations. Test Play Mode.");
    }

    [MenuItem("Tools/REFACTORY/v0.3/Day 7 - Crafting UI Rework")]
    public static void InstallDay7()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before installing crafting UI.");
            return;
        }
        CraftingSystem crafting = Object.FindFirstObjectByType<CraftingSystem>(FindObjectsInactive.Include);
        if (crafting == null)
        {
            Debug.LogError("Day 7: Existing CraftingSystem not found. No changes made.");
            return;
        }
        RefactoryCraftingUIV030 ui = crafting.GetComponent<RefactoryCraftingUIV030>();
        if (ui == null) ui = Undo.AddComponent<RefactoryCraftingUIV030>(crafting.gameObject);
        Undo.RecordObject(ui, "Link new crafting UI");
        ui.crafting = crafting;
        EditorUtility.SetDirty(ui);
        PrefabUtility.RecordPrefabInstancePropertyModifications(ui);

        // Disable the old OnGUI crafting panel so pressing C does not open two windows.
        CraftingUI[] oldUis = Object.FindObjectsByType<CraftingUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (CraftingUI oldUi in oldUis)
        {
            if (!oldUi.enabled) continue;
            Undo.RecordObject(oldUi, "Disable old crafting view");
            oldUi.enabled = false;
            EditorUtility.SetDirty(oldUi);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldUi);
        }
        EditorSceneManager.MarkSceneDirty(crafting.gameObject.scene);
        Debug.Log("REFACTORY Day 7: Crafting UI V030 installed. C opens window. Existing CraftingSystem untouched.");
    }

    [MenuItem("Tools/REFACTORY/v0.3/Day 6 + 7 - Install Both")]
    public static void InstallBoth()
    {
        InstallDay6();
        InstallDay7();
    }

    private static SpriteRenderer EnsureChild(Transform parent, string childName, Sprite sprite,
        int sortingLayer, int sortingOrder, Vector3 position)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            GameObject go = new GameObject(childName);
            Undo.RegisterCreatedObjectUndo(go, "Create machine visual");
            go.transform.SetParent(parent, false);
            child = go.transform;
        }
        Undo.RecordObject(child, "Set machine visual position");
        child.localPosition = position;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;
        SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = Undo.AddComponent<SpriteRenderer>(child.gameObject);
        Undo.RecordObject(renderer, "Set machine visual renderer");
        renderer.sprite = sprite;
        renderer.sortingLayerID = sortingLayer;
        renderer.sortingOrder = sortingOrder;
        EditorUtility.SetDirty(renderer);
        return renderer;
    }

    private static Sprite LoadPixelSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        bool changed = importer.textureType != TextureImporterType.Sprite ||
            importer.spritePixelsPerUnit != 32f || importer.filterMode != FilterMode.Point ||
            importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed;
        if (changed)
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
