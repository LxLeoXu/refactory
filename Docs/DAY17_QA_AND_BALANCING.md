# Day 17 QA and Balancing

**PROVISIONAL RC1 - MANUAL TESTING REQUIRED**

Unity 6000.3.26f1 is installed. C: had 39.8 GiB free before testing. The initial Git working tree contained 612 status entries. Scene files and existing player saves were left untouched. The project had a UnityLockfile, so testing did not open the original project in a competing Editor. Hardware detected by Windows was Intel64 family 6 model 186. No GPU or frame-rate measurement was collected.

## Executed

| Check | Result | Environment |
| --- | --- | --- |
| Runtime and Editor compilation, including Day 17 menu | Both returned 0 | Roslyn against Unity assemblies |
| Both biome layout suites, seeds 1–1000 Industrial Ruins and 1001–2000 Crystal Infestation | 2,000 layouts, 27,000 rooms, 2,948 mazes, 75,114 synthetic spawn candidates | Isolated .NET, simulated scene and spawn checks |
| Enemy, boss, research, construction, energy and transport | Passed the joint regression fixture, including 500 mixed-tier belts, 30 automatic machines, and 60 simulated enemy actors | Isolated .NET, earlier code snapshots and test doubles |
| Dungeon loot to farm, food processor, storage and consumption | Passed synthetic loop | Isolated .NET |
| Factory endurance | 6 simulated hours, 86,400 steps, 80 segments and 1,517 deliveries | Isolated .NET, accelerated |
| Day 16 checkpoints | 100 cycles, synthetic layouts 1–3, checksum, corrupt data, short write, injected disk-full, file locks and newest valid recovery candidate passed | Isolated .NET, disposable fixtures |
| Asset data IDs and quantities | 25 items and 12 recipes, recipe references and amounts valid | Static JSON scan |
| Day 16 Unity checks reported by project owner | Successful per user, exact cases unspecified | User-reported |

The saved fixture was 557,175 bytes. Mean encode 7.477 ms, commit 68.374 ms, decode 10.273 ms and validation 2.612 ms. Mean network and research restore with recapture was 0.285 ms. The full save cycle allocated approximately 27.3 MB in the harness, including test comparisons. The 2,000 layout fixture took 2.35 s with the current layout and maze generators, and the 6-hour factory simulation took about 1.38 s. These results are isolated wall-clock measurements. CPU/GPU frame time, Unity GC and memory growth remain unmeasured.

Day 16 retains the refactory_v030 checkpoint filenames, preflight validation, versioned migration, backups and base-only saves. The development tests used synthetic legacy checkpoints. Original player files were not loaded or written.

## Unity checks still required

1. Open LevelScene in Edit Mode. Run Tools > REFACTORY > Day 17 > Run Release Readiness Checks. Review master errors, warnings and read-only save diagnostics.
2. With a disposable profile, complete one successful and one failed expedition. Verify movement, collisions, UI input, dash invulnerability and expiry, armor, food, starvation, death and respawn.
3. Craft gear, build and automate the hydroponics-to-processor line, connect refinery, furnace, press and assembler, saturate storage, interrupt power and verify battery balance and item counts. Confirm the factory advances during expeditions and stops while paused.
4. Expand and test entrance clearance, doors, relocation and refunds. Research and upgrade tiers II and III. Confirm camera bounds.
5. Play both biomes through their boss fights. Record seeds for door, spawn or route failures. Check warnings, dodge windows, rewards and return portals.
6. Load disposable copies of older checkpoints. Verify F5, autosave, reload and explicit backup recovery with all factory, research and boss records intact. Observe HUD and settings.
7. Test 1280×720, 1366×768, 1920×1080 and 2560×1440. Inspect each panel for overlap and input capture. Listen for audio overlap and inspect animations and accessibility settings.
8. Profile starting base, 30 machines/500 belts, expanded base with 60 enemies and Overmind while the factory runs. Record CPU, GPU, physics, audio, memory, GC and checkpoint stalls. Run a one-hour interactive stability pass.

No Unity Edit Mode test suite, Play Mode, visual review, Unity profiling or full live gameplay loop executed during this pass. Gameplay tuning and fixes await confirmed evidence. Current findings and open verification are tracked in V040_BUG_TRACKER.md.

