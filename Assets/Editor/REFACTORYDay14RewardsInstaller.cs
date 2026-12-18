#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class REFACTORYDay14RewardsInstaller
{
    private const string Root = "Tools/REFACTORY/v0.3/";
    [MenuItem(Root + "Day 14 - Install Dungeon Rewards")]
    private static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().name != "LevelScene")
        { Debug.LogWarning("Day 14: Open LevelScene outside Play Mode."); return; }
        var run = Object.FindFirstObjectByType<RunManager>();
        var dungeon = run != null && run.dungeon != null ? run.dungeon : Object.FindFirstObjectByType<DungeonGenerator>();
        var stats = run != null && run.playerStats != null ? run.playerStats : dungeon != null && dungeon.player != null ? dungeon.player.GetComponent<PlayerStats>() : null;
        var inventory = run != null && run.inventory != null ? run.inventory : stats != null ? stats.GetComponent<Inventory>() : null;
        if (run == null || dungeon == null || stats == null || inventory == null || inventory.gameObject != stats.gameObject ||
            !RefactoryDungeonRewardsV030.TryFindRunState(run.GetType(), out _, out _))
        { Debug.LogError("Day 14: Missing compatible RunManager state or player/dungeon/inventory references. Do not replace existing scripts; inspect references."); return; }
        var controllers = Object.FindObjectsByType<RefactoryDungeonRewardsV030>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (controllers.Length > 1) { Debug.LogError("Day 14: More than one rewards controller. Keep only one in LevelScene."); return; }
        RefactoryDungeonRewardsV030 c = controllers.Length == 1 ? controllers[0] : null;
        if (c == null)
        {
            var go = new GameObject("REFACTORY_Day14_Rewards");
            Undo.RegisterCreatedObjectUndo(go, "Create Day 14 rewards");
            c = Undo.AddComponent<RefactoryDungeonRewardsV030>(go);
        }
        if (c.gameObject.scene != SceneManager.GetActiveScene() || c.transform.IsChildOf(dungeon.transform))
        { Debug.LogError("Day 14: Rewards controller must be in LevelScene, outside Dungeon.", c); return; }
        Undo.RecordObject(c, "Configure Day 14 rewards");
        c.runManager = run;
        c.dungeon = dungeon;
        c.playerStats = stats;
        c.inventory = inventory;
        EditorUtility.SetDirty(c);
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
        Selection.activeGameObject = c.gameObject;
        Debug.Log("Day 14: installed. Save LevelScene and run Verify Setup.", c);
    }

    [MenuItem(Root + "Day 14 - Verify Setup")]
    private static void Verify()
    {
        var all = Object.FindObjectsByType<RefactoryDungeonRewardsV030>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (all.Length != 1) { Debug.LogWarning("Day 14: expected one rewards controller, found " + all.Length + ". Run Install in LevelScene."); return; }
        var c = all[0];
        if (c.gameObject.scene.name != "LevelScene" || !c.isActiveAndEnabled || c.runManager == null || c.dungeon == null || c.playerStats == null || c.inventory == null ||
            c.inventory.gameObject != c.playerStats.gameObject || c.transform.IsChildOf(c.dungeon.transform) ||
            !RefactoryDungeonRewardsV030.TryFindRunState(c.runManager.GetType(), out _, out _) ||
            string.IsNullOrWhiteSpace(c.scrapId) || string.IsNullOrWhiteSpace(c.crystalId) || c.scrapId == c.crystalId)
        { Debug.LogError("Day 14: invalid references, item IDs, controller placement or RunManager state.", c); return; }
        Debug.Log("Day 14: Setup OK (rewards controller installed). Test successful and failed expeditions in Play Mode.", c);
    }
}
#endif
