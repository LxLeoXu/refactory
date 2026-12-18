# REFACTORY 0.4 – Patch notes

Changes since patch 0.1.1.

## Added

**Build your own base**
- Construction mode (N): place foundations, walls, sliding doors, storage chests, hydroponics, food processors, generators, batteries, furnaces, assemblers, armor presses and a research laboratory. Rotate (R), move (M) and dismantle buildings to get your materials back.
- Expand your base in three directions: West / Production, East / Logistics and North / Annex.
- Conveyor belts (V), 1 scrap per tile. Connect machine outputs to machine inputs and storage, and set storage filters for each belt.
- Factory automation: switch machines between Manual, Automatic and Disabled (P), set production limits, choose input and output filters, and view production statistics (F8).
- Electricity: a generator (100 PU) and batteries (500 EU, up to 30 PU in or out) power your machines. Machines pause when there isn't enough power. Toggle the generator (G) and batteries (B).
- Your factory keeps working while you are on an expedition.
- Machine upgrades (H): take furnaces, assemblers, presses, farms, processors, the refinery, generators, batteries and belts to Tier II (1.5× speed) and Tier III (2× speed), with larger input and output buffers.
- Refinery (R) with a production queue.
- Research laboratory (L): a technology tree that unlocks machine tiers and new options. Earn research points by turning in Research Data and by completing expeditions. Research needs power.
- Player upgrade station (U): Vitality, Armor, Mobility and Energy Efficiency, paid for with scrap.

**Food and survival**
- Hydroponics: plant 1 mushroom to grow 3 in 45 s, or turn it into 2 biomass in 30 s.
- Food processor: 2 mushrooms make an Energy Bar in 15 s, and 2 biomass make a Food Ration in 30 s.
- New food items. Right-click food in your inventory to eat it.

  | Food | Hunger | Health |
  | --- | ---: | ---: |
  | Mushroom | 8 | 0 |
  | Energy Bar | 18 | 3 |
  | Canned Food | 25 | 0 |
  | Food Ration | 45 | 5 |
  | Nutrient Pack | 65 | 15 |

- New crafting recipes: Energy Bar (3 mushrooms), Food Ration (1 canned food + 2 mushrooms) and Nutrient Pack (1 food ration + 1 energy bar + 1 crystal).

**Expeditions**
- Choose your destination at the dungeon gate: **Industrial Ruins** or the new **Crystal Infestation** biome.
- Crystal Infestation brings pulsing floor anomalies, crystal growths that block paths, research containers and new materials: Crystal Shards, Charged Crystals, Ancient Circuits and Unstable Cores.
- New room types: mazes and trap rooms.
- Six new enemies: Corrupted Worker, Security Drone, Scrap Crawler, Industrial Guardian, Crystal Mutant and Corrupted Overseer.
- New boss: **The Crystal Overmind**. A three-phase fight with energy beams, crystal zones, warning markers and support drones. Defeating it opens a reward cache.
- Expedition report when you return, with a completion bonus (J to show or hide it, K to collect a pending bonus at base).
- Prototype weapon terminals in the dungeon.

**Interface and options**
- Redesigned main menu with Continue, Settings, Controls and Quit.
- Settings for master, music, effects, ambient and interface volume, fullscreen or windowed mode, resolution, VSync, frame rate limit, interface size, camera smoothing, screen shake and reduced effects. Settings are also available from the pause menu.
- Controls screen listing every key.
- Languages: English and Slovak.
- Inventory with 24 slots, stack limits, rarity colours and item descriptions.
- Saving: automatic checkpoints at base, quick save with F5, and backups.
- New sound effects, plus combat effects such as hit flashes, screen shake and a dash trail.

**Platforms**
- Native Linux (x86_64) build.

## Changed

- **Factory weapons:** you now research a weapon plan at the Assembler (F). A terminal in the dungeon then hands you that weapon for one expedition.
- **Hunger** no longer drains at your base, and you can't starve there. In the dungeon it still drains at 0.4 per second.
- **Weapon upgrades** are now limited to 5 per game, each giving +3 damage. Before, there was no limit.
- **Boss chests** always contain a Weapon Upgrade or an Armor Upgrade.
- **Stack sizes:**

  | Item | Old | New |
  | --- | ---: | ---: |
  | Iron, Scrap, Wood | 999 | 50 |
  | Crystal, Metal Plate, Weapon Part, Armor Plate | 999 | 25 |
  | Health Potion | 20 | 10 |
  | Weapon Upgrade, Armor Upgrade | 10 | 5 |
  | Scrap Shotgun, Crystal Rifle, Furnace Cannon | 99 | 1 |

- **Forge Heart boss:**

  | | Old | New |
  | --- | ---: | ---: |
  | Health | 220 | 275 |
  | Bullet damage | 8 | 9 |
  | Bullet speed | 5.7 | 6.5 |

## Fixed

- A full backpack no longer destroys items. Pickups stay on the ground, finished products stay in the machine, and storage withdrawals are refused.
- Crafting only uses materials if the result fits in your backpack.
- Chest rewards no longer spawn inside walls, and chests can't be opened twice.
- Temporary shield buffs no longer interfere with armor upgrades.

## Known issues and not yet finished

- Crystal Shards, Charged Crystals, Ancient Circuits and Unstable Cores can be collected, but can't be used for crafting yet. They will get a use in a future update.
- Upgrade station levels may reset when you restart the game.
- The Forge Heart boss can appear much smaller than intended.
- Yellow strips can appear at the edges of the screen in the base.
- The Linux build is new and has had less testing than the Windows build.