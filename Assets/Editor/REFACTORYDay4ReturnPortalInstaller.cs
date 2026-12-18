#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// One-click scene setup. Does not modify DungeonGenerator, RunManager, or prefabs.
/// Safe to run again: reuses existing scene controller and does not add duplicate events.
/// </summary>
public static class REFACTORYDay4ReturnPortalInstaller
{
    [MenuItem("Tools/REFACTORY/v0.3/Day 4 - Install Return Portal")]
    private static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("REFACTORY", "Exit Play Mode before installing.", "OK");
            return;
        }

        DungeonGenerator generator = UnityEngine.Object.FindFirstObjectByType<DungeonGenerator>();
        if (generator == null || generator.player == null)
        {
            EditorUtility.DisplayDialog("REFACTORY",
                "Open LevelScene and assign DungeonGenerator > Player first.", "OK");
            return;
        }

        // Important: this must NOT be parented to the DungeonGenerator, because
        // Generate() deletes all of its children on each new expedition.
        GameObject go = GameObject.Find("REFACTORY_ReturnPortal");
        if (go == null)
        {
            go = new GameObject("REFACTORY_ReturnPortal");
            Undo.RegisterCreatedObjectUndo(go, "Create Dungeon Return Portal");
        }

        RefactoryDungeonReturnPortal controller = go.GetComponent<RefactoryDungeonReturnPortal>();
        if (controller == null)
            controller = Undo.AddComponent<RefactoryDungeonReturnPortal>(go);

        Sprite artwork = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/DungeonGate.png");
        Undo.RecordObject(controller, "Configure Return Portal");
        controller.Configure(generator, generator.player, artwork);

        bool linked = controller.ReturnEvent.GetPersistentEventCount() > 0;
        if (!linked)
        {
            MonoBehaviour[] behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null || behaviour.GetType().Name != "RunManager") continue;
                MethodInfo method = behaviour.GetType().GetMethod("FinishRun",
                    BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                if (method == null || method.ReturnType != typeof(void)) continue;

                try
                {
                    UnityAction callback = Delegate.CreateDelegate(typeof(UnityAction), behaviour, method, false)
                        as UnityAction;
                    if (callback == null) continue;
                    UnityEventTools.AddPersistentListener(controller.ReturnEvent, callback);
                    linked = true;
                    break;
                }
                catch (ArgumentException) { }
            }
        }

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        string message = linked
            ? "Portal installed and linked to RunManager.FinishRun()."
            : "Portal installed, but RunManager.FinishRun() was not found. Assign it manually in On Return To Base. No automatic teleport fallback is used.";
        Debug.Log("REFACTORY Day 4: " + message, go);
        EditorUtility.DisplayDialog("REFACTORY Day 4", message + "\nSave the scene and test in Play Mode.", "OK");
    }
}
#endif
