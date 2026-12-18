# REFACTORY v0.4.0 · Industrial Survival
## Day 9 · Base expansion and construction

15 December 2026 · Unity 6000.3.26f1

The construction scripts, installer and art are present. The live Unity installation and Play Mode pass are pending. The 89 successful Editor checks seen in the earlier log are the Day 1–8 baseline. No release build, new base scene, research tree or Day 10 content was created.

### Install in Unity

1. Keep any unsaved LevelScene changes open. The on-disk scene inspected during development lacked the Day 3–8 stations that had passed checks in the open Editor. Save the verified base setup before editing if needed.
2. Open only Assets/Scenes/LevelScene.unity in Edit Mode outside Prefab Mode. Let the Editor finish importing assets and recompiling.
3. For the complete dependency chain, run **Tools > REFACTORY > v0.4.0 > Install All Systems**. If Day 1–8 are already installed, **Tools > REFACTORY > Day 9 > Install Base Expansion** runs the final step alone.
4. Run **Tools > REFACTORY > v0.4.0 > Validate All Systems**. Inspect the Console. Review the BaseConstruction component on the checkpoint object. Confirm the three wall references, templates, starting IDs, camera, prices and icons. Re-run the installer and compare counts. Test Undo and redo before saving LevelScene manually.
5. Test gameplay with a separate user data location or a disposable copy using a distinct persistent data path. Play Mode can autosave at base. This audit never opened a real checkpoint for testing.

### Controls at base

| Input | Action |
| --- | --- |
| N | Enter or leave construction |
| Category and plan buttons | Choose a foundation, wall, door, production unit, power unit or chest |
| Tab | Move the panel to the other side |
| Left click on the deck | Build or confirm a move |
| R | Rotate in quarter turns |
| M over a machine | Pick up its placement preview. The original stays in service until confirmation |
| Right click | Cancel a move |
| Shift + right click | Dismantle a player-built object and return eligible materials |
| Esc | Leave construction |
| V | Switch to existing belts. Use O for a source, I for a destination and F to filter a storage source |
| P / F8 | Configure automation near a machine / inspect scrollable production statistics |
| G / B / F | Toggle nearby generator / battery / open storage outside construction |

Green previews indicate a clear footprint with sufficient materials. Solid objects receive a final route check on click. Red indicates blocked placement. Each cost displays available and required counts. Grid dimensions below use ConveyorSystem.Size of 0.5 world units. Foundations overlay existing deck tiles and are optional. A foundation can support another structure. Remove the structure or belt first.

### Starting balance

| Definition | Cells | Materials |
| --- | --- | --- |
| Foundation | 1 × 1 | 2 iron, 1 scrap |
| Industrial wall | 2 × 1 | 2 metal_plate |
| Sliding door | 4 × 1 | 4 metal_plate, 2 scrap |
| Chest | 4 × 4 | 5 iron, 3 scrap |
| Hydroponics | 4 × 4 | 8 metal_plate, 4 scrap |
| Food processor | 4 × 4 | 10 metal_plate, 2 weapon_part |
| Generator | 4 × 4 | 12 metal_plate, 5 scrap |
| Battery | 3 × 3 | 6 metal_plate, 3 crystal |
| Furnace | 4 × 4 | 6 metal_plate, 3 scrap |
| Assembler | 4 × 4 | 8 metal_plate, 1 weapon_part |
| Armor press | 4 × 4 | 10 metal_plate, 4 scrap |

The last three costs, footprints, unlock prices and default 100% material refund are initial tuning choices. Adjust definitions and refund percentage in the Inspector. Each paid object retains its original refund entitlement. Later price changes do not increase old refunds. Keep catalog order, starter IDs, footprints and zone depths stable for existing saves.

### Expansion and registration

- The central deck spans x −9 to 9 and y −11 to 5. The original scene uses sprite geometry. Runtime Tilemaps share the conveyor lattice for the additional deck, foundation overlay and solid perimeter. Original wall objects are disabled only on unlocked sides during play. The southern entrance stays in place. Doors retract near the player.
- West production and east logistics each add 24 × 20 cells. Unlock each for 8 metal_plate and 8 scrap. North adds 36 × 20 cells for 12 of each. Depth is configurable from 12 to 48 cells. CameraFollow receives the combined bounding rectangle at base and after returning from the dungeon.
- The placement check rejects locked areas, protected lanes, the player, obstructing colliders, belt tiles and occupied footprints. A conservative collider raster and flood fill check the current player route to spawn, the gate approach and unlocked wing access points. This does not guarantee every possible machine face is reachable. Move away from walls if the route check rejects an otherwise clear spot.
- Production uses the original furnace, assembler and armor press prefabs and the installed timed stations as templates. New generators join the shared power allocation. New batteries start empty. New storage has its own contents and ports. Machine arrays, power loads and conveyor ports refresh on roster changes. Automation and F8 use this same roster.
- Relocation keeps the live component and its identity. Out-of-range ports detach without removing cargo. Right-click demolition rejects starting structures, running or buffered machines, stocked chests, charged batteries and refunds that cannot fit. Empty them first. The permanent upgrade station, refinery, original storage and dungeon entrance remain fixed. Production machines and starting energy units can move. Demolishing a machine removes its own statistics.
- Static floor tiles have no individual Update. The construction controller handles doors. Existing conveyor cargo pooling remains in use. The camera rectangle can show some space beyond concave edges. Perimeter collision limits player movement.

