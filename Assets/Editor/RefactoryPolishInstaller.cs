using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class RefactoryPolishInstaller
{
    internal static bool Check(GJGameMusic music)
    {
        if(!music || !music.isActiveAndEnabled || !music.baseMusic || !music.dungeonMusic ||
           !music.bossMusic || !music.bank || !music.bank.Valid)return false;
        foreach(var k in new[]{"Meter","Vent","Pipe","Blocked","Stripe"})
            if(!RefactorySpriteCatalog.Load("Trim/"+k))return false;
        return true;
    }
    const string Label="Install Visual and Audio Polish";

    [MenuItem("Tools/REFACTORY/Day 15/Install Visual and Audio Polish")]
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
            var audio=All<GJGameMusic>();
            var saves=All<RefactorySaveV030>();
            if(audio.Length>1 || saves.Length!=1 || !saves[0].dungeon ||
               !saves[0].dungeon.GetComponent<BossExpansion>() || !saves[0].conveyors ||
               !saves[0].conveyors.baseRoom || All<RefactoryCombatFeelV030>().Length!=1)
                throw new InvalidOperationException("Check Day 14, combat feedback, audio and conveyor references. Run Install All Systems for missing days.");
            var manager=audio.SingleOrDefault();
            if(!manager)
            {
                var obj=new GameObject("Factory music");
                Undo.RegisterCreatedObjectUndo(obj,Label);
                manager=Undo.AddComponent<GJGameMusic>(obj);
            }
            Undo.RecordObjects(new UnityEngine.Object[]{manager},Label);
            if(!manager.bank)manager.bank=AssetDatabase.LoadAssetAtPath<PolishBank>("Assets/Resources/PolishBank.asset");
            AudioClip Track(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/GameJamMusic/Tracks/"+name+".ogg");
            if(!manager.baseMusic)manager.baseMusic=Track("Base_Factory");
            if(!manager.dungeonMusic)manager.dungeonMusic=Track("Dungeon_Exploration");
            if(!manager.bossMusic)manager.bossMusic=Track("ForgeHeart_Boss");
            if(!Check(manager))throw new InvalidOperationException("Check music, PolishBank and Trim catalog entries");
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Visual and audio polish ready. Validate and save LevelScene.");
        }
        catch(Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Polish installation cancelled. "+ex.Message);
        }
    }
}
