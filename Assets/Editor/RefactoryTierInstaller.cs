using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class RefactoryTierInstaller
{
    const string Label="Install Machine Upgrades";

    [MenuItem("Tools/REFACTORY/Day 11/Install Machine Upgrades")]
    internal static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/Scenes/LevelScene.unity" ||
           SceneManager.sceneCount!=1 || PrefabStageUtility.GetCurrentPrefabStage()!=null)
        { Debug.LogError("Open LevelScene alone in Edit Mode.");return; }
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        try
        {
            var roots=scene.GetRootGameObjects();
            T[] All<T>() where T:Component=>roots.SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
            var saves=All<RefactorySaveV030>();
            if(saves.Length!=1 || !saves[0].construction || !saves[0].power || All<BaseConstruction>().Length!=1)
                throw new InvalidOperationException("Run v0.4.0 > Install All Systems to install the Day 9 dependencies.");
            var save=saves[0];
            var managers=All<MachineUpgrades>();
            if(!save.research || managers.Length>1 || (save.machineUpgrades && save.machineUpgrades!=managers.SingleOrDefault()))
                throw new InvalidOperationException("Install Day 10 first and resolve conflicting upgrade managers.");
            var manager=managers.SingleOrDefault();
            if(!manager)manager=Undo.AddComponent<MachineUpgrades>(save.gameObject);
            if(!manager.isActiveAndEnabled || (manager.save && manager.save!=save))
                throw new InvalidOperationException("Disabled manager or conflicting checkpoint");
            Undo.RecordObjects(new UnityEngine.Object[]{save,manager},Label);
            save.machineUpgrades=manager;
            manager.save=save;
            string[] names={"Steel","Plasma","RailBlue","RailPurple","I","II","III","Upgrade"};
            if(manager.art==null || manager.art.Length<names.Length)Array.Resize(ref manager.art,names.Length);
            for(int i=0;i<names.Length;i++)if(!manager.art[i])
                manager.art[i]=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/Tier_"+names[i]+".png");
            if(!manager.Check(out var issue))throw new InvalidOperationException(issue);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Machine upgrades ready. Save LevelScene. H near a machine or in V mode.");
        }
        catch(Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Upgrade installation cancelled. "+ex.Message);
        }
    }
}
