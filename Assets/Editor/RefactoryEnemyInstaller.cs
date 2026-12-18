using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class RefactoryEnemyInstaller
{
    const string Label="Install Enemy Expansion";

    [MenuItem("Tools/REFACTORY/Day 12/Install Enemy Expansion")]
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
            var packs=All<EnemyExpansion>();
            if(dungeons.Length!=1 || !dungeons[0].isActiveAndEnabled || packs.Length>1 ||
               (packs.Length==1 && packs[0].gameObject!=dungeons[0].gameObject))
                throw new InvalidOperationException("Expected one active dungeon and at most one expansion on it");
            var manager=packs.SingleOrDefault();
            if(!manager)manager=Undo.AddComponent<EnemyExpansion>(dungeons[0].gameObject);
            Undo.RecordObjects(new UnityEngine.Object[]{manager},Label);
            if(!manager.definitions)manager.definitions=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/industrialEnemies.json");
            if(!manager.template)manager.template=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Slime.prefab");
            if(!manager.pickup)manager.pickup=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/iron.prefab");
            if(!manager.isActiveAndEnabled)throw new InvalidOperationException("Enemy expansion disabled");
            if(!manager.Check(out var issue))throw new InvalidOperationException(issue);
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Enemy expansion ready. Validate and save LevelScene.");
        }
        catch(Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Enemy installation cancelled. "+ex.Message);
        }
    }
}
