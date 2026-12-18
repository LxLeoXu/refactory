# REFACTORY · Day 15
## Visual and audio polish · v0.4.0 Industrial Survival

### Project baseline

The project uses Unity 6000.3.26f1. Drive C had 49.05 GB free at inspection. The Day 12–14 notes, source, scenes, prefabs, resource catalog, import settings and the three music files were inspected. The Day 14 controller, selector, progression, installer and 19 catalog sprites exist. The supplied screenshot shows the boss installer message followed by **107 static passes, zero warnings and zero errors**. The LevelScene file inspected on disk contained EnemyExpansion but lacked serialized DungeonBiomes and BossExpansion. An open scene may have newer unsaved edits. The screenshot does not establish a Play Mode result.

### Installation

1. Preserve open changes. Allow Unity to finish importing the new scripts, five images, audio and bank. Keep only LevelScene open in Edit Mode outside Prefab Mode.
2. With the Day 14 setup still in the open scene, choose **Tools → REFACTORY → Day 15 → Install Visual and Audio Polish**. If Day 13 or 14 is missing, use **Tools → REFACTORY → v0.4.0 → Install All Systems** to install dependencies in order.
3. Run **Tools → REFACTORY → v0.4.0 → Validate All Systems**. Inspect the console and check the existing music object, bank and scene references. Save manually with Ctrl+S after success. The installer uses Undo and fills missing references. It rejects duplicate music managers. Neither scene was automatically edited or saved.
4. MainMenu is styled at runtime. Choose Settings and the audio/accessibility button or press F2. In play, pause with Esc and use F2 or click the audio footer. Use the mouse or arrow keys, Enter on switches, and Esc to go back. Closing writes preferences. Existing MusicVolume is shared with the original slider. Other settings use RF.Master, RF.Effects, RF.Ambient, RF.UI, RF.Smooth, RF.Shake and RF.Reduce. Existing display settings and checkpoint paths are untouched.

### Presentation

- The import audit covered 294 original PNGs with 16, 20, 24, 32, 100 and 128 pixels per unit. It identified 35 bilinear sprite imports. The 33 hard-edged game sprites listed below now use point sampling and uncompressed defaults. Soft steam and glow remain filtered. Original pivots, sprite IDs, PPU and GUIDs were kept. The orthographic scene camera uses bounded smoothing and screen-pixel alignment. Dash, combat and boss shake have individual tuning and a shared user override. The camera snaps on dungeon entry and return.
- PlayerController animates a render child from the existing facing sprite. Idle lift, stride, shot recoil and dash ghosts leave the physics body untouched. Successful healing, eating, pickups, hits, defeat and return trigger cues. The repeated player blink became one short tint. Enemy hits and boss hits feed the existing feedback handler immediately. Pooled sprite and TMP objects serve short trails, hits, defeat bursts, afterimages and numbers. Enemy and loot styling tracks enabled targets. These effects avoid periodic scene-wide component scans. Elite markers are larger.
- FactoryMachineAnimator keeps the gears and steam. The existing machine visual component and small shared strips indicate running, output, disabled, power loss and blockage. Cyan indicates work, green indicates available output, amber means blocked, red means insufficient power and gray means inactive. Refinery, laboratory, batteries and generators use existing state properties. Hydroponics and food processing retain their station sprites. Tier trim remains visible. Optional wall details are attached to existing walls via ConveyorSystem.decorateWalls and contain no colliders. Expanding a zone hides its old wall and trim together.
- Conveyor rendering uses per-tile simulation progress, a shared tangent through turns and the original frame and tier assets. Movement stays visual. The existing active-tile pass exposes a nonserialized stall flag for a warning badge. Preview colors, ports and direction arrows distinguish blocked and unpowered sections. No cargo data or payment rules changed.
- Door threshold marks, worn vents, warm dust, cool peaceful rooms, existing crystal glows, anomaly warning cues, portal glints and cache effects distinguish room states. Reduced effects suppress decorative motion and flashes while keeping warnings readable. The Overmind panel adds an intro state and status stripe. Phase, defeat and collection feedback follows the existing encounter. Rewards and phase timings are unchanged.
- The existing shared IMGUI scope supplies metallic panel edges, dark surfaces and cyan button feedback. The HUD has a food action hint. MainMenu retains its logo, scene loading and existing button callbacks, with an Industrial Survival subtitle, version and animated accent. The pause screen retains its own controls. Resume suppresses gameplay input for the closing frame. Inventory, construction, automation, research, upgrade, crafting, storage, stats, biome and boss panels retain their original ownership and layouts.

### Sound and asset provenance

