# REFACTORY v0.4.0 · Day 10 · Research Tree

## Integration and installation

Runtime and Editor sources compiled against Unity 6000.3.26f1 assemblies. The Day 10 installation and gameplay have not been run in the live Editor. The previous screenshot reporting 91 successful static checks predates Day 10. LevelScene on disk still had a null construction reference during inspection. The scene file was left untouched.

1. Preserve current edits and open LevelScene alone in Edit Mode. Let Unity import the new scripts, resource JSON and sprites.
2. Run **Tools > REFACTORY > v0.4.0 > Install All Systems** to include the Day 9 dependencies. If Day 9 is already installed in the current scene, **Tools > REFACTORY > Day 10 > Install Research System** also works.
3. Run **Tools > REFACTORY > v0.4.0 > Validate All Systems**. Inspect the Console, ResearchManager and the last catalog entry on BaseConstruction. Check Undo, redo and a second install, then save LevelScene manually.
4. Use a disposable user-data location for Play Mode. The game can autosave at base. A scene copy alone can still share real player saves.

## Controls and economy

- N opens construction. Choose Production > Research Laboratory. Rotate with R, place with left click and close with Esc. One lab per base, 4 × 4 half-unit cells, 12 metal_plate, 5 crystal and 8 scrap. The runtime lab uses a collider and a sprite renderer. It can move with M. Dismantling is rejected while a project is active.
- Stand within 2.5 world units and press **L**. K remains available for unclaimed expedition loot. Select a category to focus its branch, scroll to other nodes and click a technology for its prerequisites, duration and unlocks. L or Esc closes the panel. The manager uses the same modal input arbitration as the factory.
- Successful expeditions award 10 RP by default. A stored success counter prevents duplicate payouts. Earlier successes in pre-research checkpoints become the initial baseline. No historical payout on load.
- Research Data is a stackable dungeon material. Treasure rolls have a 10% chance and Elite or Boss rolls have a 12% chance for one data item, taken from the old crystal ranges. The guaranteed first boss upgrade stays intact. Normal and Rest loot are unchanged. Convert one item at the lab for 10 RP. Automated production gives no RP.
- Starting a valid project charges its cost once. The grid requests 20 PU only during research. A shortage holds remaining time until power returns. Scaled time pauses with the game. Closing the menu and entering the dungeon do not stop the project. As before, only base checkpoints are committed. Leaving mid-expedition can discard progress since the last safe checkpoint.
- Completing Industrial Research I awards 5 RP once. Its branch access is live. Later machine, recipe, energy, logistics, survival and building effects are explicitly marked planned. All basic Day 1–9 features remain available.

## Tree and configuration

| Category | ID | RP | Seconds | Requires |
| --- | --- | ---: | ---: | --- |
| Industrial Engineering | industrial_research_1 | 20 | 30 | None |
| Energy Technology | energy_storage_2 | 35 | 60 | industrial_research_1 |
| Logistics | logistics_2 | 40 | 75 | industrial_research_1 |
| Biotechnology | hydroponics_2 | 30 | 55 | industrial_research_1 |
| Industrial Engineering | industrial_engineering_2 | 50 | 90 | industrial_research_1 |
| Energy Technology | advanced_energy | 60 | 120 | energy_storage_2 and industrial_engineering_2 |
| Infrastructure | infrastructure_2 | 45 | 80 | industrial_research_1 |
| Survival Technology | survival_technology_1 | 25 | 45 | None |

Edit Assets/Resources/technologies.json for the six categories, prerequisite arrays, durations, prices, one-time bonuses, descriptions and unlock keys. Each category index maps to a manager icon. Keep IDs stable. Validation checks missing and duplicate IDs, missing parents, cycles, category indices and invalid durations or prices. Changed prerequisites can invalidate previous completion histories. Active projects retain their paid duration across reloads.

ResearchManager.IsResearched(id) checks completion. ResearchManager.IsUnlocked(key) checks a recorded technology entitlement such as device.battery.2, conveyor.2, recipe.hydroponics.2, machine.2, efficiency.2, device.generator.2, construction.2 or survival.1. A token records eligibility for future content. No Day 11 upgrades were implemented. Existing prototype unlocks are independent.

The chosen times, branch links, 10 RP expedition award, 5 RP first objective, loot shares, L binding and single-laboratory limit are initial design choices. Manager settings expose reward rates, power, priority and interaction distance.

## Checkpoints

The existing checkpoint envelope and v1–v3 layout migration remain in place. Research state schema 1 is optional. Old saves load with zero points, no projects and no retroactive expedition credit. The new state persists points, completed IDs, active ID, paid duration, remaining time, reward watermark, completion signal, lab ID, watts and priority. Completed IDs also represent claimed objective bonuses. Construction kind 11 follows the existing IDs 0–10. Position, rotation and material refund use the existing construction record.

