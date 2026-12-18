# REFACTORY v0.4.0-rc.1 balancing

Day 17 retained the existing values. The isolated tests cover production and conservation. Live expedition durations, resource yields per minute and combat difficulty still require Unity measurements before tuning.

| Food | Hunger restored | Health restored | Extra time at 0.4 hunger/s |
| --- | ---: | ---: | ---: |
| Canned Food | 25 | 0 | 62.5 s |
| Energy Bar | 18 | 3 | 45 s |
| Mushroom | 8 | 0 | 20 s |
| Food Ration | 45 | 5 | 112.5 s |
| Nutrient Pack | 65 | 15 | 162.5 s |

The reference player has 100 hunger and 250 seconds to starvation at the default dungeon drain without food or upgrades. Starvation deals 2 HP/s. Base hunger and starvation multipliers default to zero. Actual food benefit is capped by missing hunger and health.

| Area | Original and retained values or policy | Evidence and remaining balance check |
| --- | --- | --- |
| Hydroponics | 1 mushroom yields 3 mushrooms in 45 s or 2 biomass in 30 s. 2 biomass yields 1 nutrient gel in 60 s. | Renewable mushrooms are intentional and require a seed and power. |
| Food Processor | Mushroom to Energy Bar 15 s, biomass to Food Ration 30 s, nutrient gel to Nutrient Pack 60 s. Each batch uses two inputs. | Isolated loop delivered food to a simulated consumer. Compare first expedition loot and factory throughput in Unity. |
| Crafting and economy | The baseline plate uses 5 iron. Current loot, recipes, refinery, construction costs and refunds retain project values. | The joint fixture checked tier receipts, blocked transfers, full inventory and demolition. Measure grind and failed-expedition recovery in Unity. |
| Energy | Fuel-free generator and existing tier tables. Day 5 base output is 100 PU. Day 6 base battery is 500 EU with a 30 PU cap in each direction. | Mixed-tier fixture covered power interruptions, battery state and automatic resumption. Measure saturated scenes in Unity. |
| Research and upgrades | Existing technology prerequisites, RP costs, paid receipts and tiers. | Isolated checks covered research tree completion, insufficient power, duplicate rewards and tier gates. Compare time to each tier with actual dungeon yields. |
| Enemy, boss and dungeon rewards | Existing archetype values, spawn weights, biome scaling and Overmind phases and rewards. | Isolated tests cover roster weights, attack phases and reward logic. Measure attack dodge windows, time to kill and reward yield in both live biomes. |
