#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class REFACTORYDay11UpgradeInstaller
{
    private static GameObject FindStation(Scene scene)
    {
        GameObject found = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Factory_UpgradeStation") continue;
            if (found != null) return null; // ambiguous: no changes
            found = t.gameObject;
        }
        return found;
    }

    [MenuItem("Tools/REFACTORY/v0.3/Day 11 - Install Player Upgrades")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Day 11: Stop Play Mode first."); return; }
        Scene scene = SceneManager.GetActiveScene();
        GameObject station = FindStation(scene);
        if (station == null)
        { Debug.LogError("Day 11: Expected exactly one Factory_UpgradeStation in the active scene."); return; }
        PlayerStats player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (PlayerStats candidate in root.GetComponentsInChildren<PlayerStats>(true))
        {
            if (candidate.GetComponent<PlayerController>() == null || candidate.GetComponent<Inventory>() == null) continue;
            if (player != null)
            { Debug.LogError("Day 11: Multiple possible players. Assign the component manually."); return; }
            player = candidate;
        }
        if (player == null)
        { Debug.LogError("Day 11: No player with PlayerStats, PlayerController and Inventory in the active scene."); return; }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Install Day 11 Player Upgrades");
        var upgrades = station.GetComponent<RefactoryUpgradeStationV030>();
        if (upgrades == null) upgrades = Undo.AddComponent<RefactoryUpgradeStationV030>(station);
        Undo.RecordObject(upgrades, "Assign player references");
        upgrades.stats = player;
        upgrades.controller = player.GetComponent<PlayerController>();
        upgrades.inventory = player.GetComponent<Inventory>();
        EditorUtility.SetDirty(upgrades);
        PrefabUtility.RecordPrefabInstancePropertyModifications(upgrades);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = station;
        Debug.Log("Day 11 installed: press U near Factory_UpgradeStation. Original E interaction preserved. Save the scene.", upgrades);
    }

    [MenuItem("Tools/REFACTORY/v0.3/Day 11 - Verify Setup")]
    public static void Verify()
    {
        GameObject station = FindStation(SceneManager.GetActiveScene());
        var upgrades = station != null ? station.GetComponent<RefactoryUpgradeStationV030>() : null;
        if (upgrades == null)
        { Debug.LogWarning("Day 11: Upgrade component not found. Run Install Player Upgrades."); return; }
        if (!upgrades.enabled || !station.activeInHierarchy || upgrades.stats == null || upgrades.controller == null || upgrades.inventory == null ||
            upgrades.controller.gameObject != upgrades.stats.gameObject || upgrades.inventory.gameObject != upgrades.stats.gameObject ||
            string.IsNullOrWhiteSpace(upgrades.currencyId))
        { Debug.LogError("Day 11: Check enabled station, player references and currency ID.", upgrades); return; }
        Debug.Log("Day 11: Setup OK. Test U, payment, stat change and dungeon return in Play Mode.", upgrades);
    }
}
#endif
