# REFACTORY v0.4.0 · Industrial Survival
## Day 11 · Machine upgrades and industrial progression

15 December 2026 · Unity 6000.3.26f1 · Source and isolated tests complete. Live scene integration pending.

### Unity installation

1. Preserve any open LevelScene edits. Do not reload over unsaved work. The previous Unity log records 95 checks passing before Day 11. The inspected disk copy of Assets/Scenes/LevelScene.unity still shows construction with fileID 0.
2. Open LevelScene alone in Edit Mode outside Prefab Mode. Let the scripts and textures import.
3. Run **Tools > REFACTORY > v0.4.0 > Install All Systems** to include all dependencies. With Day 10 already installed in the active scene, **Tools > REFACTORY > Day 11 > Install Machine Upgrades** also works. The installer uses Undo, links the checkpoint, supplies missing sprites and retains custom rules. It does not save the scene.
4. Run **Tools > REFACTORY > v0.4.0 > Validate All Systems**. Inspect the Console, ensure one MachineUpgrades on the checkpoint with eight sprites, and save the verified LevelScene with Ctrl+S. Confirm the installation after reopening.
5. For gameplay checks use disposable data in a separate persistent data location. Existing base autosaves can write during normal gameplay.

### Controls and gameplay

- N opens construction. All new units start at Tier I. M still moves a machine. Existing catalog IDs, zones and footprints are unchanged. The fixed refinery upgrades at its original location.
- L near the research laboratory opens the technology tree. Research unlocks permission to purchase the next tier.
- H near a machine at base opens or closes the upgrade panel. H avoids the permanent player upgrade key U. The nearest eligible unit within 2.6 world units is selected. Esc closes the panel. Compare existing and next stats, required technology, materials in the backpack, and the blocking reason. Click Upgrade once for each tier.
- Finish active work and refinery queues before upgrading. An automatic line can start again when ingredients are present. Use P to disable it temporarily and restore the desired mode afterwards. Completed output and staged inputs can remain in their buffers.
- V enters belt placement. New tiles start at I. H switches the upgrade target between II and III. Hover an existing belt and use Shift + left click to buy that step. Shift + R/T and the previous port, filter and removal keys remain available. Upgrading preserves the tile and its cargo.
- P shows machine tier and adjusted duration. F8 labels statistics by tier. The power HUD labels the selected generator and nearby battery.

### Defaults and tuning

| Statistic | I | II | III |
| --- | ---: | ---: | ---: |
| Production speed | 1x | 1.5x | 2x |
| Production demand | 1x | 1.25x | 1.5x |
| Input / output | 20 / 20 | 40 / 40 | 80 / 80 |
| Generator PU | 100 | 250 | 500 |
| Battery EU | 500 | 1500 | 4000 |
| Maximum charge / discharge PU | 30 | 60 | 100 |
| Belt tiles per second | 2 | 4 | 6 |
| Active PU per tile | 0.5 | 0.8 | 1.2 |

Tier I retains authored recipe times, power overrides, ProductionControl capacities, generator output, battery configuration and conveyor settings. Edit the higher tier values on MachineUpgrades > Rules > Second / Third. The listed production multipliers are relative to the original recipe and PU demand. A machine inbox can hold multiple backpack stacks up to its configured capacity. Player stack limits remain unchanged.

| Target | I to II | II to III |
| --- | --- | --- |
| All six production types | 8 metal_plate, 5 scrap, 3 crystal | 16 metal_plate, 10 scrap, 8 crystal |
| Generator | 15 metal_plate, 10 scrap, 5 crystal | 30 metal_plate, 20 scrap, 12 crystal |
| Battery | 10 metal_plate, 6 crystal | 20 metal_plate, 12 crystal |
| Belt, per tile | 1 metal_plate | 2 metal_plate, 1 crystal |

Rules > Overrides accepts a kind, destination tier 2 or 3 and a replacement material array. Invalid item IDs, duplicate overrides and invalid amounts fail validation. A purchase uses Inventory.TryBuildExchange and takes the next step only. Demolition merges original construction refunds, paid upgrade refunds and any returned belt cargo in a single transaction. Full backpacks prevent removal. The chosen default upgrade refund is 50 percent rounded down per material per purchase. A one-plate payment therefore returns zero at this setting. Change Rules > Refund Percent before purchase. Each payment records both the amount paid and its refund so changing prices or percentages later cannot increase an old entitlement. Starter demolition restrictions remain in effect.

### Research

| Devices | Tier II prerequisite ID | Tier III ID | III RP | III seconds |
| --- | --- | --- | ---: | ---: |
| Furnace, assembler, armor press, refinery | industrial_engineering_2 | industrial_engineering_3 | 100 | 180 |
| Battery | energy_storage_2 | energy_storage_3 | 80 | 135 |
| Conveyor | logistics_2 | logistics_3 | 90 | 150 |
| Hydroponic station and food processor | hydroponics_2 | hydroponics_3 | 70 | 110 |
| Generator | advanced_energy | advanced_energy_3 | 120 | 210 |

Each III node requires the matching II completion. Advanced Energy retains both existing parents. The food processor shares the farming branch. Durations and that grouping are initial balancing choices. Edit prices and times in Assets/Resources/technologies.json. Preserve IDs and parent links for completed saves.

### Simulation and checkpoint behavior

