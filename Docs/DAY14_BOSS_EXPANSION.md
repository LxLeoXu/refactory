# Day 14 · The Crystal Overmind
REFACTORY v0.4.0 · Industrial Survival · Unity 6.3 LTS

## Install and verify

1. Allow Unity to finish importing the new scripts and sprites. Open only Assets/Scenes/LevelScene.unity in Edit Mode.
2. With Days 1–13 installed, choose **Tools → REFACTORY → Day 14 → Install Boss Expansion**. For a base missing dependencies, use **Tools → REFACTORY → v0.4.0 → Install All Systems**. The Day 14 step uses an Undo group, reuses the dungeon object, fills missing references and checks the configuration before committing.
3. Run **Tools → REFACTORY → v0.4.0 → Validate All Systems**. Review the Console and save LevelScene with Ctrl+S after success. No scene was saved as part of this delivery.
4. Tune BossExpansion on Dungeon. The five optional audio slots cover entry, shift, energy, defeat and collection. They start empty. Camera shake requires the existing combat feedback setting and is capped by its configured magnitude.

## Encounter

The selector uses the active biome and current expedition difficulty. Only crystal_infestation at difficulty 3 or higher selects crystal_overmind. Industrial Ruins and lower levels retain the installed boss prefab and its original selection. Unlocks stay unchanged.

The encounter extends GJForgeHeartBoss with the same health field, hit handling and engagement checks. The room locks on entry and clears after the core disappears. A minimum 22 × 16 room uses the generator's shared row and column dimensions. Its only new solid obstacle is the immobile center with radius 1.42. Corner pylons and lab equipment are decorative. The cache and portal sit 2.4 units north and 3 south of center.

Defaults are 1,200 HP, 6% extra base HP and 3.5% extra base pattern damage per difficulty above the minimum. The intro lasts 1.8 s. The Inspector exposes thresholds, timing, damage, counts, zone radius, lane width, growth, points and reward ranges.

| Phase | HP | Warning / active / recovery (s) | Rays / zones / drones | Base damage |
|---|---|---|---|---|
| Dormant Core | Above 70% | 1.35 / 0.48 / 1.60 | 3 / 1 / 0 | 10 |
| Crystal Awakening | 70% through above 35% | 1.18 / 0.72 / 1.35 | 4 / 3 / 1 | 13 |
| Overload | 35% to defeat | 1.00 / 0.90 / 1.15 | 5 / 4 / 2 | 16 |

Gold marks lock before activation. Spokes and temporary zones alternate, with a separate seven-second drone window in later phases. Drone spawns near the player are skipped. Support uses Day 12 navigation and behavior, drops no loot and disappears with its effects on interruption. Each core pattern can register at most one hit through PlayerStats.TakeDamage. Dash protection remains there. Shifts cancel hazards and last 1.6 s. Crossing two thresholds at once queues the next shift after recovery. The panel uses the shared modal UI and includes HP, threshold ticks, phase, status and countdown.

## Rewards and checkpoints

Each defeat awards 40 RP through the existing research tree, in addition to the standard expedition reward on successful return. The first automatic RP grant marks first completion claimed. No separate first-win bonus was specified. The per-room cache combines the original boss chest roll including its guaranteed upgrade with 1 unstable_core, 3–5 charged_crystal, 1–2 ancient_circuit and 8–15 crystal_shard. Ordinary chest rolls may add more items.

Press E at the cache. Only accepted quantities leave it. Returning moves any remainder to the existing pending rewards list, with K to retry at base. A guarded single roll and per-item balances prevent rerolling on retries. The optional checkpoint block stores the stable ID, defeat flag, Overmind win count and first claim. Older payloads without the flag initialize empty history. Existing successful expedition totals remain separate. Only base checkpoints persist progress. Leaving the game before returning can lose the current run.

## Files

Under Assets/_Project/Scripts, new files are Enemies/BossExpansion.cs, Enemies/OvermindEncounter.cs and Enemies/OvermindRules.cs. Existing files changed are

