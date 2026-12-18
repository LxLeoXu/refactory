# REFACTORY v0.4.0 · Industrial Survival
## Day 12 · Enemy expansion

Unity 6000.3.26f1 · 15 December 2026

### Installation

1. Preserve existing LevelScene edits. Open LevelScene in Edit Mode outside Prefab Mode with no other scenes loaded. Let Unity import the sprites, catalog and scripts.
2. With the Day 11 setup in the active scene, use **Tools > REFACTORY > Day 12 > Install Enemy Expansion**. For a scene missing earlier systems use **Tools > REFACTORY > v0.4.0 > Install All Systems**. The master runs this step after machine upgrades.
3. Run **Tools > REFACTORY > v0.4.0 > Validate All Systems**. Inspect the Console and the single EnemyExpansion component on DungeonGenerator. Review its references before saving the scene with Ctrl+S. The installer uses Undo and fills missing fields without replacing custom assignments. It does not save the scene.
4. For Play Mode checks use a disposable save location. The existing base checkpoint can autosave. Audio clips for alert, warning and defeat are optional Inspector references. No new audio files are included.

### Default lineup

| Enemy | HP | Damage | Speed | First level | Relative weight | Windup / recovery in seconds | Action |
| --- | ---: | ---: | ---: | ---: | ---: | --- | --- |
| Corrupted Worker | 45 | 8 | 2.5 | 1 | 6 | 0.42 / 0.80 | Close strike |
| Scrap Crawler | 25 | 5 | 4.5 | 1 | 4 | 0.32 / 0.72 | Fast approach, short reach |
| Security Drone | 35 | 7 | 3.0 | 2 | 4 | 0.68 / 1.45 | Locks its aim, shows a dashed line, then fires one existing EnemyBullet |
| Industrial Guardian | 150 | 15 | 1.4 | 3 | 1.65 | 1.12 / 1.60 | Stationary pulse in a 2.1-unit radius |
| Crystal Mutant | 80 | 10 | 2.0 | 3 | 2 | 0.95 / 2.60 | Marks the player's previous position, then activates a 1.38-unit crystal zone for 1.65 seconds |
| Corrupted Overseer | 220 | 18 | 2.2 | 4 | 13 | 1.25 / 1.90 | Elite marker and 2.65-unit pulse. One per elite room at most |

These are unscaled values. Tune Assets/Resources/industrialEnemies.json. The default 24-unit detection range and 0.35-second alert precede movement. Action options are melee, shot, crystal and pulse. The shared Enemy component handles health, movement, feedback and defeat. New variants use the original PlayerStats.TakeDamage path with armor, dash protection and regular immunity frames. Contact alone does not deal extra damage. Leaving a marked region avoids damage. A crystal zone can make only one damage attempt, including an attempt blocked by dash. The existing ordinary Enemy has no stun state.

### Spawn and balance

DungeonGenerator retains its existing layouts, enemy counts, room caps, difficulty and boss selection. The new roster replaces a share of normal combat slots, including trap rooms. Start, treasure, supply, rest, maze and boss rooms do not opt in. The default share starts at 30 percent and increases by eight percentage points per level to 68 percent. The remaining slots use the original prefab array. Individual weights grow from the first eligible level with the configured growth coefficient. The Overseer requires an elite room. Legacy enemy statistics remain unchanged. New enemies receive 6 percent of base HP and 3.5 percent of base damage per level above one, applied once.

The room builds a shared 0.4-unit navigation grid from solid collider bounds when entered. Spawn attempts require a connected cell, more than four units of distance from the player, and an empty 1.8-unit square. Invalid slots are skipped after 40 attempts. The grid updates its route field at most once per 0.16 seconds as the player changes cells. Direct attack checks use the obstacle bounds without the body clearance margin. Bodies that stop making progress check for a nearby clear route cell. The raster assumes static geometry and axis-aligned bounds. Crowded corners, irregular obstacles and real Rigidbody2D interactions still require live testing.

### Loot

| Enemy | Drop probability | Standard stack | Alternative single item | Alternative share of successful drops |
| --- | ---: | --- | --- | ---: |
| Worker | 67% | 1–2 scrap | iron | 28% |
| Crawler | 60% | 1 scrap | iron | 15% |
| Drone | 68% | 1–2 iron | weapon_part | 9% |
| Guardian | 86% | 1–3 iron | weapon_part | 20% |
| Mutant | 65% | 1–2 crystal | research_data | 5.5% |
| Overseer | 100% | 1–3 crystal | research_data | 22% |

