using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Simple, reversible setup: keeps original BaseStorageChest and stored items intact.
public static class REFACTORYDay05StorageInstaller
{
    [MenuItem("Tools/REFACTORY/v0.3/Day 5 - Upgrade Base Storage")]
    private static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("REFACTORY Storage", "Stop Play Mode before installing.", "OK");
            return;
        }

        BaseStorageChest[] chests = Object.FindObjectsByType<BaseStorageChest>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (chests.Length == 0)
        {
            EditorUtility.DisplayDialog("REFACTORY Storage", 
                "No BaseStorageChest component found in the open scene. Open LevelScene first.", "OK");
            return;
        }

        bool yes = EditorUtility.DisplayDialog("REFACTORY Day 5", 
            "Install improved storage UI on " + chests.Length + " existing storage chest(s)?\n" +
            "The old component and its storedItems stay in place, but its UI/Update will be disabled.",
            "Install", "Cancel");
        if (!yes) return;

        int upgraded = 0;
        foreach (BaseStorageChest chest in chests)
        {
            if (chest == null || !chest.gameObject.scene.IsValid()) continue;

            RefactoryStorageV030 upgrade = chest.GetComponent<RefactoryStorageV030>();
            if (upgrade == null)
                upgrade = Undo.AddComponent<RefactoryStorageV030>(chest.gameObject);

            if (chest.enabled)
            {
                Undo.RecordObject(chest, "Disable Legacy Storage UI");
                chest.enabled = false;
                EditorUtility.SetDirty(chest);
            }
            EditorSceneManager.MarkSceneDirty(chest.gameObject.scene);
            Selection.activeGameObject = chest.gameObject;
            upgraded++;
        }
        Debug.Log("REFACTORY Day 5: upgraded " + upgraded + " base storage object(s). Existing storage data was preserved.");
        EditorUtility.DisplayDialog("REFACTORY Day 5", "Installed on " + upgraded + " chest(s). Save the scene (Ctrl+S), then test F near storage.", "OK");
    }
}
