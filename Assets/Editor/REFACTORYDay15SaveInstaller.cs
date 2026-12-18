#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class REFACTORYDay15SaveInstaller
{
    private const string Root = "Tools/REFACTORY/v0.3/";
    private static T[] SceneObjects<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Where(c => c.gameObject.scene == SceneManager.GetActiveScene()).ToArray();
    private static bool EditingLevel() => !EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().name == "LevelScene";

    // Only fill empty references. Never silently replace a different assigned player.
    private static bool Compatible(Object current, Object expected, string field, Component owner)
    {
        if (current == null || current == expected) return true;
        Debug.LogError("Day 15: " + field + " points to " + current.name + "; expected " + expected.name +
            ". Select the indicated component and correct the field in Inspector, then run Install again.", owner);
        Selection.activeGameObject = owner.gameObject;
        return false;
    }

    private static bool RepairMissingReferences(RunManager run, RefactoryDungeonRewardsV030 r,
        RefactoryUpgradeStationV030 upgrade, PlayerController pc)
    {
        if (r.inventory.gameObject != r.playerStats.gameObject || pc.gameObject != r.playerStats.gameObject ||
            r.playerStats.gameObject.scene != SceneManager.GetActiveScene() || r.dungeon.gameObject.scene != SceneManager.GetActiveScene())
        {
            Debug.LogError("Day 15: Day 14 references must point to the same player and Dungeon in LevelScene.", r);
            return false;
        }
        Transform player = r.playerStats.transform;
        if (!Compatible(run.player, player, "RunManager.Player", run) ||
            !Compatible(run.playerStats, r.playerStats, "RunManager.Player Stats", run) ||
            !Compatible(run.inventory, r.inventory, "RunManager.Inventory", run) ||
            !Compatible(run.dungeon, r.dungeon, "RunManager.Dungeon", run) ||
            !Compatible(r.dungeon.player, player, "DungeonGenerator.Player", r.dungeon) ||
            !Compatible(upgrade.stats, r.playerStats, "Upgrade Station.Stats", upgrade) ||
            !Compatible(upgrade.controller, pc, "Upgrade Station.Controller", upgrade) ||
            !Compatible(upgrade.inventory, r.inventory, "Upgrade Station.Inventory", upgrade)) return false;

        int repaired = 0;
        Undo.RecordObject(run, "Fill Day 15 RunManager references");
        if (run.player == null) { run.player = player; repaired++; }
        if (run.playerStats == null) { run.playerStats = r.playerStats; repaired++; }
        if (run.inventory == null) { run.inventory = r.inventory; repaired++; }
        if (run.dungeon == null) { run.dungeon = r.dungeon; repaired++; }
        EditorUtility.SetDirty(run);
        PrefabUtility.RecordPrefabInstancePropertyModifications(run);
        Undo.RecordObject(r.dungeon, "Fill Day 15 Dungeon player reference");
        if (r.dungeon.player == null) { r.dungeon.player = player; repaired++; }
        EditorUtility.SetDirty(r.dungeon);
        PrefabUtility.RecordPrefabInstancePropertyModifications(r.dungeon);
        Undo.RecordObject(upgrade, "Fill Day 15 upgrade references");
        if (upgrade.stats == null) { upgrade.stats = r.playerStats; repaired++; }
        if (upgrade.controller == null) { upgrade.controller = pc; repaired++; }
        if (upgrade.inventory == null) { upgrade.inventory = r.inventory; repaired++; }
        EditorUtility.SetDirty(upgrade);
        PrefabUtility.RecordPrefabInstancePropertyModifications(upgrade);
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("Day 15 Reference Fix: filled " + repaired + " empty references; existing assignments preserved.", run);
        return true;
    }

    [MenuItem(Root + "Day 15 - Install Save System")]
    private static void Install()
    {
        if (!EditingLevel()) { Debug.LogWarning("Day 15: Open LevelScene outside Play Mode."); return; }
        var runs = SceneObjects<RunManager>();
        var reward = SceneObjects<RefactoryDungeonRewardsV030>();
        var storage = SceneObjects<BaseStorageChest>();
        var upgrade = SceneObjects<RefactoryUpgradeStationV030>();
        var refinery = SceneObjects<RefactoryRefineryV030>();
        var all = SceneObjects<RefactorySaveV030>();
        if (runs.Length != 1 || reward.Length != 1 || storage.Length != 1 || upgrade.Length != 1 || refinery.Length > 1 || all.Length > 1)
        {
            Debug.LogError("Day 15: Expected one RunManager, Day 14 rewards, BaseStorageChest and Day 11 upgrades; at most one refinery/save controller. Found " +
                runs.Length + "/" + reward.Length + "/" + storage.Length + "/" + upgrade.Length + "/" + refinery.Length + "/" + all.Length + "."); return;
        }
        var r = reward[0];
        if (r.dungeon == null || r.playerStats == null || r.inventory == null || r.runManager != runs[0])
        { Debug.LogError("Day 15: Run Day 14 Verify Setup first."); return; }
        var pc = r.playerStats.GetComponent<PlayerController>();
        if (pc == null) { Debug.LogError("Day 15: Missing PlayerController."); return; }
        if (!RepairMissingReferences(runs[0], r, upgrade[0], pc)) return;
        var machines = SceneObjects<FactoryMachine>().Where(m => !m.transform.IsChildOf(r.dungeon.transform)).ToArray();
        if (machines.Length == 0) Debug.LogWarning("Day 15: No FactoryMachine found; machine production will not be saved.");
        if (refinery.Length == 0) Debug.LogWarning("Day 15: No Day 8 refinery found; refinery production will not be saved.");
        var c = all.FirstOrDefault();
        if (c == null)
        {
            var go = new GameObject("REFACTORY_Day15_Save");
            Undo.RegisterCreatedObjectUndo(go, "Create Day 15 save controller");
            c = Undo.AddComponent<RefactorySaveV030>(go);
        }
        Undo.RecordObject(c, "Configure Day 15 save controller");
        c.runManager = runs[0]; c.dungeon = r.dungeon; c.stats = r.playerStats; c.inventory = r.inventory;
        c.playerController = pc; c.storage = storage[0]; c.upgrades = upgrade[0]; c.rewards = r;
        c.refinery = refinery.FirstOrDefault(); c.weapons = pc.GetComponent<FactoryWeapons>(); c.machines = machines;
        EditorUtility.SetDirty(c); EditorSceneManager.MarkSceneDirty(c.gameObject.scene); Selection.activeGameObject = c.gameObject;
        if (!c.CheckSetup(out string error)) { Debug.LogError("Day 15: " + error + ". Check references/compatibility before Play Mode.", c); return; }
        Debug.Log("Day 15: installed. Save LevelScene and run Verify Setup.", c);
    }

    [MenuItem(Root + "Day 15 - Verify Setup")]
    private static void Verify()
    {
        if (!EditingLevel()) { Debug.LogWarning("Day 15: Open LevelScene outside Play Mode."); return; }
        var all = SceneObjects<RefactorySaveV030>();
        if (all.Length != 1) { Debug.LogWarning("Day 15: Expected one save controller, found " + all.Length + ". Run Install."); return; }
        var c = all[0];
        if (!c.isActiveAndEnabled) { Debug.LogError("Day 15: Save controller disabled.", c); return; }
        if (!c.CheckSetup(out string error)) { Debug.LogError("Day 15: " + error, c); return; }
        var machines = SceneObjects<FactoryMachine>().Where(m => !m.transform.IsChildOf(c.dungeon.transform)).ToArray();
        if (machines.Length != c.machines.Length || machines.Any(m => !c.machines.Contains(m)))
        { Debug.LogError("Day 15: Factory machine list changed. Run Install again before playing.", c); return; }
        Debug.Log("Day 15: Setup OK (save controller installed; " + c.machines.Length + " machines). Test save/reload in Play Mode.", c);
    }

    [MenuItem(Root + "Day 15 - Open Save Folder")]
    private static void OpenFolder()
    {
        System.IO.Directory.CreateDirectory(Application.persistentDataPath);
        EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
#endif
