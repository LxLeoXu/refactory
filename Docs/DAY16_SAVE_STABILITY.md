# REFACTORY v0.4.0 • Day 16 — Save stability

16 December 2026. Free disk space before work was 47.45 GiB. No release build, new gameplay, scene installation, real player save writes or player preference changes during development. The reported 111 static passes precede this work.

## Format and migration

RefactorySaveV030 still owns the single base checkpoint. Application.persistentDataPath holds refactory_v030_editor.json in Editor and refactory_v030.json in the player. The existing JSON envelope contains the payload string and its SHA-256 digest. The digest checks accidental damage. It does not authenticate the author.

| Existing layout | In-memory upgrade |
| --- | --- |
| 1 (v0.3 and early checkpoints) | Add missing installed hydroponics and processor starters idle, with no free products. |
| 2 | Preserve farming and add a missing processor starter idle. |
| 3 | Respect the hydroponics flag, processor, optional Day 5–15 records and installed definitions. |
| Legacy revision 0 (field absent) | Split oversized inventory stacks without changing totals. Interpret an old paid batch exactly once. Retain aggregated chest quantities and let older overfilled buffers drain. |
| Day 16 revision 1 | Same layout numbering, stricter automation and history checks, additive prototype unlock mask. |

The migration runs on a detached copy. A valid load alone does not force rewriting an old file. A subsequent changed checkpoint backs up the old bytes. A future layout or revision stops loading. Unknown item, recipe, technology or building IDs, missing required scene dependencies and inconsistent records stop that candidate. An old build cannot supply history it never recorded. Missing construction uses the original base, no conveyors means an empty network, absent tiers use base values, absent automation uses starter defaults and missing batteries start empty. Missing research starts with previous expedition successes accounted for to prevent retroactive credits. Missing boss history defaults to no recorded wins. There is no inference of prior boss victories from generic dungeon runs.

## What persists

- Inventory stacks, pending rewards, chest contents, equipped permanent weapon, permanent upgrades and corresponding maximum health, armor, movement, damage and hunger drain. Prototype unlocks merge with existing profile preferences after successful restoration. Audio levels, display, shake and reduced-effects preferences remain separate from gameplay data.
- Dungeon run count, difficulty and wins/losses, research points, credited runs, technology IDs, active laboratory project and timer, Overmind victories and first reward flags. Biomes follow existing dungeon progression. Active rooms, enemies, temporary weapons and dash state are transient. Base respawn restores health and hunger. No mid-dungeon save.
- Original and built machines, moved starters, stable keys, grid coordinates, turns, zones, floors, walls, doors, storage, construction refunds, tier receipts, generator states and battery IDs, energy and switches. Furnace, assembler, press, hydroponics, processor and refinery retain their existing recipe, queue or paid batch, output, timers, automation, locks, limits, filters, priorities and statistics where supported. Conveyor tiles include direction, corner, tier, connections, local progress, cargo and input buffers.

## Safety and fixes

Previously construction could change the live scene before full validation. CheckpointDraft now projects IDs, definitions, footprint bounds, ports, lab, tiers and capacities first. Validation also checks stack bounds, aggregate overflow, duplicate IDs, finite numeric values, research, boss flags, recipes and batch consistency. A synchronous load captures a rollback snapshot, suspends simulation, restores construction before tiers, inventories, production, energy, conveyors and research, refreshes registrations, previews power without advancing energy and validates a fresh capture. On failure it attempts to restore the prior snapshot and blocks saving. HUD notification follows success. A broken scene or an exception during rollback still requires reopening the scene.

CheckpointFiles replaces a shared temporary file and single backup with an exclusive writer lock and checks for external primary changes. It writes a unique sibling temporary file, flushes it to disk, reads it back, compares the text, verifies checksum and validates the data before File.Replace or first creation via File.Move. Up to 16 MiB per checkpoint. Default rotation retains three generated backups (Inspector range 1–12). Cleanup validates older generated files before removal. Legacy .bak and .tmp files, interrupted writes, damaged originals and unrecognized names are retained. Cleanup failures can leave extra files. Repeated disk errors can accumulate temporary files.

A missing or invalid primary with alternatives opens a paused recovery prompt. Candidates are checked newest first by modification time. Ctrl + F10 confirms the displayed valid candidate after another identity check. A replaced damaged primary is preserved as .damaged.*. Esc returns to MainMenu. Unsupported future primary versions stop without automatic recovery. If no compatible candidate exists after a load error, saving stays disabled. A genuinely empty profile starts a new base. Restore can only recover progress present in the chosen file.

F5 requests a base save with gameplay panels closed. The HUD and pause menu show status and last success. Inventory changes, construction, upgrades, research, power switches, conveyor edits and automation mark the base dirty. Defaults are 0.8 s debounce, 2 s minimum autosave spacing and 20 s periodic capture for continuing simulation. Unchanged payloads skip writes. Departure, return, pause and exit have base-only boundary checks. Failed writes retain pending changes for retry with a cooldown. No teardown snapshot of partially destroyed objects.

## Actual verification

