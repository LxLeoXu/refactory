# REFACTORY v0.4.0-alpha.1 · Industrial Survival

15 December 2026 · Unity 6000.3.26f1 · Integration checkpoint for Days 1–8

## Status

Runtime and Editor C# compilation passed. Isolated .NET tests passed. Unity Edit Mode installation and Play Mode gameplay remain unverified. No release build, new gameplay, save format change or Day 9 work. The original LevelScene was left untouched.

## Installation

1. Open Assets/Scenes/LevelScene.unity alone in Edit Mode. Exit Prefab Mode and let Unity finish compiling.
2. Run Tools > REFACTORY > v0.4.0 > Install All Systems. The command checks the base and checkpoint, then calls the existing Hydroponics, Food Processor, Power, Energy Storage, Conveyor and Automation installers in that order. Installation groups changes under Undo, checks the resulting roster and attempts rollback on failure. Review the final report before saving, even if an individual installer prints a success message.
3. Run Tools > REFACTORY > v0.4.0 > Validate All Systems. Inspect the Console summary and expand the detail. Errors identify broken requirements. Warnings include intentional automation opt-outs or a zero-output generator. These are static scene and catalog checks only.
4. Repeat installation, compare the hierarchy and station settings, then save the scene manually after review. Undo before saving to revert an unwanted installation. Do not remove or rename legacy checkpoint machines.

## Audit and fixes

- The saved scene references four original FactoryMachine components, the refinery, storage, upgrades, player, dungeon, HUD and checkpoint. The six optional Day 3–8 installation stages are absent in the on-disk scene. Unsaved Editor changes were not inspected. The legacy PauseMenu GameObject is inactive and V2 is active. The old CraftingUI component is disabled. PlayerItemUse is supplied by the player prefab.
- Static scan of LevelScene resolved non-builtin GUIDs against Assets and Library/PackageCache. This does not verify local file IDs or imported sprite subassets. The 34 expected Day 3–8 PNGs were present. Checked 20 item IDs and 12 crafting recipes for uniqueness and ingredient/result IDs and amounts. Station catalogs and sprite references are also checked in the Editor tool.
- Fixed the Day 8 installer overriding allowAutomation on existing timed stations. New stations already default to enabled. Existing choices are preserved.
- Fixed overlapping notifications at logical y=88–186 and production panels starting at y=110 or 150. Up to three notices now occupy a lower central band. The logical HUD canvas is at least 1280 × 800. Visual readability at physical resolutions still needs inspection.
- Crafting previously did not register as a modal. It now participates in existing input arbitration, retains the optional movement setting and closes on Esc. The pause scripts yield Esc to crafting, storage and NPC panels before ordinary Update closes them. Conveyor and automation input handlers already run earlier and retain their exit-frame guards. Construction hides inventory and blocks player and factory firing through HandlesInput and CanDraw.
- Execution order review found generator at -600, grid at -500, belts at -400, automation at -300 and checkpoint at +10000. Grid and belts register from the serialized roster in Awake. Station selection happens in Start before checkpoint restore. Production rejects nonpositive delta time. Belts and energy allocation stop during pause. Checkpoint capture uses unscaled time at base and can still run while paused.
- Performance review found centralized belt simulation, pooled cargo renderers and cached recipe costs. Remaining costs include tile traversal, sorting power connections each allocation, IMGUI string creation and full snapshot serialization at base every configured interval (default two seconds). Unchanged JSON skips disk writes. Player lookup retries when missing. No Unity Profiler timings or GC claims.

## Actual tests

- Compiled all project runtime and Editor C# sources with Unity 6000.3.26f1 Roslyn and project references in separate local assemblies. Both exited 0. No player build.
- Ran the existing Day 2, 6, 7 and 8 .NET harnesses using synthetic state, Unity stubs and extracted logic. Covered five foods, dead/no-benefit cases, hunger, 500 loot outcomes, inventory stacks, production, partial collection, power priority, multiple batteries, shortage recovery, shutdown, pause, filters, locks, limits, full storage, backpressure, material balances and synthetic v1–v3 migration. Harnesses include snapshots of earlier code. They do not execute the live scene.
- Additional isolated test joined deterministic normal chest loot and hunger to a storage → hydroponics → processor → storage line using current network and production control sources. A single mushroom yielded three, two became one energy bar and one remained in the processor inbox. A synthetic checkpoint was restored during growth. A zero-time step preserved progress. Withdrawal and consumption increased hunger, then a simulated next expedition decreased it. Dungeon navigation and actual input were not simulated.
- Six simulated hours, 86,400 steps, 80 belt tiles, 1,517 deliveries and three concurrent lines completed in 2.02–2.09 seconds in the isolated runs. Separate 500-tile test with 700 items and 2,000 steps took 128 ms. CPU-only results exclude Unity rendering, physics and frame scheduling.
- An isolated Unity batch Editor run on a project copy could not complete licensing. The licensing channel timed out and Unity reported missing com.unity.editor.headless. Stopped the test attempt. Repeated installation, actual Undo, Editor serialization and Play Mode were not verified. No existing player saves used.

## Disk audit

C: initially had 132.56 GB free after the previous low-space stop. Later readings fell to about 67 GB. Size samples are logical file totals. They are not estimates of guaranteed reclaimable space.