BaseConstruction restores the dynamic lab and registers it with FactoryPowerManager before the research state is validated and applied. Unknown IDs, broken dependencies, missing or mismatched lab identities, bad timers and mismatched success counts reject the state. The original backup and rollback paths remain. Preserve existing save files before manually testing a different build. Downgrading a new checkpoint is unsupported.

## Files

New scripts with new Unity metadata:

- Assets/Editor/RefactoryResearchInstaller.cs
- Assets/_Project/Scripts/Factory/{ResearchManager,ResearchTree,ResearchLaboratory,ResearchPanel}.cs
- Assets/Resources/technologies.json and its metadata

Modified files:

- Assets/Editor/{RefactoryAlphaCheckpoint,RefactoryExpansionInstaller}.cs
- Assets/_Project/Scripts/Factory/{BaseConstruction,ConstructionMenu,ConstructionPlacement,FactoryPowerManager}.cs
- Assets/_Project/Scripts/Dungeon/{LootChest,RefactoryDungeonRewardsV030}.cs
- Assets/_Project/Scripts/Save/RefactorySaveV030.cs
- Assets/_Project/Scripts/UI/RefactoryUILayout.cs
- Assets/Resources/items.json and Assets/Resources/RefactorySpriteCatalog.asset
- Docs/DAY10_RESEARCH_TREE.md is this report.

New point-filtered PNG files and metadata in Assets/_Project/Art/Textures at 20 pixels per unit:

- Research_{Idle,Active,Complete,Offline}.png are 40 × 40 top-down laboratory states.
- Research_{Industry,Energy,Logistics,Bio,Survival,Infrastructure}.png are 16 × 16 category icons.
- Research_{Locked,Available,Working,Done}.png are 16 × 16 status icons.
- Research_Data.png is the 16 × 16 pickup icon referenced through the sprite catalog.

## Actual checks

- Initial free space on C was 57.66 GB. No release build or player save operations. Existing asset metadata was kept.
- Static file checks verified 33 implementation files against staged sources, distinct GUIDs in that set, PNG dimensions, point filtering, catalog link, 21 item IDs and 8 technology IDs. Both runtime and Editor Roslyn compilations exited 0. This is separate from Unity scene validation.
- Isolated .NET tests exercised the actual tree, inventory and laboratory load with Unity stubs and extracted power, loot and registration logic. Passed missing, duplicate and circular dependencies, insufficient funds, all eight branches, two-parent gating, one-time awards, data depletion, repeated starts, 500 loot choices and power loss at 19 PU followed by a 20 PU supply. Pausing held the timer. Synthetic JSON restored the remaining project, lab binding and claimed reward count. A missing laboratory was rejected. These tests use System.Text.Json, not Unity disk serialization.
- Simulated Editor tests called the Day 10 installer three times including a Day 9 rerun. They preserved prior catalog objects, retained a custom price and created one manager. The extracted construction branch added a lab with collider and stable ID and rejected a second lab. Real object placement, Editor Undo and prefab serialization remain unverified.
- Existing isolated Day 2–9 suites and combined loot-to-food, storage and placement harnesses all exited 0. Earlier suites include snapshots. No standalone Day 1 executable was available. The combined Day 10 harness reran synthetic legacy v1–v3 checkpoints, 2,000 CPU-only steps with 1,000 floor lookups, 500 belts and 30 automated machines in 171 ms, and a six-hour simulation with 1,517 deliveries. These are isolated measurements with no Unity rendering or physics.
- No live Day 10 Unity static validation or Play Mode test was executed. Local harnesses and logs are under Documents/Codex/2026-11-09/mam/work/day10.

## Manual Unity checklist

- [ ] Install twice, validate, undo, redo, save and reopen the scene. Confirm one manager, one catalog entry and original machine settings.
- [ ] Use a disposable legacy checkpoint. Confirm no back pay or missing Day 9 structures. Earn a success, reopen rewards, claim pending items and check that RP was granted once.
- [ ] Test lab placement with insufficient materials, collision, valid placement, rotation, relocation and a duplicate attempt. Confirm a single power request.
- [ ] Convert one Research Data item. Check its icon, consumed stack and RP. Verify ordinary machines and conveyors produce no RP.
- [ ] Test L, Esc, J/K, N, V, P, Tab and inventory clicks. Check readability, category focus and scrolling at 1280 × 720 and 1920 × 1080.
- [ ] Start Industrial Research I. Check a single payment. Pause, cut power, exhaust battery backup, re-enable generation, visit the dungeon, return and verify time and completion. Confirm the four lab sprites.
- [ ] Save mid-project, reload twice, check timer, priority, balance, laboratory ID, completed prerequisites and reward counts. Check that the first bonus never repeats and both prerequisites are required for Advanced Energy.
