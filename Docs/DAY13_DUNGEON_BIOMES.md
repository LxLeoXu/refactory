# REFACTORY v0.4.0 · Industrial Survival
## Day 13 · Dungeon biomes

Unity 6000.3.26f1 · Source and isolated validation complete. Live Unity installation and gameplay verification pending.

### Installation and controls

1. Preserve current edits. Open LevelScene alone in Edit Mode outside Prefab Mode. Let the new scripts, texture metadata and catalog import.
2. With Day 12 installed use **Tools > REFACTORY > Day 13 > Install Dungeon Biomes**. For a scene missing earlier dependencies run **Tools > REFACTORY > v0.4.0 > Install All Systems**. The master runs this step after Enemy Expansion.
3. Run **Tools > REFACTORY > v0.4.0 > Validate All Systems**. Check the Console and the single DungeonBiomes component on DungeonGenerator. Verify its existing RunManager and EnemyExpansion links. Confirm the results and save LevelScene manually with Ctrl+S. The installer uses Undo, retains custom references and does not replace the scene.
4. Use E near the gate or the existing expedition button. The selection panel displays the next difficulty, a description, resources, recommended level and availability. Choose an available destination or cancel with Esc. Departure and the existing checkpoint event occur only after a valid selection. In the crystal biome walk onto a deposit to collect it. Use E on a cleared room's research container.
5. The optional Industrial Loop and Crystal Loop fields accept audio clips. No clips are assigned automatically.

### Biomes and rooms

Assets/Resources/dungeonBiomes.json holds the ordered profiles, stable IDs, level gates, tile and decoration keys, room styling, environmental timing, roster weights, loot tables, colors and particles. Keep the first profile available at difficulty 1. Its empty room list inherits the original generation rules.

- **Industrial Ruins** uses industrial_ruins, recommended difficulty 1. Original layout, art, room contents, roster and rewards remain available.
- **Crystal Infestation** uses crystal_infestation, recommended and minimum difficulty 3. Unlock derives from the existing expedition counter and difficulty cap. With progression disabled or the cap set below three the default crystal destination remains locked. There is no permanent biome selection or mid-run checkpoint.

| Variation | Existing room categories | Content |
| --- | --- | --- |
| Crystal Chamber | Battle | Crystal deposit, expiring growth and anomaly |
| Abandoned Laboratory | Supply, Maze | Research container in Supply. Original maze geometry and reward logic in Maze |
| Infested Factory | Ruins | Damaged equipment, deposit, expiring growth and anomaly |
| Energy Reactor | Ambush, Boss | Pulsing reactor and anomaly in Ambush. Boss retains existing fight and guaranteed first chest upgrade |
| Containment Room | Elite, Trap | Reactor, expiring growth and anomaly in Elite. Original trap pattern in Trap |
| Research Vault | Treasure | Sealed research container |
| Crystal Sanctuary | Start, Rest | Safe crystal decoration. Rest has a collectible deposit |

All seven are variations on existing room categories. Generation uses the same connected tree, difficulty budget, row and column dimensions, aligned doors, lock logic, camera and return flow. Some categories depend on room count and random draws. No guarantee that all seven appear in every expedition.

Crystal rooms use local tint, glow sprites and up to three animated motes per decorated room. No global lighting, render pipeline or base visuals are changed. The new off-axis cluster replaces ordinary combat-room props. It starts solid, flashes during its last second, and dissolves nine seconds after entry or on clear. Rebuilding the shared navigation raster removes only that cluster. Anomalies reuse DungeonSpikeTrap, PlayerStats damage and dash immunity. Defaults are 2.8 seconds safe, 1.1 seconds warning and 0.8 seconds active for 8 damage. The new hazards stop on clear. Existing generation toggles control growth and anomalies. Peaceful categories cannot opt into damaging anomalies or temporary growth.

### Enemies and materials

Crystal Infestation uses the Day 12 roster in 85% of eligible slots. Remaining slots draw from existing prefabs. Weight multipliers are Worker 0.32, Crawler 0.42, Drone 1.8, Guardian 2.4, Mutant 4 and Overseer 2. A per-expedition copy preserves the original roster, HP and damage scaling. The elite-only, difficulty 4 and one-Overseer limit remain. No new enemy or boss.

| Material | Rarity | Max stack | Deposit | Container first slot | Chest substitution | Enemy substitution |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| crystal_shard | Uncommon | 50 | 80% | 0% | 45% | 64% |
| charged_crystal | Rare | 25 | 20% | 22% | 28% | 24% |
| ancient_circuit | Rare | 20 | 0% | 63% | 21% | 10% |
| unstable_core | Epic | 8 | 0% | 15% | 6% | 2% |

Columns give relative odds within each source table. Crystal chests substitute one unit in 32% of eligible slots. Research containers guarantee the first draw from their own table. The boss's first slot stays reserved. For eligible enemies with EnemyLoot, 26% receive a replacement item assignment while the existing drop probability still applies. These are initial balance choices. Existing opened, rolled and collected guards prevent repeat claims. A full inventory leaves the pickup available. All four descriptions explicitly mark crafting as future work. No new processing recipes.

### Files

New files with Unity metadata

