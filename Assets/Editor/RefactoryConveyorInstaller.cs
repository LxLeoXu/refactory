using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class RefactoryConveyorInstaller
{
    [MenuItem("Tools/REFACTORY/Day 7/Install Conveyor System")]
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
        var bases=roots.Where(r=>r.name=="BaseRoom").ToArray();
        var systems=All<ConveyorSystem>();
        var cameras=All<Camera>().Where(c=>c.CompareTag("MainCamera")).ToArray();
        if (saves.Length!=1 || bases.Length!=1 || systems.Length>1 || cameras.Length!=1)
        {
            Debug.LogError("Check BaseRoom, main camera, checkpoint and duplicate conveyor systems.");
            return;
        }
        var save=saves[0];
        var manager=systems.SingleOrDefault();
        if (manager!=null && manager.checkpoint!=null && manager.checkpoint!=save)
        {
            Debug.LogError("Conveyor system belongs to another checkpoint.");
            return;
        }
        var sprites=new[]{"Straight","Corner","Arrow","Input","Output","Preview","Crate","Straight1","Corner1","Straight2","Corner2","Straight3","Corner3"}
            .Select(n=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/Belt_"+n+".png")).ToArray();
        if (sprites.Any(s=>s==null)) { Debug.LogError("Missing conveyor sprites."); return; }
        if (manager!=null && save.conveyors==manager && save.power!=null && manager.checkpoint==save &&
            manager.baseRoom!=null && manager.worldCamera!=null && manager.straight && manager.corner &&
            manager.arrow && manager.input && manager.output && manager.preview && manager.crate && manager.frames!=null && manager.frames.Length==6 && manager.frames.All(f=>f!=null))
        {
            Debug.Log("Conveyors already installed.");
            return;
        }
        const string label="Install Conveyor System";
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(label);
        try
        {
            if (save.power==null) RefactoryPowerInstaller.Install();
            if (save.power==null) throw new System.InvalidOperationException("Day 5 power system required.");
            if (manager==null) manager=Undo.AddComponent<ConveyorSystem>(save.gameObject);
            Undo.RecordObjects(new Object[]{save,manager},label);
            manager.checkpoint=save;
            if (manager.baseRoom==null) manager.baseRoom=bases[0].transform;
            if (manager.worldCamera==null) manager.worldCamera=cameras[0];
            if (!manager.straight) manager.straight=sprites[0];
            if (!manager.corner) manager.corner=sprites[1];
            if (!manager.arrow) manager.arrow=sprites[2];
            if (!manager.input) manager.input=sprites[3];
            if (!manager.output) manager.output=sprites[4];
            if (!manager.preview) manager.preview=sprites[5];
            if (!manager.crate) manager.crate=sprites[6];
            if (manager.frames==null || manager.frames.Length!=6 || manager.frames.Any(f=>f==null))
                manager.frames=sprites.Skip(7).ToArray();
            save.conveyors=manager;
            if (!save.CheckSetup(out string error)) throw new System.InvalidOperationException(error);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject=manager.gameObject;
            Debug.Log("Conveyors installed. Save LevelScene.");
        }
        catch (System.Exception ex)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Conveyor installation cancelled. "+ex.Message);
        }
    }
}
