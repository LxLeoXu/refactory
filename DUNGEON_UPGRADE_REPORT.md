# Dungeon V4 a príprava factory

Dokončenie: 11. november 2026.

## Nové miestnosti

- **Trap room:** osem časovaných pascí; sivá = bezpečné, žltá = výstraha, červená = aktívna pasca. Pasce sa spúšťajú až po vstupe do miestnosti. Dvere zostávajú otvorené a odmena je v rohu miestnosti.
- **Maze room:** procedurálne bludisko s prepojenými priechodmi a prístupnými vstupmi. Chodby sú široké najmenej 2 jednotky pre súčasný player collider. Odmena uprednostňuje slepú uličku, truhlica neblokuje chodbu a loot zostáva v bunke odmeny.
- Pri štandardných 10 miestnostiach je garantovaný jeden Trap a jeden Maze; menšie dungeony alebo vypnuté voľby môžu mať menej typov. Nové traversal miestnosti nemajú nepriateľov, keďže existujúca AI nemá vyhľadávanie cesty cez bludisko.

## Generovanie a prechod zo základne

Generator vytvára presný počet prepojených miestností bez cyklov a umiestňuje bossa do najhlbšej miestnosti. Zadaný seed umožňuje zopakovať rozloženie. Náhodnosť počas generovania nemení zvyšok herného random streamu (náhodný seed=0 spotrebuje jeden náhodný výber).

Miestnosti v spoločnom riadku/stĺpci naďalej zdieľajú rozmery, takže dvere lícujú aj pri väčšom bludisku. Nepriatelia preskakujú chýbajúce prefab referencie a hľadajú miesto mimo pevných colliderov a hráča; ak voľné miesto nenájdu, spawn sa vynechá.

RunManager si nájde generator už v Awake. Dungeon preto čaká na tlačidlo výpravy namiesto predčasného generovania v základni. Pri chýbajúcom odkaze doplní generatoru hráča a kameru. Pri návrate okamžite vypne staré miestnosti pred ich odstránením.

## Nastavenia dungeonu

`Assets/Resources/DungeonContentProfile.asset`

V Inspectore možno vypnúť nové typy, nastaviť ich váhy, rozmery bludiska, šírku chodieb, časovanie a damage pascí, farby a sprite stien. Váhy ovplyvňujú dodatočné miestnosti po garantovaných typoch. Každý DungeonGenerator môže mať vlastný Content Profile; bez odkazu použije tento predvolený asset.

## Základ pre factory redizajn

- Profil: `Assets/_Project/Settings/FactoryLayout_Default.asset`.
- Náhľad: `Assets/_Project/Prefabs/FactoryLayoutPrototype.prefab`.
- Obsahuje pôdorys 28×18, centrálnu uličku a pomenované zóny smelting, assembly, upgrades, storage a expedition; samostatný spawn bod.
- Prefab otvor dvojklikom v Project okne. Profil upravuj v Inspectore a na komponente FactoryLayoutAuthoring použi **Rebuild Factory Layout Preview**.
- Sloty majú stabilné ID, rozmery, pozíciu, rolu a voliteľný odkaz na budúci machine prefab. Sú pripravené pre neskoršie umiestňovanie strojov, upgrady a ukladanie rozloženia.
- Je to návrhový základ, nie hotový nový výrobný systém. Existujúca základňa, recepty a stroje v LevelScene zostávajú zachované. Preview nespúšťa produkciu a nenahrádza existujúce stroje.

## Overenie

Výsledky sú v DUNGEON_UPGRADE_VALIDATION.txt a DUNGEON_PLAYTEST.txt. Editorové testy možno zopakovať cez **Tools > REFACTORY > Dungeon V4 > Validate layouts and content**.

Pred úpravami vznikla záloha `refactory-before-dungeon-v03.zip`. Zmeny nie sú commitnuté. Kompletný standalone build, dlhodobý balancing a celé dokončenie výpravy/bossa zostávajú na manuálny test.

## Výsledky dokončeného testovania

- 500 prípadov rozloženia dungeonu a 300 bludísk prešlo.
- Play Mode prešiel: štart v základni, výprava, teleport hráča, 10 miestností, všetky tri fázy pascí a skutočné poškodenie stojaceho hráča.
- Test potvrdil odmenu v trap room, vstup do maze room, neblokujúcu truhlicu a aspoň dva loot dropy v priechodnej bunke.
- Bojová miestnosť spawnovala platných nepriateľov aj napriek starým chýbajúcim odkazom v prefaboch.
- Opravený problém so stojacim hráčom na pasci: namiesto závislosti od OnTriggerStay sa používajú kontakty Enter/Exit a kontrola poškodenia počas aktívnej fázy.
- Jednorazový Play Mode testovací spúšťač bol odstránený z Assets; jeho zdroj je archivovaný v CleanupEvidence.
- Pôvodné poškodené referencie sú stále uvedené v PROJECT_CLEANUP_VALIDATION.txt; tento update ich nezamieňa za plne opravený projekt.

## Zmenené a nové súbory

- `Assets/Editor/DungeonUpgradeTools.cs`
- `Assets/Resources/DungeonContentProfile.asset`
- `Assets/_Project/Prefabs/FactoryLayoutPrototype.prefab`
- `Assets/_Project/Scripts/Core/RunManager.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonBalanceAndDetails.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonContentProfile.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonGenerator.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonLayout.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonMazeLayout.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonRoomContent.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonRoomExtras.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonSpikeTrap.cs`
- `Assets/_Project/Scripts/Dungeon/LootChest.cs`
- `Assets/_Project/Scripts/Dungeon/Room.cs`
- `Assets/_Project/Scripts/Factory/FactoryLayoutAuthoring.cs`
- `Assets/_Project/Scripts/Factory/FactoryLayoutDefinition.cs`
- `Assets/_Project/Settings/FactoryLayout_Default.asset`