| Location | Observed size |
| --- | ---: |
| Project Library | 2,894.7 MiB |
| Project Library/Search largest index | 217 MiB |
| Project Temp and Logs | <0.1 and 1.1 MiB |
| %USERPROFILE%/AppData/Local/Temp | 7,886.7 MiB |
| Temp/vscode-stable-user-x64 installer | 248 MiB |
| %USERPROFILE%/AppData/Local/Unity/cache | 357.5 MiB |
| Documents/Codex/2026-11-09/mam/work and outputs before this check | 16 and 21.1 MiB |
| work/alpha including isolated Unity project and package cache | 1.56 GB |
| C:/Program Files/SilverPalaceLauncherGlobal/Silver Palace/Downloading | 4.44 GB during sampling |
| C:/Program Files/Neverness To Everness/NTEGlobal/UserData/Patcher/PatcherSDK/tmp | 50.59 GB |

No standalone release output was found in the project root. The pagefile grew from 7.59 to 14.15 GB. The largest contributor observed was the Neverness To Everness patcher. It created 54 files totalling 50.59 GB after 07:00, with large writes between 07:14 and 07:26. Together the game downloads, pagefile growth and test copy account for most of the observed change, subject to allocation differences. Do not remove Git history, active installer data, project settings or saves. No cleanup was performed.

## Manual Unity checklist

Use an isolated test project with a distinct persistent data location for gameplay checks.

- [ ] Install twice, validate after each pass and verify no duplicate objects. Compare recipe selections, power priorities, battery IDs and automation opt-outs. Verify Undo, redo, save and reopen. Test missing dependencies and occupied station bays on a copy.
- [ ] Run a dungeon, loot mushrooms, return and deposit. Route storage to hydroponics, then to the processor and back to storage. Set mushroom growth and energy bars to Automatic. Verify physical port alignment and inventory changes. Eat via right-click and enter the next dungeon.
- [ ] Compare base and dungeon hunger. Try food at full stats and while dead. Confirm a successful use removes one item.
- [ ] Charge a battery, disable the generator and observe discharge, priority and resumed progress. Fill storage and block a belt. Count stock, cargo, buffers and in-flight production before and after unblocking.
- [ ] Test V, R, T, both mouse buttons, Tab, C, P, F8 and Esc. Verify no shots during placement, no double pause and no overlapping crafting/automation panels. Check 1280×720, 1920×1080, 2560×1440 and ultrawide.
- [ ] Pause during processing, compare timer, charge and belt position, then resume. Save at base during production, reload and verify output exactly once. Repeat with synthetic older checkpoint copies. Profile 500 belts, UI allocations and base autosave spikes.

## Project files

New files are Assets/Editor/RefactoryAlphaCheckpoint.cs, its new .meta and Docs/V040_ALPHA1_VALIDATION.md.

Modified files under Assets/Editor are RefactoryHydroponicsInstaller.cs, RefactoryStorageInstaller.cs and RefactoryAutomationInstaller.cs. Under Assets/_Project/Scripts/UI they are HUD.cs, RefactoryCraftingUIV030.cs, RefactoryUILayout.cs, PauseMenu.cs and RefactoryPauseMenuV2.cs. Existing meta files were preserved. Local test scripts, logs, copied sources and compiler outputs are outside the project under Documents/Codex/2026-11-09/mam/work/alpha.


## Storage validation correction · 15 December

The live Editor log showed one preflight error followed by ten additional missing-system checks. The installer had stopped before making changes. LevelScene deliberately disables BaseStorageChest input and routes the active RefactoryStorageV030 panel and the checkpoint to the same chest (fileID 1598065066).

Updated Assets/Editor/RefactoryAlphaCheckpoint.cs to check the data component separately from its active input handler and show errors first. Updated Assets/_Project/Scripts/RefactoryStorageV030.cs and Assets/_Project/Scripts/UI/RefactoryUILayout.cs so the active wrapper owns the storage modal and handles Esc. No scene edits or data migration. Both assemblies recompiled successfully. An isolated .NET harness ran the extracted storage check with stubbed components and passed ten cases including inactive, missing, duplicate and mismatched configurations. Re-run Install All Systems before Validate All Systems in Unity. Actual Editor installation and Play Mode still need verification.

## Power placement correction · 15 December

Live Unity logs confirmed preflight passed and the installation rolled back at Day 5. All three generator PNGs exist with single-sprite metadata. The previous east probe overlaps the iron trigger by approximately 0.01 units in the saved layout. The west probe fails machine/storage separation and the south probe is occupied by the processor.

Updated Assets/Editor/RefactoryPowerInstaller.cs and Assets/Editor/RefactoryStorageInstaller.cs. Generator placement now checks a compatible battery bay up front and reports missing sprite imports separately. The battery may use a second slot along the same wall. Existing machines, triggers, scene, settings and GUIDs were left in place.

Runtime and Editor Roslyn compilation exited 0. An isolated .NET harness with six machines, simplified collider boxes and mock Unity APIs reproduced the blocked east probe, rejected a completely blocked layout and ran installation three times with one generator, battery and manager. Simulated local coordinates were (7.82, -2.35) and (7.82, -6.10). Actual Unity physics, Undo and the complete installer still require a live rerun. Validate after installation succeeds and save LevelScene only after reviewing the result.
