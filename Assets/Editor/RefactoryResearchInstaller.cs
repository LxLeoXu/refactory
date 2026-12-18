using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Kind=BaseConstruction.Kind;

public static class RefactoryResearchInstaller
{
    const string Label="Install Research System";

    [MenuItem("Tools/REFACTORY/Day 10/Install Research System")]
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
            var build=save.construction;
            var managers=All<ResearchManager>();
            if(managers.Length>1 || (save.research && save.research!=managers.SingleOrDefault()) ||
                All<ResearchLaboratory>().Length>0)
                throw new InvalidOperationException("Conflicting research objects. Laboratories are built at runtime.");
            var manager=managers.SingleOrDefault();
            if(!manager)manager=Undo.AddComponent<ResearchManager>(save.gameObject);
            if(!manager.isActiveAndEnabled || (manager.save && manager.save!=save))
                throw new InvalidOperationException("Disabled manager or conflicting checkpoint");
            Undo.RecordObjects(new UnityEngine.Object[]{save,manager,build},Label);
            save.research=manager;manager.save=save;
            if(!manager.definitions)manager.definitions=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/technologies.json");
            Sprite[] Art(Sprite[] list,params string[] names)
            {
                if(list==null || list.Length==0)list=new Sprite[names.Length];
                if(list.Length!=names.Length)throw new InvalidOperationException("Unexpected research icon count");
                for(int i=0;i<names.Length;i++)
                {
                    if(!list[i])list[i]=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/Research_"+names[i]+".png");
                    if(!list[i])throw new InvalidOperationException("Missing research sprite "+names[i]);
                }
                return list;
            }
            manager.labArt=Art(manager.labArt,"Idle","Active","Complete","Offline");
            manager.categoryArt=Art(manager.categoryArt,"Industry","Energy","Logistics","Bio","Survival","Infrastructure");
            manager.statusArt=Art(manager.statusArt,"Locked","Available","Working","Done");
            if(build.catalog.Length==(int)Kind.Lab)
            {
                var lab=new BaseConstruction.Definition(Kind.Lab,"Research Laboratory",4,4,
                    BaseConstruction.Cost("metal_plate",12),BaseConstruction.Cost("crystal",5),BaseConstruction.Cost("scrap",8));
                build.catalog=build.catalog.Concat(new[]{lab}).ToArray();
            }
            var plan=build.catalog[(int)Kind.Lab];
            if(plan.kind!=Kind.Lab)throw new InvalidOperationException("Catalog ID conflict");
            if(!plan.icon)plan.icon=manager.labArt[0];
            if(!build.Check(out var issue) || !manager.Check(out issue) || !save.CheckSetup(out issue))
                throw new InvalidOperationException(issue);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Research configured. Save LevelScene. N > Production > Research Laboratory, then L nearby.");
        }
        catch(Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Research installation cancelled. "+ex.Message);
        }
    }
}