## Files

- Assets/Editor/RefactoryAlphaCheckpoint.cs
- Docs/DAY17_QA_AND_BALANCING.md
- Docs/V040_BALANCING.md
- Docs/V040_BUG_TRACKER.md

## Static reference findings

Scanned 69 serialized YAML assets against project and installed package metadata. No duplicate local GUIDs or explicit zero script references appeared. Found 17 unresolved external GUIDs in the renderer settings, legacy scenes and three prefabs. The tracker records affected paths and verification steps. Effective scene overrides and renderer impact require Unity validation. The prefab findings stay open for RC1 review.

## 17 December follow-up

Repaired seven stale GUIDs across three prefabs. Dungeon now references the original runner, Slime, tank and Game Jam loot chest by their existing object IDs. LevelScene retains its existing loot chest override. Slime now points to the existing iron pickup. Tank2 uses the intact tank sprite sheet and its four directional slices. No changes to scene YAML or asset metadata.

A disposable project copy used a separate company and product name. Unity 6000.3.26f1 started in batch mode but shut down before running the probe. The log shows licensing IPC refused and a named pipe already in use. Neither biome nor boss was verified in Play Mode during this attempt. Remaining static findings are in the disabled test scene, recovery copies and renderer debug settings. RC1 remains provisional.

## 17 December Play Mode pass

The biome probe completed in Play Mode in the disposable copy (batch mode, Unity 6000.3.26f1, separate company and product name, exit code 0). Licensing connected normally in these runs.

| Biome | Seed | Rooms | Boss | Result |
| --- | --- | --- | --- | --- |
| industrial_ruins | 1526691902 | 10 | Boss_ForgeHeart(Clone) | Generated, boss spawned, arena cleared after defeat, FinishRun returned to base |
| crystal_infestation | 708933863 | 14 | The Crystal Overmind | Generated at difficulty 5, boss spawned, arena cleared after defeat |

The probe defeats bosses with direct damage. It calls FinishRun from code after the first biome and stops after the second boss.

Oversized industrial enemies: the cause was the order of calls in Enemy.Configure. The Slime template is Sliced at 1x1 with a 0.16 unit sprite. Switching it to Simple makes Unity multiply the transform scale by 6.25, and this happened after the final scale was set. The earlier size cap ran before the switch and was overwritten. The draw mode now changes first. Measured in Play Mode after the fix:

| Enemy | Scale | Sprite (units) | Hitbox (units) |
| --- | --- | --- | --- |
| Corrupted Worker | 1.00 | 1.20 | 0.67 |
| Security Drone | 1.00 | 1.20 | 0.67 |
| Scrap Crawler | 0.80 | 0.96 | 0.54 |
| Industrial Guardian | 1.00 | 1.20 | 0.67 |
| Crystal Mutant | 1.07 | 1.28 | 0.72 |
| Corrupted Overseer | 1.00 | 1.20 | 0.67 |

The 9-slice message, "Missing boss, biome, inventory or research dependency" and the ImpactPixel exception did not appear in the passing run. A batch run does not draw the Game view, so absence of the 9-slice message there is weak evidence. In the owner's Editor log it appeared once, before the background was split into chunks.

Errors seen: MissingReferenceException in ConveyorView.HidePreview when leaving Play Mode (QA-017-05), an FMOD "Error loading file" for Base_Factory in the batch run, and an ArgumentOutOfRangeException inside Unity Search at Editor startup. Earlier attempts failed on a full disk and on probe faults: it called StartRun, which only reopens the biome menu, and Error Pause froze Play Mode.

Still unverified: visual check of enemy sizes, HP bars and background in the Game view, attack readability and dodging, the physical return portal, return from Crystal Infestation, and whether the FMOD error occurs in normal play. RC1 remains provisional.

Files changed in this pass: Assets/_Project/Scripts/Enemies/EnemyIndustrial.cs and the two Day 17 documents. Only in the test copy: Assets/Editor/BiomeProbe.cs, Assets/Editor/EnemySizeProbe.cs, and LevelScene.unity synced from the main project.
