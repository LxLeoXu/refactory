using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class RefactoryHydroponicsInstaller
{
    static Sprite Art(string prefix, string state) => AssetDatabase.LoadAssetAtPath<Sprite>(
        "Assets/_Project/Art/Textures/" + prefix + "_" + state + ".png");

    [MenuItem("Tools/REFACTORY/Day 3/Install Hydroponics")]
    internal static void Install() => InstallStation<HydroponicStation>();

    [MenuItem("Tools/REFACTORY/Day 4/Install Food Processor")]
    internal static void InstallProcessor() => InstallStation<FoodProcessor>();

    // Use only the extended base's outer work bays. Leave the central aisle,
    // the dungeon entrance and an approach from the north clear.
    static bool FindBay(Transform stations, FactoryMachine[] machines, RefactoryRefineryV030 refinery,
        BaseStorageChest storage, out Vector3 position)
    {
        position = default;
        Physics2D.SyncTransforms();
        foreach (float x in new[] { -4.25f, -3.8f, -5.15f, 7.6f })
        {
            var local = new Vector3(x, -9.45f, 0);
            Vector2 point = stations.TransformPoint(local);
            if (machines.Any(m => Vector2.Distance(m.transform.position, point) < Mathf.Max(3, m.interactionRange) + 1.85f))
                continue;
            if (refinery != null && Vector2.Distance(refinery.transform.position, point) < refinery.interactionRange + 1.85f)
                continue;
            if (Vector2.Distance(storage.transform.position, point) < 5f) continue;
            if (Physics2D.OverlapBox(point + Vector2.up * 0.65f, new Vector2(2.6f, 3.9f), 0) != null)
                continue;
            position = local;
            return true;
        }
        return false;
    }

    static void InstallStation<T>() where T : TimedRecipeStation
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/LevelScene.unity" ||
            PrefabStageUtility.GetCurrentPrefabStage() != null || SceneManager.sceneCount != 1)
        {
            Debug.LogError("Open LevelScene alone in Edit Mode.");
            return;
        }
        var roots = scene.GetRootGameObjects();
        U[] All<U>() where U : Component => roots.SelectMany(r => r.GetComponentsInChildren<U>(true)).ToArray();
        var saves = All<RefactorySaveV030>();
        var crafts = All<CraftingSystem>();
        var bases = roots.Where(r => r.name == "BaseRoom").ToArray();
        var stations = bases.Length == 1 ? bases[0].transform.Find("Stations") : null;
        if (stations == null || saves.Length != 1 || crafts.Length != 1)
        {
            Debug.LogError("Expected BaseRoom/Stations, one checkpoint and one CraftingSystem.");
            return;
        }
        var save = saves[0];
        if (!save.CheckSetup(out string error)) { Debug.LogError(error); return; }
        bool processor = typeof(T) == typeof(FoodProcessor);
        string stationName = typeof(T).Name;
        string label = processor ? "Food Processor" : "Hydroponics";
        string prefix = processor ? "FoodProcessor" : "Hydroponics";
        var existing = stations.Find(stationName);
        var all = All<T>();
        if (existing != null || all.Length != 0)
        {
            if (all.Length == 1 && all[0].transform == existing &&
                save.machines.Contains(all[0].GetComponent<FactoryMachine>()))
                Debug.Log(label + " already installed.");
            else Debug.LogError("Conflicting or incomplete station setup. No objects changed.");
            return;
        }
        var idle = Art(prefix, "Idle");
        var growing = Art(prefix, processor ? "Processing" : "Growing");
        var ready = Art(prefix, "Ready");
        if (!idle || !growing || !ready) { Debug.LogError("Missing station sprites."); return; }
        var position = new Vector3(-0.75f, 2.45f, 0);
        if (processor && !FindBay(stations, All<FactoryMachine>(), save.refinery, save.storage, out position))
        {
            Debug.LogError("No accessible food processor bay. Nothing changed.");
            return;
        }
        if (Physics2D.OverlapBox(stations.TransformPoint(position), new Vector2(2.1f, 1.8f), 0) != null)
        {
            Debug.LogError("Station location occupied. No changes made.");
            return;
        }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Install " + label);
        try
        {
            var obj = new GameObject(stationName);
            Undo.RegisterCreatedObjectUndo(obj, label);
            Undo.SetTransformParent(obj.transform, stations, "Parent station");
            Undo.RecordObject(obj.transform, "Place station");
            obj.transform.localPosition = position;
            var sprite = Undo.AddComponent<SpriteRenderer>(obj);
            sprite.sprite = idle;
            sprite.sortingOrder = 3;
            var box = Undo.AddComponent<BoxCollider2D>(obj);
            box.size = new Vector2(1.95f, 1.55f);
            box.offset = new Vector2(0, -0.15f);
            var machine = Undo.AddComponent<FactoryMachine>(obj);
            machine.machineName = processor ? label : "Hydroponika";
            machine.inventory = save.inventory;
            machine.player = save.inventory.transform;
            machine.crafting = crafts[0];
            machine.interactionRange = 1.85f;
            var station = Undo.AddComponent<T>(obj);
            station.idle = idle;
            if (station is FoodProcessor food) food.processing = growing;
            if (station is HydroponicStation farm) farm.growing = growing;
            station.ready = ready;
            machine.recipeId = station.Recipes[0].id;
            machine.productionTime = station.Recipes[0].seconds;
            var lamp = Undo.AddComponent<Light2D>(obj);
            lamp.lightType = Light2D.LightType.Point;
            lamp.pointLightOuterRadius = 2.35f;
            lamp.pointLightInnerRadius = 0.6f;
            lamp.color = processor ? Color.green : Color.cyan;
            lamp.intensity = 0.32f;
            station.lamp = lamp;
            Undo.RecordObject(save, "Register " + label);
            save.machines = save.machines.Concat(new[] { machine }).ToArray();
            if (!save.CheckSetup(out error)) throw new System.InvalidOperationException(error);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = obj;
            Debug.Log(label + " installed. Save LevelScene to keep it.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }
}