### Saves

RefactorySaveV030 keeps its prior envelope, base-only checkpoint policy and v1–v3 migration. A hasConstruction flag enables layout schema 1 with zone bits, paid objects, starter relocations, chest stacks, generator switches and refund amounts. The installer records the original machine keys for compatibility. New IDs have built: or chest: prefixes and GUIDs independent of scene paths. Original objects are reused. The layout and ports are restored before validating and applying machine, battery, automation and belt state. A failed layout read resets staged objects before the existing backup path is tried. Missing Day 9 support is reported on a Day 9 checkpoint. Downgrading an expanded save to old code is unsupported. The existing 4 MiB checkpoint ceiling still applies.

### Results and limitations

- Free space before work was 56.59 GB. Later readings varied, including 27.81 GB. No disk cleanup, asset deletion, save edits or scene writes were performed.
- Runtime and Editor source compilation with Unity 6000.3.26f1 Roslyn and project references both returned exit code 0. Verified file content against the staged inputs and .meta presence for 26 scripts and textures.
- Isolated .NET tests used Unity stubs, current network, inventory, grid and production-control sources plus extracted definitions and power logic. All 11 prices, insufficient inventory, failed commits, refunds, full inventory, rotated door dimensions, protected cells, zone limits, camera extents and blocked routes passed. The layout DTO round-tripped 1,000 foundation records through System.Text.Json (196,767 characters). This does not exercise Unity JsonUtility or disk I/O.
- Tests exercised load registration twice, removal, summed generators, automation resource balance and identity/progress retention after simulated relocation. The port test preserved cargo, retained reachable connections, detached unreachable ones and repeated removal safely. A mocked Editor invoked the actual Day 9 installer three times with eight starter identities, one component and a retained custom refund. Real Unity Undo and scene serialization remain unverified.
- Final CPU-only stress run took 265 ms for 2,000 steps with 1,000 floor occupancy lookups per step, 500 conveyor segments and 30 automated machines. The synthetic machines produced 60 plates. This timing excludes Unity physics, drawing, camera motion, path queries on placement and checkpoint serialization.
- Existing isolated Day 2–8 suites, the combined loot-to-food loop, storage validator and battery-placement mocks exited 0. They cover base/dungeon hunger, production and queues, batteries, shortages, blocked belts, inventory limits, synthetic legacy checkpoints and duplicate installation. The updated six-hour simulation passed 86,400 steps with 1,517 deliveries. Earlier harnesses include snapshots and do not test every current MonoBehaviour. No separate Day 1 executable suite was available.
- No Unity Play Mode, live Day 9 validation, Unity Profiler measurements or visual checks were performed. The prior headless Editor attempt failed licensing. The active Editor must still import the scripts and run the installer.

### Manual Play Mode checks

- [ ] Start fresh, then with disposable pre-expansion checkpoints. Verify a single original roster and no extra unlocks.
- [ ] Open N. Test costs, previews, rotation, Tab, V, Esc, mouse input, pause and simultaneous key presses at 1280 × 720 and 1920 × 1080. Confirm no attacks during placement.
- [ ] Test player, collider, belt, gate, spawn and locked-zone rejection. Verify invalid clicks leave stacks unchanged. Try to close the last route and walk through a door from both sides.
- [ ] Unlock each wing separately. Check payment once, movement along all edges and corners, camera after dungeon return, and access to the entrance.
- [ ] Build two timed stations of the same kind, a second generator, battery and chest. Confirm unique ports, F8 rows, G/B targeting, battery charge, priority, auto production, source filters and full-storage backpressure.
- [ ] Move a live machine and charged battery. Compare IDs, inventory, power, timers, filters, queues, output, charge and statistics. Test a distant port with cargo and reconnect it.
- [ ] Try dismantling a protected or full machine and refunding into a full backpack. Empty and repeat once. Confirm no double refund.
- [ ] Save at base, exit, reload twice and inspect zones, starter positions, rotation, objects, charge, belts, contents, progress, recipes, controls and statistics. Use a disposable bad layout to test backup recovery.
- [ ] Profile the target factory in Unity, including placement clicks, drawing and autosaves.

### Project files

New files include Unity metadata for each new script and texture.

- Assets/Editor/RefactoryExpansionInstaller.cs
- Assets/_Project/Scripts/Factory/{BaseConstruction,ConstructionGrid,ConstructionMap,ConstructionMenu,ConstructionPlacement}.cs
- Assets/_Project/Art/Textures/Build_{Floor,Reinforced,Edge,Corner,Wall,Door,DoorOpen,Preview,Marker}.png. Pixel art uses 20 pixels per unit, point filtering and existing machine sprites for menu icons.
- Docs/DAY9_BASE_EXPANSION.md

Modified scripts are Assets/Editor/RefactoryAlphaCheckpoint.cs and the following under Assets/_Project/Scripts.

- Factory/{BasicGenerator,ConveyorNetwork,ConveyorSystem,FactoryMachine,FactoryPowerManager}.cs
- Inventory/Inventory1.cs
- Save/RefactorySaveV030.cs
- UI/{FactoryAutomationPanel,HUD,RefactoryUILayout}.cs

Local isolated harnesses and logs are under Documents/Codex/2026-11-09/mam/work/day9 outside the Unity project.