- Enemies/GJForgeHeartBoss.cs and Enemies/RefactoryEnemyLootArtV030.cs
- Dungeon/DungeonGenerator.cs, Dungeon/Room.cs, Dungeon/DungeonRoomExtras.cs, Dungeon/LootChest.cs and Dungeon/RefactoryDungeonRewardsV030.cs
- Core/RunManager.cs and RefactoryDungeonReturnPortal.cs
- Factory/ResearchManager.cs and Factory/ResearchTree.cs
- Save/RefactorySaveV030.cs

Under Assets/Editor, RefactoryBossInstaller.cs is new and RefactoryAlphaCheckpoint.cs changed. New scripts and textures have new meta files. Existing GUIDs were retained.

Assets/Resources/RefactorySpriteCatalog.asset gained 19 Overmind entries. Assets/_Project/Art/Textures/Overmind_*.png uses point sampling and 20 pixels per unit. The seven 96 × 96 states are Dormant, Active, Shift, Overload, Hit, Down and Offline. Additional sprites are Module, Pylon, Lane, LiveLane, Zone, Field, Portrait, Cache, Empty, I, II and III. This document is Docs/DAY14_BOSS_EXPANSION.md.

## Actual checks and performance

- About 52 GB free on C before asset generation. No player saves, release builds or unrelated scene edits were involved.
- Unity Roslyn command-line compilation against local 6000.3.26f1 assemblies succeeded for runtime and Editor. This checks source compilation outside the running Editor.
- File checks passed for all 19 catalog GUID links, preserved prior entries, sprite sizes and import settings. Static source checks traced room lock and clear, HUD cleanup, dash, death and return, guaranteed loot and save wiring. A simplified 0.25-unit grid with a 0.5-unit body radius reached all 3,896 sampled walkable points in the minimum arena, including the four approach lanes. This excludes real physics and moving units.
- Isolated .NET tests passed for selection, HP scaling, both thresholds including a single large hit, warning and recovery ordering, all patterns, defeat, min and max drops, full and partial transfers, reentry and duplicate claims, two wins and 80 RP. Synthetic JSON history round-trip, missing history and wrong ID checks passed. The mock Editor ran the actual installer three times and retained one component and custom tuning. Mock checks do not exercise real Undo or prefab overrides.
- All 22 available earlier .NET projects exited successfully. Coverage includes Day 2–8 suites, Day 9–13 logic and installer harnesses, legacy migration, alpha loop, storage and bay checks, and Day 12–13 joint simulations. Day 1 is covered indirectly. Earlier harnesses include snapshots and stubs. The Day 14 joint harness also passed synthetic v1–v3 migration and legacy batch checks.
- In the last isolated run, 2,000 simulation steps with 30 automatic machines, 500 tiles, 60 actor brains and 1,000 floor lookups per step took 150 ms for Industrial Ruins and 140 ms for Crystal Infestation with the new phase timer. A separate 500-tile mixed-tier ring conserved 167 items over 36,000 steps in 792 ms. These are single CPU measurements without Unity rendering, physics or scene loading. They do not predict frame rates.

## Pending live checks

Neither the live Day 14 Unity validator nor Play Mode was run. Use a disposable test profile for checkpoint testing.

- Install twice, check Undo and retained tuning, validate, save and reopen the scene.
- Verify Industrial Ruins, the difficulty gate, all connected entrances, camera limits, hit registration, warning visibility, safe routes, dash, pause and shifts under sustained damage.
- Check the panel at 1280 × 720 and 1920 × 1080 with modal screens. Check death during support, return to expanded base, HUD removal, room unlock and portal after victory.
- Fill inventory, claim partially, retry E, leave a balance, claim via K and reload. Confirm the upgrade, RP and history exactly once per win. Test a disposable older base checkpoint with Unity JsonUtility.
- Observe power, battery charge, belts, construction, automation, tiers and research during the encounter and after return. Profile the scene and tune timing as needed. Audio playback requires assigned clips.

