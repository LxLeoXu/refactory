using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RefactoryAlphaCheckpoint
{
    const string Menu = "Tools/REFACTORY/v0.4.0/";
    const string Label = "Install REFACTORY v0.4.0";
    static bool Ready()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.sceneCount == 1 &&
            PrefabStageUtility.GetCurrentPrefabStage() == null &&
            SceneManager.GetActiveScene().path == "Assets/Scenes/LevelScene.unity") return true;
        Debug.LogError("Open LevelScene alone in Edit Mode, outside Prefab Mode.");
        return false;
    }

    static T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    [MenuItem(Menu + "Install All Systems")]
    static void Install()
    {
        if (!Ready()) return;
        var before = new Audit();
        before.Run(false);
        if (before.errors != 0) { before.Report(); return; }
        var selection = Selection.objects;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        try
        {
            void Step(string name, Action install, Func<bool> installed)
            {
                Physics2D.SyncTransforms();
                install();
                Undo.FlushUndoRecordObjects();
                if (!installed()) throw new InvalidOperationException(name + " failed. See preceding installer diagnostics.");
            }
            var save = All<RefactorySaveV030>().Single();
            Step("Hydroponics", RefactoryHydroponicsInstaller.Install, () => All<HydroponicStation>().Length == 1);
            Step("Food Processor", RefactoryHydroponicsInstaller.InstallProcessor, () => All<FoodProcessor>().Length == 1);
            Step("Power", RefactoryPowerInstaller.Install, () => save.power && save.power.generator);
            Step("Storage", RefactoryStorageInstaller.Install, () => save.power.batteries.Length > 0 && save.power.ValidStorage());
            Step("Conveyors", RefactoryConveyorInstaller.Install, () => save.conveyors);
            Step("Automation", RefactoryAutomationInstaller.Install, () => All<FactoryAutomationPanel>().Length == 1);
            Step("Base expansion", RefactoryExpansionInstaller.Install, () => save.construction);
            Step("Research", RefactoryResearchInstaller.Install, () => save.research);
            Step("Machine tiers", RefactoryTierInstaller.Install, () => save.machineUpgrades);
            Step("Enemy expansion",RefactoryEnemyInstaller.Install,()=>save.dungeon.GetComponent<EnemyExpansion>());
            Step("Dungeon biomes",RefactoryBiomeInstaller.Install,()=>save.dungeon.GetComponent<DungeonBiomes>());
            Step("Boss expansion",RefactoryBossInstaller.Install,()=>save.dungeon.GetComponent<BossExpansion>());
            Step("Polish",RefactoryPolishInstaller.Install,()=>RefactoryPolishInstaller.Check(All<GJGameMusic>().SingleOrDefault()));
            var after = new Audit();
            after.Run(true);
            after.Report();
            if (after.errors != 0) throw new InvalidOperationException("Post-install checks failed.");
            Undo.SetCurrentGroupName(Label);
            Undo.CollapseUndoOperations(group);
            Debug.Log("Installation complete. Review and save LevelScene manually.");
        }
        catch (Exception ex)
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("Installation rolled back. " + ex.Message);
        }
        finally { Selection.objects = selection; }
    }

    [MenuItem(Menu + "Validate All Systems")]
    static void Validate()
    {
        if (!Ready()) return;
        var audit = new Audit();
        audit.Run(true);
        audit.Report();
    }

    [MenuItem("Tools/REFACTORY/Day 17/Run Release Readiness Checks")]
    static void CheckReleaseReadiness()
    {
        if (!Ready()) return;
        var audit = new Audit();
        audit.Run(true);
        audit.Report();
        SaveDiagnostics.Validate();

        if (audit.errors > 0)
            Debug.LogError("Day 17 release gate / Static failures require review. See the preceding validation results.");
        else
            Debug.Log("Day 17 release gate / Master static checks passed. Review checkpoint diagnostics separately.");

        Debug.LogWarning("Day 17 / Unity verification pending\n" +
            "This command does not run Unity Play Mode or certify release readiness. " +
            "Verify both biomes and bosses, complete factory and expedition loops, " +
            "historical save migration and recovery, UI and profiling. " +
            "See Docs/DAY17_QA_AND_BALANCING.md.");
    }
    sealed class Audit
    {
        public int errors;
        int warnings, passed;
        readonly List<string> lines = new List<string>();
        readonly HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> recipes = new HashSet<string>(StringComparer.Ordinal);
        void Check(bool ok, string description)
        {
            if (ok) passed++; else errors++;
            lines.Add((ok ? "PASS " : "ERROR ") + description);
        }
        void Warn(string message) { warnings++; lines.Add("WARN " + message); }
        public void Report()
        {
            string text = $"REFACTORY static checks only | {passed} passed, {warnings} warnings, {errors} errors\n" +
                string.Join("\n", lines.OrderBy(line => line.StartsWith("ERROR ") ? 0 : line.StartsWith("WARN ") ? 1 : 2));
            if (errors > 0) Debug.LogError(text);
            else if (warnings > 0) Debug.LogWarning(text);
            else Debug.Log(text);
        }
        T One<T>(bool required = true) where T : Behaviour
        {
            var list = All<T>();
            if (!required && list.Length == 0) return null;
            Check(list.Length == 1 && list[0].isActiveAndEnabled, typeof(T).Name + " active, unique (found " + list.Length + ")");
            return list.Length == 1 ? list[0] : null;
        }
        BaseStorageChest Storage()
        {
            // The v0.3 panel calls the legacy chest's data API with its old input loop disabled.
            var chests = All<BaseStorageChest>();
            var panels = All<RefactoryStorageV030>().Where(p => p.isActiveAndEnabled).ToArray();
            if (chests.Length != 1)
            {
                Check(false, $"Expected one BaseStorageChest data component, found {chests.Length}");
                return null;
            }
            var chest = chests[0];
            bool usable = chest.gameObject.activeInHierarchy &&
                (panels.Length == 0 ? chest.enabled :
                 panels.Length == 1 && panels[0].Storage == chest &&
                 (!chest.enabled || panels[0].DisablesLegacyUI));
            Check(usable, $"Storage requires one active UI linked to the chest (active v0.3 panels: {panels.Length}, legacy enabled: {chest.enabled})");
            return chest;
        }

        static T Data<T>(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/" + name + ".json");
            if (!asset) throw new InvalidOperationException("Missing " + name + ".json");
            return JsonUtility.FromJson<T>(asset.text);
        }
        void Recipe(CraftingRecipe r, HashSet<string> seen)
        {
            Check(r != null && !string.IsNullOrWhiteSpace(r.id) && seen.Add(r.id) &&
                ids.Contains(r.resultItemId) && r.resultAmount > 0 && r.ingredients != null &&
                r.ingredients.Length > 0 && r.ingredients.All(i => i != null && ids.Contains(i.itemId) && i.amount > 0) &&
                r.ingredients.GroupBy(i => i.itemId).All(g => g.Sum(i => (long)i.amount) <= int.MaxValue),
                "Unique recipe, amounts and item IDs: " + r?.id);
        }
        void Catalog()
        {
            var items = Data<ItemCollection>("items").items;
            foreach (var item in items)
                Check(item != null && !string.IsNullOrWhiteSpace(item.id) && ids.Add(item.id) && item.maxStack > 0,
                    "Item and stack: " + item?.id);
            foreach (string id in new[]{"mushroom","energy_bar","canned_food","food_ration","nutrient_pack"})
                Check(items.Any(i => i != null && i.id == id && i.IsFood && i.hungerRestore > 0), "Food: " + id);
            foreach (string id in new[]{"biomass","nutrient_gel","scrap"}) Check(ids.Contains(id), "Material: " + id);
            foreach (var r in Data<CraftingRecipeCollection>("recipes").recipes) Recipe(r, recipes);
            Check(recipes.Count > 0, "Crafting catalog");
        }
        public void Run(bool full)
        {
            try
            {
                Catalog();
                var save = One<RefactorySaveV030>();
                var player = One<PlayerController>();
                var stats = One<PlayerStats>();
                var inv = One<Inventory>();
                var use = One<PlayerItemUse>();
                var craft = One<CraftingSystem>();
                var hud = One<HUD>();
                var storage = Storage();
                var refinery = One<RefactoryRefineryV030>();
                var dungeon = One<DungeonGenerator>();
                var run = One<RunManager>();
                One<RefactoryCraftingUIV030>();
                var grid = One<FactoryPowerManager>(full);
                var generator = One<BasicGenerator>(full);
                var belt = One<ConveyorSystem>(full);
                var panel = One<FactoryAutomationPanel>(full);
                One<HydroponicStation>(full);
                One<FoodProcessor>(full);
                Check(All<PauseMenu>().Count(x => x.isActiveAndEnabled) +
                    All<RefactoryPauseMenuV2>().Count(x => x.isActiveAndEnabled) == 1, "One active pause input handler");
                var roots = SceneManager.GetActiveScene().GetRootGameObjects();
                Check(roots.Count(r => r.name == "BaseRoom" && r.transform.Find("Stations")) == 1, "BaseRoom/Stations");
                foreach (var t in All<Transform>())
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                        Check(false, "Missing script on " + t.name);
                if (!save) return;
                Check(save.CheckSetup(out string error), "Checkpoint references and machine keys " + error);
                if(full)Check(save.CheckPolicy(out string policy),"Day 16 static checks / "+policy);
                Check(save.inventory == inv && save.stats == stats && save.playerController == player &&
                    use && player && use.gameObject == player.gameObject, "Player inventory and food use");
                Check(save.runManager == run && save.dungeon == dungeon && save.storage == storage &&
                    save.refinery == refinery, "Run, dungeon, storage and refinery registration");
                Check(craft && craft.inventory == inv && refinery && recipes.Contains(refinery.recipeId), "Crafting inventory and refinery recipe");
                Check(hud && (!hud.inventory || hud.inventory == inv) && (!hud.playerStats || hud.playerStats == stats), "HUD player references");
                var machines = All<FactoryMachine>();
                Check(machines.Length >= 4 && save.machines != null && machines.Length == save.machines.Length &&
                    machines.All(m => save.machines.Contains(m)), "Complete checkpoint machine roster");
                foreach (var m in machines)
                {
                    var station = m.GetComponent<TimedRecipeStation>();
                    Check(m.isActiveAndEnabled && m.GetComponents<FactoryMachine>().Length == 1 &&
                        (!m.crafting || m.crafting == craft) && (!m.player || m.player == player?.transform) &&
                        m.productionTime > 0 && m.control != null, "Machine configuration " + m.name);
                    if (!station) { Check(recipes.Contains(m.recipeId), m.name + " recipe " + m.recipeId); continue; }
                    var seen = new HashSet<string>();
                    foreach (var r in station.Recipes) Recipe(r, seen);
                    Check(station.enabled && station.idle && station.ready && station.lamp && seen.Contains(m.recipeId) &&
                        (station is HydroponicStation h ? h.growing : ((FoodProcessor)station).processing),
                        m.name + " station selection and art");
                    if (!station.allowAutomation) Warn(m.name + " opts out of automation. Setting preserved.");
                }
                if (!full) return;
                Check(RefactoryPolishInstaller.Check(One<GJGameMusic>()),"Day 15 music, effects, ambience and trim");
                One<RefactoryCombatFeelV030>();
                One<RefactoryPauseMenuV2>();
                var bossPack=One<BossExpansion>();
                string bossResult="Install Boss Expansion";
                Check(bossPack && bossPack.save==save && bossPack.Check(out bossResult),"Boss / "+bossResult);
                var biomes=One<DungeonBiomes>();
                string biomeResult="Install Dungeon Biomes";
                Check(biomes && dungeon && biomes.gameObject==dungeon.gameObject && biomes.run==run && biomes.Check(out biomeResult),"Biomes / "+biomeResult);
                var enemies=One<EnemyExpansion>();
                string enemyResult="Install Enemy Expansion";
                Check(enemies && enemies.gameObject==dungeon.gameObject && enemies.Check(out enemyResult),"Industrial enemies / "+enemyResult);
                var tiers=One<MachineUpgrades>();
                string tierResult="Install Machine Upgrades";
                Check(tiers && save.machineUpgrades==tiers && tiers.Check(out tierResult),"Machine upgrades / "+tierResult);
                var manager = One<ResearchManager>();
                string result = "Missing research installation";
                Check(manager && save.research==manager && manager.Check(out result), "Research tree, laboratory and assets: "+result);
                Check(ids.Contains("research_data"), "Research Data item");
                var construction = One<BaseConstruction>();
                string issue = "Missing Day 9 installation";
                Check(construction && construction == save.construction && construction.Check(out issue), "Construction grid, templates and zones: " + issue);
                Check(grid && generator && save.power == grid && grid.generator == generator &&
                    generator.grid == grid && generator.off && generator.running && generator.shortage &&
                    hud && hud.power == grid, "Generator, power manager and HUD");
                var cells = All<BasicBattery>();
                Check(grid && grid.ValidStorage() && cells.Length > 0 && cells.Length == grid.batteries.Length &&
                    cells.All(b => grid.batteries.Contains(b) && b.isActiveAndEnabled && b.Capacity > 0 &&
                        b.empty && b.charging && b.charged && b.discharging && b.disabledSprite), "Battery roster, IDs, capacity and sprites");
                Check(belt && save.conveyors == belt && belt.checkpoint == save && belt.baseRoom && belt.worldCamera &&
                    belt.straight && belt.corner && belt.arrow && belt.input && belt.output && belt.preview && belt.crate &&
                    belt.frames?.Length == 6 && belt.frames.All(f => f) && belt.tilesPerSecond > 0 &&
                    belt.sourceSpacing >= 1 && belt.scrapCost >= 0, "Conveyor references, settings and frames");
                Check(panel && panel.save == save && panel.autoIcon && panel.manualIcon && panel.inputIcon &&
                    panel.outputIcon && panel.blockedIcon && panel.powerIcon && panel.filterIcon, "Automation bindings and icons");
                if (generator && generator.output <= 0) Warn("Generator configured with no output.");
            }
            catch (Exception ex) { Check(false, ex.ToString()); }
        }
    }
}
