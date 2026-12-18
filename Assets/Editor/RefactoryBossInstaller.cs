using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class RefactoryBossInstaller
{
    const string Label="Install Boss Expansion";

    [MenuItem("Tools/REFACTORY/Day 14/Install Boss Expansion")]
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
            var dungeons=All<DungeonGenerator>();
            var managers=All<BossExpansion>();
            var biomes=All<DungeonBiomes>();
            var saves=All<RefactorySaveV030>();
            if(dungeons.Length!=1 || biomes.Length!=1 || saves.Length!=1 || managers.Length>1 ||
               !biomes[0].isActiveAndEnabled || biomes[0].gameObject!=dungeons[0].gameObject ||
               (managers.Length==1 && managers[0].gameObject!=dungeons[0].gameObject))
                throw new InvalidOperationException("Check LevelScene dungeon, checkpoint and Day 13 biomes");
            var manager=managers.SingleOrDefault();
            if(!manager)manager=Undo.AddComponent<BossExpansion>(dungeons[0].gameObject);
            Undo.RecordObjects(new UnityEngine.Object[]{manager},Label);
            if(!manager.save)manager.save=saves[0];
            if(!manager.biomes)manager.biomes=biomes[0];
            if(!manager.feedback)manager.feedback=All<RefactoryCombatFeelV030>().FirstOrDefault();
            if(!manager.isActiveAndEnabled)throw new InvalidOperationException("Boss expansion disabled");
            if(!manager.Check(out var issue))throw new InvalidOperationException(issue);
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Boss expansion ready. Validate and save LevelScene.");
        }
        catch(Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Boss installation cancelled. "+ex.Message);
        }
    }
}
