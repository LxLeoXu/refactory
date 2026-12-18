using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class RefactoryPowerInstaller
{
    static Sprite Art(string state) => AssetDatabase.LoadAssetAtPath<Sprite>(
        "Assets/_Project/Art/Textures/Generator_" + state + ".png");

    static bool FindBay(Transform stations, RefactorySaveV030 save, bool reserveBattery, out Vector3 position)
    {
        Physics2D.SyncTransforms();
        position = default;
        // Outer work bays only. Keep the centre aisle, south entrance and NPC clear.
        // Stay above the iron pickup, below the terminal and inside the east wall.
        foreach (var local in new[] { new Vector3(7.82f,-2.35f,0), new Vector3(7.82f,-2.65f,0),
                     new Vector3(7.82f,-2.98f,0), new Vector3(7.82f,-7.75f,0),
                     new Vector3(-7.82f,0.12f,0), new Vector3(-4.25f,-9.45f,0) })
        {
            Vector2 point = stations.TransformPoint(local);
            if (save.machines.Any(m => Vector2.Distance(m.transform.position, point) < m.interactionRange + 1.65f)) continue;
            if (save.refinery != null && Vector2.Distance(save.refinery.transform.position,point) < save.refinery.interactionRange + 1.65f) continue;
            if (Vector2.Distance(save.storage.transform.position,point) < 4.65f) continue;
            if (Physics2D.OverlapBox(point, new Vector2(2.22f,2.2f),0) != null) continue;
            var approach = local.y < -8 ? Vector2.up : local.x > 0 ? Vector2.left : Vector2.right;
            if (Physics2D.OverlapBox(point + approach * 1.45f, new Vector2(1,1),0) != null) continue;
            if (reserveBattery && !RefactoryStorageInstaller.FindPosition(stations, local, out _)) continue;
            position = local;
            return true;
        }
        return false;
    }

    [MenuItem("Tools/REFACTORY/Day 5/Install Power System")]
    internal static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/LevelScene.unity" ||
            PrefabStageUtility.GetCurrentPrefabStage() != null || SceneManager.sceneCount != 1)
        {
            Debug.LogError("Open LevelScene alone in Edit Mode.");
            return;
        }
        var roots = scene.GetRootGameObjects();
        T[] All<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
        var saves = All<RefactorySaveV030>();
        var panels = All<HUD>();
        var grids = All<FactoryPowerManager>();
        var generators = All<BasicGenerator>();
        var bases = roots.Where(o => o.name == "BaseRoom").ToArray();
        var stations = bases.Length == 1 ? bases[0].transform.Find("Stations") : null;
        if (saves.Length != 1 || panels.Length != 1 || stations == null || grids.Length > 1 || generators.Length > 1)
        {
            Debug.LogError("Check BaseRoom/Stations, HUD, save and duplicate power components.");
            return;
        }
        var save = saves[0];
        var hud = panels[0];
        var grid = grids.SingleOrDefault();
        var generator = generators.SingleOrDefault();
        if (save.machines == null || save.storage == null || save.machines.Any(m=>m == null) ||
            stations.GetComponentsInChildren<FactoryMachine>(true).Any(m => !save.machines.Contains(m)) ||
            (generator == null && stations.Find("BasicGenerator") != null) ||
            (grid != null && grid.checkpoint != null && grid.checkpoint != save) ||
            (generator != null && generator.grid != null && generator.grid != grid))
        {
            Debug.LogError("Conflicting factory registration. Check the Day 15 machine roster.");
            return;
        }
        var off = Art("Disabled");
        var on = Art("Operating");
        var warning = Art("Shortage");
        Vector3 position = default;
        if (!off || !on || !warning)
        {
            string state = !off ? "Disabled" : !on ? "Operating" : "Shortage";
            Debug.LogError($"Cannot load Generator_{state}.png as a Sprite in Assets/_Project/Art/Textures.");
            return;
        }
        bool reserveBattery = All<BasicBattery>().Length == 0;
        if (generator == null && !FindBay(stations, save, reserveBattery, out position))
        {
            Debug.LogError(reserveBattery
                ? "No free perimeter bays for the generator and battery. Check colliders on the east wall."
                : "No free generator bay with a clear approach. Check station ranges and perimeter colliders.");
            return;
        }
        if (grid != null && generator != null && generator.grid == grid && grid.generator == generator &&
            grid.checkpoint == save && save.power == grid && hud.power == grid &&
            generator.off && generator.running && generator.shortage)
        {
            Debug.Log("Power system already installed.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        const string label = "Install Power System";
        Undo.SetCurrentGroupName(label);
        try
        {
            if (grid == null) grid = Undo.AddComponent<FactoryPowerManager>(save.gameObject);
            if (generator == null)
            {
                var obj = new GameObject("BasicGenerator");
                Undo.RegisterCreatedObjectUndo(obj, label);
                Undo.SetTransformParent(obj.transform, stations, label);
                Undo.RecordObject(obj.transform, label);
                obj.transform.localPosition = position;
                var sprite = Undo.AddComponent<SpriteRenderer>(obj);
                sprite.sprite = on;
                sprite.sortingOrder = 3;
                var box = Undo.AddComponent<BoxCollider2D>(obj);
                box.size = new Vector2(1.85f, 1.5f);
                box.offset = new Vector2(0,-0.13f);
                generator = Undo.AddComponent<BasicGenerator>(obj);
            }
            Undo.RecordObjects(new Object[] { grid, generator, save, hud }, label);
            grid.checkpoint = save;
            grid.generator = generator;
            generator.grid = grid;
            if (!generator.off) generator.off = off;
            if (!generator.running) generator.running = on;
            if (!generator.shortage) generator.shortage = warning;
            save.power = grid;
            hud.power = grid;
            if (!save.CheckSetup(out string error)) throw new System.InvalidOperationException(error);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = generator.gameObject;
            Debug.Log("Factory power installed. Save LevelScene.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }
}