- Existing production components run the same batches. Upgrading modifies the current unit with its existing controller, inventory, stats, queue rules, power priority, transform, ports and ID. Tier changes never clone a running machine. New builds hide inherited trim on scene template clones.
- The generator preview recalculates supply immediately without a second EU transfer. Battery capacity and rate change independently of the stored double and switch. A smaller custom capacity cannot truncate existing energy on purchase.
- The shared belt network tracks fractional progress by tile, snapshots occupancy before transfers and aggregates active PU. The existing cargo pool remains. The tier rails share sprites. There are no new per-tile Update methods.
- RefactorySaveV030 keeps its existing envelope and base checkpoint timing. Optional entries use stable machine keys, the main generator key, constructed generator IDs, battery IDs and the fixed refinery key. Belt tiers, payments and progress travel in tile records. The construction roster is rebuilt first. Validation binds rules to paid tiers and checks completed research. Application restores tiers before stored EU, cargo, buffers and running jobs. Existing research, production and automation records remain in use. Legacy saves default to Tier I and belt clocks inherit the old phase. Downgrading a new checkpoint to older code is unsupported.

### Files

New files with Unity metadata

- Assets/_Project/Scripts/Factory/{TierRules,MachineUpgrades}.cs
- Assets/Editor/RefactoryTierInstaller.cs
- Assets/_Project/Art/Textures/Tier_{Steel,Plasma,RailBlue,RailPurple,I,II,III,Upgrade}.png. Shared 40 px blue and purple trim for production, generator and battery sprites, 10 px rail details and 16 px badges and upgrade icon. Point filtered at 20 pixels per unit. Original operating state sprites remain underneath.
- Docs/DAY11_MACHINE_UPGRADES.md

Modified files

- Assets/Resources/technologies.json
- Assets/Editor/RefactoryAlphaCheckpoint.cs
- Assets/_Project/Scripts/Factory/{FactoryMachine,TimedRecipeStation,RefactoryRefineryV030,ProductionControl,BasicGenerator,BasicBattery,FactoryPowerManager,BaseConstruction,ConstructionPlacement,ConstructionMenu,ConveyorNetwork,ConveyorSystem,ConveyorView}.cs
- Assets/_Project/Scripts/UI/{HUD,FactoryAutomationPanel,RefactoryUILayout}.cs
- Assets/_Project/Scripts/Save/RefactorySaveV030.cs

### Actual verification and limits

- C drive free space was 55.41 GB before work and approximately 54 GB during testing. No scene, existing asset metadata, player save or project settings edits. No release build, new enemies, fuel or Day 12 features.
- Static file checks passed for 30 implementation files, their metadata and distinct GUIDs within the set, sprite dimensions and filtering, 13 technologies, unchanged original IDs, parents, costs and unlocks, and material IDs. Runtime and Editor source compilation with Unity Roslyn and project references both exited 0.
- Isolated .NET tests use real logic, extracted methods, Unity stubs and synthetic System.Text.Json state. Passed missing, duplicate and circular research checks, purchase gating, insufficient funds, busy denial, skipped and repeated steps, exact fees, override validation, speed, PU, generator state, 400 EU preserved at both upgrades, 80 mushrooms accepted and the 81st rejected, occupied tile upgrade, mixed transfer, full inventory, refund arithmetic, removal twice, preserved ID across simulated relocation, tier and cargo round-trip, legacy phase and synthetic v1–v3 migration.
- Simulated Editor ran the actual Day 11 installer three times with one component, all sprites and a retained custom test value. It uses mock scene objects and Undo. Real scene serialization and Undo remain unchecked.
- Existing isolated Day 2–9 suites, Day 9 and 10 installer tests, integrated food loop, storage and placement checks passed. The old Day 10 all-branches test initially exhausted its budget against 13 nodes. It passed unchanged with the original eight-node data. The expanded fixture passed with 1,500 test RP instead of 500 and 760 RP remaining. No game rewards were adjusted. No separate Day 1 executable was available.
- CPU-only final sample with 30 mixed-tier automatic machines, 500 tiles carrying 10 items, two generators, two batteries and 1,000 floor lookups per step took 239 ms for 2,000 steps. A separate closed ring of 500 mixed-tier belts retained all 167 items over 36,000 steps in 788 ms. The six-hour regression loop ran 86,400 steps with 80 segments and 1,517 deliveries in 880 ms. These timings exclude Unity rendering, physics and disk serialization. Local logs and fixtures are in Documents/Codex/2026-11-09/mam/work/day11.
- No live Day 11 Unity static validation or Play Mode test was executed. Check overlay alignment on each prefab, screen scaling, actual collision and relocation, demolition and refunds, power transitions and JsonUtility disk reload in Unity. Shared trim is aligned to a sprite renderer and may need adjustment on custom visual hierarchies.

### Manual Play Mode checklist

- [ ] Install twice, validate, undo, redo, save and reopen. Check custom costs and scene references.
- [ ] Open a disposable legacy checkpoint. Check original production timers, research and I tiers. Buy both levels on each target. Try a busy machine, missing tech, insufficient funds and a full bag.
- [ ] Verify H, U, L, N, V, P, F8, inventory and Esc at 1280 × 720 and 1920 × 1080. Check all status sprites and rotated machines.
- [ ] Move a loaded upgraded unit. Check ID, selection, lock, filters, limits, statistics and reachable ports. Empty it, dismantle and compare both refund types.
- [ ] Upgrade an occupied corner. Block downstream storage, pause, cut power, restore and count cargo. Check both battery switch states and 400 EU with the grid isolated.
- [ ] Save at base during production, reload twice and inspect batteries, extra generators, mixed belts, research, upgrade costs and active jobs.
