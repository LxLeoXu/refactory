using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class RefactoryBiomeInstaller
{
    const string Label="Install Dungeon Biomes";

    [MenuItem("Tools/REFACTORY/Day 13/Install Dungeon Biomes")]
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
            var managers=All<DungeonBiomes>();
            var runs=All<RunManager>();
            var packs=All<EnemyExpansion>();
            if(dungeons.Length!=1 || runs.Length!=1 || packs.Length!=1 || managers.Length>1 ||
               runs[0].dungeon!=dungeons[0] || packs[0].gameObject!=dungeons[0].gameObject ||
               (managers.Length==1 && managers[0].gameObject!=dungeons[0].gameObject))
                throw new InvalidOperationException("Check the single dungeon, RunManager and Day 12 expansion");
            var manager=managers.SingleOrDefault();
            if(!manager)manager=Undo.AddComponent<DungeonBiomes>(dungeons[0].gameObject);
            Undo.RecordObjects(new UnityEngine.Object[]{manager},Label);
            if(!manager.run)manager.run=runs[0];
            if(!manager.expansion)manager.expansion=packs[0];
            if(!manager.definitions)manager.definitions=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/dungeonBiomes.json");
            if(!manager.isActiveAndEnabled)throw new InvalidOperationException("Dungeon biomes disabled");
            if(!manager.Check(out var issue))throw new InvalidOperationException(issue);
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Dungeon biomes ready. Validate and save LevelScene.");
        }
        catch(Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Biome installation cancelled. "+ex.Message);
        }
    }
}
