using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class RefactoryAutomationInstaller
{
    [MenuItem("Tools/REFACTORY/Day 8/Install Factory Automation")]
    internal static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/Scenes/LevelScene.unity" ||
            PrefabStageUtility.GetCurrentPrefabStage()!=null || SceneManager.sceneCount!=1)
        {
            Debug.LogError("Open LevelScene alone in Edit Mode.");
            return;
        }
        var roots=scene.GetRootGameObjects();
        T[] All<T>() where T:Component => roots.SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
        var saves=All<RefactorySaveV030>();
        var panels=All<FactoryAutomationPanel>();
        var art=new[]{"Auto","Manual","Input","Output","Blocked","Power","Filter"}
            .Select(id=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/Automation_"+id+".png")).ToArray();
        if (saves.Length!=1 || panels.Length>1 || art.Any(s=>!s) ||
            (panels.Length==1 && panels[0].save!=null && panels[0].save!=saves[0]))
        {
            Debug.LogError("Check automation sprites, checkpoint and duplicate panels.");
            return;
        }
        var save=saves[0];
        var panel=panels.SingleOrDefault();
        const string label="Install Factory Automation";
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(label);
        try
        {
            if (save.conveyors==null || save.power==null) RefactoryConveyorInstaller.Install();
            if (save.conveyors==null || save.power==null) throw new System.InvalidOperationException("Install Day 7 first.");
            if (!save.CheckSetup(out string error)) throw new System.InvalidOperationException(error);
            if (panel==null) panel=Undo.AddComponent<FactoryAutomationPanel>(save.gameObject);
            Undo.RecordObject(panel,label);
            panel.save=save;
            if (!panel.autoIcon) panel.autoIcon=art[0];
            if (!panel.manualIcon) panel.manualIcon=art[1];
            if (!panel.inputIcon) panel.inputIcon=art[2];
            if (!panel.outputIcon) panel.outputIcon=art[3];
            if (!panel.blockedIcon) panel.blockedIcon=art[4];
            if (!panel.powerIcon) panel.powerIcon=art[5];
            if (!panel.filterIcon) panel.filterIcon=art[6];
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject=panel.gameObject;
            Debug.Log("Automation ready. Save LevelScene. P near a machine, F8 for statistics.");
        }
        catch (System.Exception ex)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Automation installation cancelled. "+ex.Message);
        }
    }
}