- Static inspection of scene wiring, startup, persistence, settings and input. F8 already opens statistics, so recovery uses Ctrl + F10. Unity 6000.3.26f1 command-line Roslyn compilation against Unity assemblies returned 0 for runtime and Editor scripts.
- 27 available earlier isolated .NET harnesses returned 0. These include Day 2–15 tests, legacy, editor simulations, joint and alpha fixtures. Some use earlier snapshots or test doubles. Coverage includes food, crafting, farming, processing, power, batteries, conveyors, automation, construction, research, upgrades, dungeon, enemy, boss and settings logic. No standalone Day 1 suite. These results do not verify Unity integration.
- Day 16 isolated .NET fixture used extracted production validation, migration, file transport, network and research code, project resources, mocked scene objects and System.Text.Json in place of JsonUtility. 100/100 consecutive cycles matched the complete serialized payload and disk text after network and research restore and recapture. No differences in compared resource, cargo or energy fields. Other systems were compared as records, without executing the complete Unity Apply path.
- Fixture included 1,000 foundation tiles, 500 stationary occupied mixed-tier belts, 30 production machines including 28 active jobs, relocated starter, two extra generators, four partially charged batteries, construction and upgrade receipts, 500 full inventory stacks, bulk storage and a full chest stack, active research and claimed boss reward. Blocked movement logic also has earlier conveyor regression coverage.
- Synthetic layouts 1/2/3 preserved legacy stack totals. Rejected future versions, unknown items and technology, invalid stacks, duplicate machine keys, bad grid coordinates, invalid receipts, energy, cargo, buffers, NaN, infinity and inconsistent reward flags. Disposable file tests covered malformed data, short write, wrong checksum, missing files, legacy interrupted temporary file, injected disk-full IOException, exclusive file and writer locks, changed primary, three backups, newest valid selection and damaged-original retention. No disk was actually filled.

### Isolated performance

Final fixture size 557,180 bytes. Averages across 100 cycles unless specified. Timings are local .NET results with filesystem overhead and are not Unity frame timings.

| Operation | Mean ms |
| --- | ---: |
| Encode with envelope | 6.514 |
| Commit including flush, reread, validation and backup rotation | 63.412 |
| Deserialize envelope and payload | 10.816 |
| Schema, migration and validation | 2.407 |
| Network and research restore plus recapture only | 0.242 |
| File.Replace with backup alone, 20 separate trials | 30.812 |

Approx. 28,504,735 managed bytes allocated per complete test cycle on the test thread, including test comparisons and repeated encoding. Backup time is a separate measurement and should not be added to commit time. Synchronous I/O may stall a frame. Full Unity restoration, GC, JsonUtility behavior and actual frame cost remain unmeasured.

## Manual Unity checklist

1. Allow script import. Open LevelScene alone in Edit Mode. No installer needed. Run Tools > REFACTORY > Day 16 > Validate Save System for read-only inspection of the Editor primary and alternatives. Run Tools > REFACTORY > v0.4.0 > Validate All Systems for scene and policy checks. Inspect Console details.
2. Use a disposable OS profile with copies of representative v0.3 and Day 1–15 checkpoints. Keep the originals separate. Confirm each load, save a change with F5, reopen and compare inventory, upgrades, equipment, settings, research and once-only rewards.
3. Move a starter, construct and upgrade machines and storage, connect a blocked belt, queue refinery jobs and start research. Pause and reload. Compare IDs, positions, receipts, stack totals, jobs, filters, timers, energy, laboratory and cargo before advancing time. Confirm no duplicate starters.
4. Check autosave under continuous production, pause, transition to dungeon, F5 rejection there, return and quit. Confirm health and hunger reset, difficulty, biome progression and boss rewards. Check F8 and recovery shortcuts and HUD at multiple resolutions.
5. On disposable copies only, truncate a primary, decline recovery, then reopen and confirm with Ctrl + F10. Verify archived bytes and backup order. Test missing backups, future version, changed file and unwritable folder. Confirm no unintended new game or writes.
6. Profile a large factory in Unity during load, F5 and autosave. Confirm rollback on a simulated registration error in an isolated scene.

Unity Editor menu execution, real historical player files, full scene restoration, Play Mode, builds and Unity profiling were not tested.

## Project files

New scripts include CheckpointDraft, CheckpointFiles, SaveIO and SaveDiagnostics with new .meta files. Existing GUIDs and scene assets were preserved.



- Assets/Editor/RefactoryAlphaCheckpoint.cs
- Assets/Editor/SaveDiagnostics.cs
- Assets/_Project/Scripts/Factory/BaseConstruction.cs
- Assets/_Project/Scripts/Factory/BasicBattery.cs
- Assets/_Project/Scripts/Factory/BasicGenerator.cs
- Assets/_Project/Scripts/Factory/ConstructionPlacement.cs
- Assets/_Project/Scripts/Factory/ConveyorSystem.cs
- Assets/_Project/Scripts/Factory/MachineUpgrades.cs
- Assets/_Project/Scripts/Factory/ResearchManager.cs
- Assets/_Project/Scripts/Factory/ResearchPanel.cs
- Assets/_Project/Scripts/Save/CheckpointDraft.cs
- Assets/_Project/Scripts/Save/CheckpointFiles.cs
- Assets/_Project/Scripts/Save/RefactorySaveV030.cs
- Assets/_Project/Scripts/Save/SaveIO.cs
- Assets/_Project/Scripts/UI/FactoryAutomationPanel.cs
- Assets/_Project/Scripts/UI/RefactoryPauseMenuV2.cs
- Docs/DAY16_SAVE_STABILITY.md