GJGameMusic owns music fades, two ambient decks and 12 reusable one-shot sources. Eight voices serve ordinary effects, two are reserved for boss cues and two for interface sounds. Repeated cues have cooldowns. Local effects use player-relative gain and stereo pan. Audio pauses with gameplay while UI feedback stays available. Existing optional biome, enemy and boss clips take precedence. No AudioMixer asset was present, so the five gain controls use source levels. Five profiles cover menu, base, ruins, crystal rooms and Overmind.

The three original project OGG tracks under Assets/Resources/GameJamMusic/Tracks remain in place. Their original project rights apply. No new music was composed. All new WAVs are original procedural tones and seeded noise created for this project. The five Trim sprites are original pixel drawings. No external samples, downloaded music, third-party art or additional attribution terms were introduced. The generated originals are supplied for use and modification with REFACTORY.

Assets/_Project/Audio/RF_*.wav contains 30 short cues and five four-second ambient loops at 22,050 Hz mono PCM16. The ordered clip names follow.

Step, Dash, Attack, Damage, Heal, Eat, Pickup, Start, Complete, Belt, Generator, Shortage, Build, Upgrade, Research, Door, Alert, Defeat, Chest, Anomaly, Portal, Intro, Shift, Victory, Click, Open, Close, Success, Invalid, Energy.

Ambient loops include Menu, Base, Ruins, Crystal, Core.

Assets/Resources/PolishBank.asset holds the references. Assets/Resources/RefactorySpriteCatalog.asset gained Trim/Pipe, Trim/Vent, Trim/Stripe, Trim/Blocked and Trim/Meter. Their PNGs are under Assets/_Project/Art/Textures/Trim_*.png at 20 PPU. New files have corresponding metadata.

### Results and scope

- Both runtime and Editor assemblies compiled using the installed Unity Roslyn compiler and local Unity references. This was command-line compilation outside the running Editor.
- File checks passed for waveform format, nonzero amplitude, clipping bounds, ordered references and loop endpoint tolerance. The 35 WAVs total 1,344,238 bytes. Catalog checks preserved prior entries and verified new references. All 33 adjusted imports matched the backed-up originals except filtering and compression fields.
- Static checks covered input guards, feedback registration, scene transitions, camera bounds, dash protection, time-scale gates, the master installer and the absence of checkpoint edits. Rectangle calculations passed at 1280×720, 1920×1080, 2560×1440 and 1366×768 with UI scale preferences 0.75, 1 and 2. They check principal panel bounds, settings rows and HUD clearance. They cannot detect font clipping or visual occlusion.
- Isolated .NET tests exercised the actual audio logic with fake sources and preferences, volume scaling, all five profiles, reversing a fade, voice budgets, pause and resume, UI while paused, status colors and extracted straight and corner math. One million position evaluations took 297 ms. The real installer ran three times against a mock scene with one manager and preserved its custom base clip and bank.
- All 24 available earlier projects passed. They cover Day 2–14, legacy saves and alpha integration. Day 1 is covered indirectly. Older harnesses use a mixture of source snapshots and project files. The Day 15 joint harness used the updated conveyor network. The 500-tile mixed-tier ring conserved 167 items over 36,000 steps in 1,158 ms. The 2,000-step runs with 30 machines, 500 tiles, 60 actor brains and research took 222 ms in ruins and 216 ms with crystal biome and boss timing. The six-hour simulated chain completed 86,400 steps and 1,517 deliveries in 1,549 ms. Separate earlier suites cover multi-battery behavior, generators and synthetic checkpoint migration. These CPU runs omit Unity rendering, real physics and the audio device. They are not frame-rate measurements.
- **Pending** — no live Day 15 Unity Editor validation, Play Mode, real audio playback or Unity Profiler capture was executed. The tests used synthetic state and left player checkpoints alone. No release build or Day 16 work was performed.

### Limitations and manual Unity checklist

- [ ] Verify import, validate twice, Undo and reinstall. Check that the existing scene, custom music and machine tuning survive. Confirm the settings button is visible and the old volume slider stays synchronized.
- [ ] At all four resolutions inspect text, tooltips, the menu logo, food hint, inventory and crafting, storage, building, research, tiers, automation and stats. Check modal priority, Esc and click-to-resume without firing.
- [ ] Test movement, aiming, dash, alternate attacks, getting hit, healing, eating, defeat and respawn. The pose uses the existing sprite with procedural movement. No separate animation sheets were added. Inspect hit visibility and effect sorting with many enemies.
- [ ] Check the three existing music tracks and five ambient profiles on speakers or headphones. Verify loop seams, volume balance, volume persistence after restart, paused UI and transition back to base. The sound preview is a sequence of source WAVs, independent of in-game playback.
- [ ] Exercise empty and full machines, power loss, generators, multiple batteries, active research and mixed-tier turns under backpressure. Inspect progress strips and wall decorations with custom machine scales and expanded wings. Verify blocked symbols clear after output is freed.
- [ ] Play both biomes through death and victory, inspect traps, door locks, portal, Overmind warnings, drops and HUD cleanup. Verify reduced effects and shake toggles. Reload disposable v0.3 and Day 1–14 checkpoints. Profile the full combined workload with 30 machines, 500 segments, 60 enemies and the boss, including allocations, audio sources and draw calls.