These weights, level gates, timing and rewards are initial tuning choices. Exactly one EnemyLoot roll is permitted per defeated instance. Variants reuse the Slime prefab and override its unresolved pickup reference on the runtime clone with the existing iron prefab containing ItemPickup. The original Slime prefab was left intact. New pickups belong to the room and are removed with it. Research Data uses the existing conversion system.

### Files and assets

New files with Unity metadata

- Assets/Resources/industrialEnemies.json
- Assets/_Project/Scripts/Enemies/{EnemyRoster,EnemyExpansion,EnemyIndustrial,RoomRoutes}.cs
- Assets/Editor/RefactoryEnemyInstaller.cs
- Assets/_Project/Art/Textures/Industry_{worker,crawler,drone,guardian,mutant,overseer}_{Idle,Breathe,Step,Stride,Attack,Hit,Down,Fade}.png. Six sets of eight distinct 24 × 24 images, point filtered at 20 pixels per unit.
- Assets/_Project/Art/Textures/Industry_{Elite,Warning,Crystal,Aim,Bar}.png for the elite badge, pulse warning, active hazard, aim and health bars.

Modified files

- Assets/_Project/Scripts/Enemies/{Enemy,EnemyLoot,RefactoryEnemyLootArtV030}.cs
- Assets/_Project/Scripts/Dungeon/{DungeonGenerator,Room}.cs
- Assets/Resources/RefactorySpriteCatalog.asset
- Assets/Editor/RefactoryAlphaCheckpoint.cs
- Docs/DAY12_ENEMY_EXPANSION.md is this report.

No player saves, project settings, existing metadata, scene or prefab files were edited. No new boss, biome, release build or Day 13 content. Base checkpoint format, research, tiers, production and conveyor records are unchanged. No mid-dungeon saving was added. Dungeon objects are children of the existing room hierarchy, which RunManager disables and destroys on return.

### Actual verification

- Free space before work was approximately 53.1 GB. Runtime and Editor compilation using Unity Roslyn with project references exited 0.
- Static file checks passed for 66 implementation assets and their unique GUIDs within the set, 53 new catalog references, preservation of earlier links, eight distinct frames per variant, point filtering, and prefab script GUIDs. Inspected an enlarged frame sheet outside Unity.
- Isolated .NET tests used actual roster and navigation sources plus extracted methods with Unity stubs. 60,000 weighted samples exercised level gates, elite limits and original slots. Checks covered all six variants, detection, warning and recovery, wall rejection, detours, disconnected regions, crystal expiry, damage, dash and regular invulnerability, one loot roll, delayed defeat scheduling, room unlock and the return gate. The fixture mocks physical movement, audio, object destruction and projectile creation.
- CPU-only sample with 60 active actors over 18,000 ticks at 0.02 simulated seconds per tick took 327 ms for 1,080,000 actor steps. This excludes real physics, rendering, audio, input and GameObject setup. No Unity frame-rate claim.
- A combined isolated test advanced 60 enemy decisions alongside 30 automatic machines, 500 conveyor tiles, generators, batteries and a laboratory. It produced 60 plates, completed the project, charged storage and brought cargo to the end of the line. Static review confirmed production and belt simulation run before input gating. A live expedition was not executed.
- Three calls to the installer in a mocked Editor retained a custom reference and one component. Real prefab overrides, Undo and scene persistence remain pending.
- All 16 available prior regression runs exited 0, including Day 2–9, Day 9–11 installer fixtures, the original Day 10 data fixture, Day 11 combined tests, food loop, storage and placement checks. Synthetic v1–v3 migration and machine tier round trips passed. Earlier fixtures include source snapshots. There is no separate Day 1 executable. No live player saves were used.
- The reported 97 prior Unity checks predate Day 12. No live Unity static validation or Play Mode pass was performed. Local harnesses, logs and preview are under Documents/Codex/2026-11-09/mam/work/day12.

### Manual Play Mode checks

- [ ] Install twice, validate, undo, redo, save and reopen the scene. Confirm one expansion and the original enemy prefab list.
- [ ] Use disposable data at levels 1–6. Inspect obstacles, trap rooms, door locks, occupied spawn rejection and peaceful rooms. Verify the last defeat clears the room and no elite appears twice.
- [ ] Check movement, pulses, projectile collision, dash through a warning, active crystals, full backpack pickups, 0.32-second defeat animation and single rewards. Test marker and health bar sorting, optional audio and camera scale.
- [ ] Begin research and automatic production before entering. Return after a win and after a death. Inspect factory timers, belts, batteries, research, tier receipts and the absence of remaining dungeon objects at base. Reload a disposable older checkpoint.
- [ ] Profile a crowded room in Unity. The original cosmetic scanner and EnemyBullet creation path remain in place. Navigation and loaded sprite references are shared. No enemy-specific pool existed to reuse.