- Assets/_Project/Scripts/Dungeon/{BiomeCatalog,DungeonBiomes,BiomeRoom}.cs
- Assets/Resources/dungeonBiomes.json
- Assets/Editor/RefactoryBiomeInstaller.cs
- Assets/_Project/Art/Textures/Biome_{Floor,LabFloor,Wall,Corner,Door,Cluster,Equipment,Container,Opened,Reactor,Dormant,Warning,Active,Glow,Mote,Ruins,Infestation,crystal_shard,charged_crystal,ancient_circuit,unstable_core}.png. Point-filtered top-down art at 20 pixels per unit.

Modified files

- Assets/Resources/{items.json,RefactorySpriteCatalog.asset}
- Assets/Editor/RefactoryAlphaCheckpoint.cs
- Assets/_Project/Scripts/Dungeon/{DungeonGenerator,Room,DungeonSpikeTrap,DungeonRoomExtras,LootChest}.cs
- Assets/_Project/Scripts/Enemies/{EnemyRoster,RoomRoutes,RefactoryEnemyLootArtV030}.cs
- Assets/_Project/Scripts/Core/RunManager.cs
- Assets/_Project/Scripts/UI/RefactoryUILayout.cs
- Assets/_Project/Scripts/RefactoryPhysicalDungeonGate.cs
- Assets/_Project/Scripts/Inventory/ItemPickup.cs
- Docs/DAY13_DUNGEON_BIOMES.md is this report.

No edits to LevelScene, existing GUIDs, project settings, player save files, checkpoint format or factory scripts. No release build or Day 14 work.

### Validation results

- C drive had 43.20 GB free before work. Runtime and Editor compilation with Unity Roslyn and project references both exited 0. Static file checks passed for 41 implementation files and metadata, distinct GUIDs within the set, 21 PNGs and matching catalog keys, preservation of earlier links and all prior items, 25 item IDs in total and both biome definitions. Inspected a composed asset preview outside Unity.
- Isolated .NET tests used actual layout, maze, roster, profile and routing sources plus extracted methods, Unity stubs and seeded random inputs. One thousand maps per profile at difficulties 3–6 yielded 27,000 rooms, 2,948 mazes and 75,114 accepted synthetic spawn candidates in 1,151 ms CPU time. Checked connectivity to every room, paired door centers, maze exits to rewards, clear central lanes, distance from entry, anomaly exclusion, modeled obstacles, candidate separation and removal of growth. The geometry model does not exercise Unity Physics2D, every legacy prop or the actual prefab transforms.
- A separate 60-actor CPU simulation ran 18,000 ticks or 1,080,000 actor steps in 340 ms. No rendering, GPU or Unity frame-rate measurement. Shared navigation, catalog sprites and the existing conveyor cargo pool remain in use. New ambient sprites are fixed per room and destroyed with the expedition. No per-frame particle spawning.
- Passed level gating, duplicate selection rejection, independent weights, four loot IDs, anomaly phases, dash and regular invulnerability, full and partial pickup behavior, repeated claims, research container and first boss reward, room clear and return, death reset and ordinary base camera bounds. Expanded camera restoration uses the existing ConstructionMap.WorldTick and still needs an in-game check.
- Combined isolated tests per profile used 60 enemy decisions, 30 automatic machines and 500 belts alongside research, generators and batteries. Both produced 60 plates, completed research, charged storage and delivered cargo to the end of the line. In a fixed sample of 60 Day 12 choices, 8 were mutants under the original weights and 22 under the crystal weights.
- The initial checkpoint test fixture omitted inventory serialization. After adding the actual inventory capture and restore statements from RefactorySaveV030, all four materials survived a synthetic System.Text.Json round trip across split stacks. Synthetic v1–v3 migration passed. No Unity JsonUtility disk round trip or live saves were used.
- Three installer calls in a mocked Editor retained one component, custom configuration and existing references. All 19 available earlier regression runs exited 0, including Day 2–12 fixtures, earlier installer tests and integrated storage, placement and food-loop checks. Earlier harnesses include snapshots. No standalone Day 1 executable was available.
- The reported 99 static passes predate Day 13. No live Day 13 Unity validator, Play Mode, Profiler or release build was run. Local fixtures, logs and preview are in Documents/Codex/2026-11-09/mam/work/day13.

### Manual checks in Unity

- [ ] Install twice, validate, undo, redo, save and reopen. Check both the gate and expedition button, Esc and reopening without leaving the gate, UI scaling and selection before difficulties 1, 2 and 3.
- [ ] Use disposable data in a separate persistent data location. Verify the default biome at each level, then alternate destinations. Confirm the old roster and original visuals after returning from Crystal Infestation.
- [ ] Inspect all seven variations over multiple runs. Walk through each doorway and maze. Confirm lock and clear, growth dissolution, readable anomaly stages, dash invulnerability and peaceful rooms.
- [ ] Collect materials with a full backpack and after freeing space. Open a research container twice and check boss reward and return portal. Confirm item icons and split stacks after reloading at base.
- [ ] Check the camera after both death and victory with expanded wings. Verify production, power, charge, cargo, tiers, construction, lab progress and optional ambient audio before and after the trip.