### Changed and new scripts relative to Assets

- Editor/RefactoryAlphaCheckpoint.cs
- Editor/RefactoryPolishInstaller.cs
- _Project/Scripts/Audio/GJGameMusic.cs
- _Project/Scripts/Audio/PolishBank.cs
- _Project/Scripts/Audio/Sound.cs
- _Project/Scripts/Core/RunManager.cs
- _Project/Scripts/Crafting/FactoryWeapons.cs
- _Project/Scripts/Dungeon/BiomeRoom.cs
- _Project/Scripts/Dungeon/DungeonBiomes.cs
- _Project/Scripts/Dungeon/DungeonGenerator.cs
- _Project/Scripts/Dungeon/DungeonSpikeTrap.cs
- _Project/Scripts/Dungeon/LootChest.cs
- _Project/Scripts/Dungeon/Room.cs
- _Project/Scripts/Enemies/BossExpansion.cs
- _Project/Scripts/Enemies/Enemy.cs
- _Project/Scripts/Enemies/EnemyBullet.cs
- _Project/Scripts/Enemies/EnemyIndustrial.cs
- _Project/Scripts/Enemies/GJForgeHeartBoss.cs
- _Project/Scripts/Enemies/OvermindEncounter.cs
- _Project/Scripts/Enemies/RefactoryEnemyLootArtV030.cs
- _Project/Scripts/Factory/BasicBattery.cs
- _Project/Scripts/Factory/BasicGenerator.cs
- _Project/Scripts/Factory/ConstructionPlacement.cs
- _Project/Scripts/Factory/ConveyorNetwork.cs
- _Project/Scripts/Factory/ConveyorSystem.cs
- _Project/Scripts/Factory/ConveyorView.cs
- _Project/Scripts/Factory/FactoryMachine.cs
- _Project/Scripts/Factory/FactoryMachineAnimator.cs
- _Project/Scripts/Factory/FactoryMachineLight.cs
- _Project/Scripts/Factory/IndustrialTrim.cs
- _Project/Scripts/Factory/MachineUpgrades.cs
- _Project/Scripts/Factory/RefactoryMachineVisualV030.cs
- _Project/Scripts/Factory/RefactoryRefineryV030.cs
- _Project/Scripts/Factory/ResearchLaboratory.cs
- _Project/Scripts/Factory/ResearchManager.cs
- _Project/Scripts/Factory/ResearchPanel.cs
- _Project/Scripts/Inventory/ItemPickup.cs
- _Project/Scripts/Player/CameraFollow.cs
- _Project/Scripts/Player/PlayerController.cs
- _Project/Scripts/Player/PlayerStats.cs
- _Project/Scripts/Player/Projectile.cs
- _Project/Scripts/Player/RefactoryCombatFeelV030.cs
- _Project/Scripts/RefactoryDungeonReturnPortal.cs
- _Project/Scripts/UI/HUD.cs
- _Project/Scripts/UI/MainMenu.cs
- _Project/Scripts/UI/PolishPanel.cs
- _Project/Scripts/UI/RefactoryPauseMenuV2.cs
- _Project/Scripts/UI/RefactoryUILayout.cs

### Adjusted texture metadata under Assets/_Project/Art/Textures

- crystal_rifle.png.meta
- demon_boss.png.meta
- forge_heart.png.meta
- forge_heart_476fde9e.png.meta
- forge_heart_idle.png.meta
- forge_heart_phase2.png.meta
- furnace_cannon.png.meta
- Gear_cb81c5e7.png.meta
- item_armor_upgrade.png.meta
- item_crystal.png.meta
- item_iron.png.meta
- item_potion.png.meta
- item_scrap.png.meta
- item_weapon_upgrade.png.meta
- Machine_ArmorPress.png.meta
- Machine_ArmorPress_054390c3.png.meta
- Machine_Assembler.png.meta
- Machine_Assembler_c08d886d.png.meta
- Machine_Furnace.png.meta
- Machine_Furnace_bcbb6861.png.meta
- Machine_StatusLamp.png.meta
- Machine_StatusLamp_f583de8f.png.meta
- Machine_UpgradeStation.png.meta
- Machine_UpgradeStation_a0751009.png.meta
- prop_barrel.png.meta
- prop_crate.png.meta
- prop_crystal.png.meta
- scrap_shotgun.png.meta
- Storage_Chest_48197dbf.png.meta
- turret_bullet.png.meta
- turret_fire.png.meta
- turret_idle.png.meta
- wall_stone_f3465059.png.meta

This report is Docs/DAY15_VISUAL_AUDIO_POLISH.md.

