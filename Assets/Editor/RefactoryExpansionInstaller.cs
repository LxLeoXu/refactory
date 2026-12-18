using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Kind=BaseConstruction.Kind;

public static class RefactoryExpansionInstaller
{
    const string Label="Install Base Expansion";
    [MenuItem("Tools/REFACTORY/Day 9/Install Base Expansion")]
    internal static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/Scenes/LevelScene.unity" ||
            PrefabStageUtility.GetCurrentPrefabStage()!=null || SceneManager.sceneCount!=1)
        { Debug.LogError("Open LevelScene alone in Edit Mode.");return; }
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        try
        {
            var roots=scene.GetRootGameObjects();
            T[] All<T>() where T:Component => roots.SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
            var save=All<RefactorySaveV030>().Single();
            if(!save.power || !save.conveyors || !save.power.generator || save.power.batteries.Length==0 ||
                All<FactoryAutomationPanel>().Length!=1)throw new InvalidOperationException("Run Install All Systems to configure Days 3-8.");
            if(!save.CheckSetup(out var problem))throw new InvalidOperationException(problem);
            var all=All<BaseConstruction>();
            if(all.Length>1 || (save.construction && save.construction!=all.SingleOrDefault()))
                throw new InvalidOperationException("Conflicting construction components.");
            var build=all.SingleOrDefault();
            if(build && save.construction==build && build.Check(out _) && build.enabled)
            {Debug.Log("Base expansion already configured.");return;}
            if(!build)build=Undo.AddComponent<BaseConstruction>(save.gameObject);
            if(!build.enabled || (build.save && build.save!=save))throw new InvalidOperationException("Check construction component and checkpoint.");
            Undo.RecordObjects(new UnityEngine.Object[]{save,build},Label);
            build.save=save;
            save.construction=build;
            if(!build.crafting)build.crafting=All<CraftingSystem>().Single();
            var room=save.conveyors.baseRoom;
            var walls=room.GetComponentsInChildren<BoxCollider2D>(true);
            string[] names={"Wall_W","Wall_E","Wall_N"};
            for(int i=0;i<3;i++)if(!build.zones[i].wall)
                build.zones[i].wall=walls.SingleOrDefault(w=>w.name==names[i]) ??
                    throw new InvalidOperationException("Missing "+names[i]);
            Sprite Art(string key)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Textures/Build_"+key+".png")
                ?? throw new InvalidOperationException("Missing sprite Build_"+key);
            if(!build.reinforced)build.reinforced=Art("Reinforced");
            if(!build.edge)build.edge=Art("Edge");
            if(!build.corner)build.corner=Art("Corner");
            if(!build.marker)build.marker=Art("Marker");
            if(!build.preview)build.preview=Art("Preview");
            if(!build.openDoor)build.openDoor=Art("DoorOpen");
            var roster=new List<BaseConstruction.Starter>(build.starters??Array.Empty<BaseConstruction.Starter>());
            void Bind(GameObject obj,string id,Kind kind)
            {
                if(!roster.Any(t=>t.obj==obj))roster.Add(new BaseConstruction.Starter{obj=obj,key=id,kind=kind});
            }
            foreach(var m in save.machines)
            {
                Kind k=m.GetComponent<HydroponicStation>()?Kind.Farm:m.GetComponent<FoodProcessor>()?Kind.Processor:
                    m.recipeId=="metal_plate_recipe"?Kind.Furnace:m.recipeId=="weapon_part_recipe"?Kind.Assembler:Kind.Press;
                Bind(m.gameObject,RefactorySaveV030.MachineKey(m),k);
            }
            Bind(save.power.generator.gameObject,"starter:generator",Kind.Generator);
            foreach(var b in save.power.batteries)Bind(b.gameObject,"starter:"+b.batteryId,Kind.Battery);
            build.starters=roster.ToArray();
            foreach(var d in build.catalog)
            {
                if(d.kind==Kind.Lab)continue;
                if((int)d.kind<3){if(!d.icon)d.icon=Art(d.kind.ToString());continue;}
                if(!d.template)d.template=d.kind switch {
                    Kind.Chest=>save.storage.gameObject,
                    Kind.Farm=>All<HydroponicStation>().Single().gameObject,
                    Kind.Processor=>All<FoodProcessor>().Single().gameObject,
                    Kind.Generator=>save.power.generator.gameObject,
                    Kind.Battery=>save.power.batteries[0].gameObject,
                    _=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/GeneratedFactory/Prefabs/Factory_"+
                        (d.kind==Kind.Press?"ArmorPress":d.kind.ToString())+".prefab")
                };
                if(!d.template)throw new InvalidOperationException("Missing template "+d.kind);
                if(!d.icon)d.icon=d.template.GetComponentInChildren<SpriteRenderer>(true).sprite;
            }
            if(!build.Check(out problem))throw new InvalidOperationException(problem);
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Construction ready. Review and save LevelScene. Use N at base.");
        }
        catch(Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Base expansion cancelled. "+ex.Message);
        }
    }
}
