using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RefactoryStorageInstaller
{
    static Sprite Art(string state) => AssetDatabase.LoadAssetAtPath<Sprite>(
        "Assets/_Project/Art/Textures/Battery_" + state + ".png");

    internal static bool FindPosition(Transform stations, Vector3 origin, out Vector3 position)
    {
        Physics2D.SyncTransforms();
        position = default;
        // Only perimeter bays. Leave the central aisle, entrance, NPC and terminal clear.
        // The east pickup can occupy the adjacent slot. Check the next slot along the same wall.
        foreach (float distance in new[] { 2.08f, 3.75f, 4.16f })
        foreach (var offset in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right })
        {
            if (distance > 2.08f && (origin.y < -8 ? offset.y != 0 : offset.x != 0)) continue;
            var local = origin + offset * distance;
            if (Mathf.Abs(local.x) > 8 || Mathf.Abs(local.x) < 3.3f || local.y < -9.8f || local.y > 3.95f) continue;
            if (local.y > -8 && Mathf.Abs(local.x) < 6.7f) continue;
            if (local.x > 6 && (local.y < -8 || Mathf.Abs(local.y - 0.6f) < 1.4f)) continue;
            var point = stations.TransformPoint(local);
            var approach = local.y < -8 ? Vector2.up : local.x > 0 ? Vector2.left : Vector2.right;
            if (Physics2D.OverlapBox(point, new Vector2(1.82f,1.82f),0) != null ||
                Physics2D.OverlapBox((Vector2)point + approach * 1.25f, new Vector2(0.95f,0.95f),0) != null) continue;
            position = local;
            return true;
        }
        return false;
    }

    [MenuItem("Tools/REFACTORY/Day 6/Install Energy Storage")]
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
        var bases = roots.Where(o => o.name == "BaseRoom").ToArray();
        var stations = bases.Length == 1 ? bases[0].transform.Find("Stations") : null;
        var existing = All<BasicBattery>();
        if (saves.Length != 1 || stations == null ||
            (existing.Length == 0 && stations.Find("BasicBattery") != null))
        {
            Debug.LogError("Check BaseRoom/Stations, BasicBattery name and checkpoint.");
            return;
        }
        var save = saves[0];
        var empty = Art("Empty");
        var charging = Art("Charging");
        var charged = Art("Charged");
        var discharging = Art("Discharging");
        var off = Art("Disabled");
        if (!empty || !charging || !charged || !discharging || !off)
        {
            Debug.LogError("Missing battery sprites.");
            return;
        }

        const string label = "Install Energy Storage";
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(label);
        try
        {
            if (save.power == null || save.power.generator == null) RefactoryPowerInstaller.Install();
            var grid = save.power;
            if (grid == null || grid.generator == null || grid.checkpoint != save ||
                All<FactoryPowerManager>().Length != 1 || grid.batteries == null ||
                grid.batteries.Any(b => b == null || !existing.Contains(b)) ||
                existing.Any(b => b.grid != null && b.grid != grid))
                throw new System.InvalidOperationException("Check Day 5 setup and battery references.");

            if (existing.Length == 0)
            {
                var origin = stations.InverseTransformPoint(grid.generator.transform.position);
                if (!FindPosition(stations, origin, out var local))
                    throw new System.InvalidOperationException("No accessible perimeter bay next to generator.");
                var obj = new GameObject("BasicBattery");
                Undo.RegisterCreatedObjectUndo(obj, label);
                Undo.SetTransformParent(obj.transform, stations, label);
                Undo.RecordObject(obj.transform, label);
                obj.transform.localPosition = local;
                var sprite = Undo.AddComponent<SpriteRenderer>(obj);
                sprite.sprite = empty;
                sprite.sortingOrder = 3;
                var box = Undo.AddComponent<BoxCollider2D>(obj);
                box.size = new Vector2(1.4f, 1.36f);
                var cell = Undo.AddComponent<BasicBattery>(obj);
                cell.empty = empty;
                cell.charging = charging;
                cell.charged = charged;
                cell.discharging = discharging;
                cell.disabledSprite = off;
                existing = new[] {cell};
            }
            if (grid.batteries.Length == existing.Length && grid.ValidStorage())
            {
                Debug.Log("Energy storage already installed.");
                return;
            }
            Undo.RecordObject(grid, label);
            foreach (var b in existing)
            {
                Undo.RecordObject(b, label);
                b.grid = grid;
                PrefabUtility.RecordPrefabInstancePropertyModifications(b);
            }
            grid.batteries = existing.OrderBy(b => b.batteryId, System.StringComparer.Ordinal).ToArray();
            if (!save.CheckSetup(out string error)) throw new System.InvalidOperationException(error);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = existing[0].gameObject;
            Debug.Log("Energy storage installed. Save LevelScene.");
        }
        catch (System.Exception ex)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Energy storage installation cancelled. " + ex.Message);
        }
    }
}
