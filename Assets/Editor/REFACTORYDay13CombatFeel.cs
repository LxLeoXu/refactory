using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class REFACTORYDay13CombatFeel
{
    const string Prefix = "Tools/REFACTORY/v0.3/";
    static RefactoryCombatFeelV030[] InScene(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<RefactoryCombatFeelV030>(true)).ToArray();

    [MenuItem(Prefix + "Day 13 - Install Combat Feel")]
    static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Day 13: exit Play Mode before installing."); return; }
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "LevelScene")
        { Debug.LogWarning("Day 13: open LevelScene and make it active."); return; }
        var existing = InScene(scene);
        if (existing.Length > 1)
        { Debug.LogWarning("Day 13: multiple controllers found. Keep only one and verify."); return; }
        if (existing.Length == 1)
        {
            Selection.activeGameObject = existing[0].gameObject;
            Debug.Log("Day 13: already installed. No settings overwritten.", existing[0]);
            return;
        }
        GameObject go = new GameObject("REFACTORY_Day13_CombatFeel");
        SceneManager.MoveGameObjectToScene(go, scene);
        Undo.RegisterCreatedObjectUndo(go, "Install Day 13 Combat Feel");
        var controller = Undo.AddComponent<RefactoryCombatFeelV030>(go);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        Debug.Log("Day 13: installed. Save LevelScene and run Verify Setup.", controller);
    }

    [MenuItem(Prefix + "Day 13 - Verify Setup")]
    static void Verify()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "LevelScene")
        { Debug.LogWarning("Day 13: open LevelScene and make it active."); return; }
        var controllers = InScene(scene);
        if (controllers.Length != 1)
        { Debug.LogWarning("Day 13: expected one controller, found " + controllers.Length + ". Run Install in LevelScene."); return; }
        var controller = controllers[0];
        if (!controller.enabled || !controller.gameObject.activeInHierarchy)
        { Debug.LogWarning("Day 13: controller is disabled or inactive.", controller); return; }
        var behaviours = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true));
        bool player = behaviours.Any(b => b != null && b.GetType().Name == "PlayerStats");
        bool dash = behaviours.Any(b => b != null && b.GetType().Name == "PlayerController");
        if (!player || !dash)
            Debug.LogWarning("Day 13: PlayerStats or PlayerController not found in scene. Runtime-spawned player can still be detected.", controller);
        if (controller.damageNumbers && controller.numberFont == null && TMPro.TMP_Settings.defaultFontAsset == null)
            Debug.LogWarning("Day 13: no TMP default font. Assign Number Font in Inspector.", controller);
        Debug.Log("Day 13: Setup OK (controller installed). Test HP changes and dash in Play Mode.", controller);
    }
}
