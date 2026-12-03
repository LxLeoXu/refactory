# REFACTORY v0.2.1 – Gameplay Systems Overhaul

Dátum: 14. 11. 2026. Vetva: `feature/v0.2.1-gameplay-systems`.
Implementácia je uložená v projekte. Do main sa nič nemergovalo; existujúce necommitnuté zmeny zostali zachované. Stav pred týmto zásahom je v `outputs/before-v021.zip` v pracovnom priečinku Codex.

## 1. Analyzované systémy

- PlayerController: New Input System, Rigidbody2D, dash a streľba; FactoryWeapons preberá projektily a dočasné factory prototypy.
- PlayerStats/PlayerBuffs/PlayerItemUse: HP, hlad, pancier, dočasné bonusy a spotrebné upgrady.
- Inventory/ItemDatabase: serializovaný zoznam ID a JSON katalóg; BaseStorageChest je samostatný sklad.
- CraftingSystem/FactoryMachine/FactoryWeaponForge: JSON recepty, časovaná výroba a existujúci trvalý výskum prototypov cez PlayerPrefs.
- DungeonGenerator/Room/Extras: generované miestnosti, dvere, nepriatelia, truhlice, trap/maze obsah.
- Enemy/GJForgeHeartBoss: bežná AI, zásahy, dva bossové vzory a fázy.
- HUD/RefactoryUILayout: existujúca IMGUI vrstva; MainMenu/PlayerHUD/PauseMenu používajú aj Canvas/TMP. RefactoryPauseMenuV2 je samostatná IMGUI pauza.
- GJGameMusic: existujúci singleton, crossfade a výber base/dungeon/boss podľa RunManagera.
- RunManager: inventár pri vstupe, strata časti nového lootu pri smrti, návrat na základňu. Hlavné scény MainMenu a LevelScene.

## 2. Vylepšené systémy

### Inventár
24 slotov, maximálne veľkosti stackov, spočítanie predmetov cez viac stackov a bezpečné odoberanie. Staré nadmerné stacky sa rozdelia bez zmazania predmetov; ak prekročia kapacitu, zostanú zachované. Nové predmety už kapacitu neprekročia.

Pickup prijme iba množstvo, ktoré sa zmestí. Zvyšok ostáva na zemi a môže sa zobrať po uvoľnení miesta. Výber zo skladu zachová neprevzatý zvyšok. `TryAddItem` vracia prijaté množstvo. Pôvodné `AddItem`, `RemoveItem`, `GetItemCount` a serializované `items` ostali kompatibilné; herní producenti odmien už používajú bezpečné API.

### Crafting/factory
Spoločný RecipeRules kontroluje identifikátory, kladné množstvá, duplicitné ingrediencie aj integer overflow. Crafting najprv simuluje celé odobratie a vloženie výsledku, až potom potvrdí jedinú zmenu inventára. Pri nedostatku miesta alebo surovín sa nič nespotrebuje.

Výskum prototypov potrebuje iba miesto na vstupné suroviny, nie na neexistujúci fyzický výsledok. Hotová výroba ostane v stroji, ak je batoh plný. Recepty a existujúce výrobné reťazce zostali zachované.

### Loot/progres
Nový Boss tier je pridaný na koniec enumu, aby sa neposunuli staré serializované hodnoty. Bossova truhlica garantuje prvé vylepšenie zbrane alebo panciera. Pôvodné E, prefaby a zatvorený/otvorený sprite zostali zachované. Otvorenie kontroluje živého hráča, dosah, steny, modal/pauzu a jednorazovosť. Rozptyl odmien rešpektuje pevné prekážky.

Weapon upgrade: +3 damage, najviac 5 použití v aktuálnej hre. Armor upgrade: +10 percentuálnych bodov, základná ochrana najviac 50 %. Dočasný štít sa pri kontrole základného panciera nezapočítava; jeho skončenie nezmaže trvalejšie vylepšenie. Nebol pridaný nový permanentný save systém.

RunManager spracúva každé item ID pri strate lootu iba raz, aj keď má viac stackov. Zásoby vlastnené pred výpravou ostávajú zachované.

## 3. Nové funkcie a UI

- Katalóg 13 existujúcich predmetov má popisy, kategórie a rarity. Maximálne stacky: základné materiály 50, spracované materiály/kryštál 25, elixíry 10, upgrady 5, zbrane 1.
- Voliteľné ScriptableObject `ItemDefinition` v `Resources/ItemDefinitions` dokážu rozšíriť/prekryť JSON podľa rovnakého ID; žiadny externý runtime balík.
- Inventár má výber kliknutím, popis, rarity farbu, množstvo/limit a sloty.
- HUD ukazuje pancier, nízke HP/hlad a najviac tri krátke oznámenia o loote, craftení či vyčistení miestnosti.
- Klikanie v inventári nespúšťa streľbu. Otvorené modálne menu blokuje pohyb, dash, streľbu a používanie predmetov podľa existujúcej UI vrstvy.
- Bežní nepriatelia krátko bliknú pri zásahu, bez nových častíc či textúr.
- MainMenu a LevelScene CanvasScaler majú referenciu 1920×1080. Existujúci IMGUI HUD zostáva na spoločnej logickej mriežke a škáluje sa podľa obrazovky.
- MainMenu má zjednotené veľkosti tlačidiel, centrované nastavenia, čitateľnejšie ovládanie a upravené pozície.
- Obrazovka Controls dočasne deaktivuje iba aktívne raycastery vlastnej scény a pri zatvorení/OnDisable ich obnoví. Canvas/TMP objekty sa kvôli prepínaniu UI neničia.
- PlayerHUD odoberá event listenery pri deaktivácii a znova ich pripája pri aktivácii; MainMenu odoberá listener hlasitosti pri zničení. PauseMenu používa konfigurovaný názov menu scény.

## 4. Zmenené súbory

- `Assets/Resources/items.json`
- `Assets/Scenes/LevelScene.unity`
- `Assets/Scenes/MainMenu.unity`
- `Assets/_Project/Scripts/Core/RunManager.cs`
- `Assets/_Project/Scripts/Crafting/CraftingSystem.cs`
- `Assets/_Project/Scripts/Crafting/FactoryWeaponForge.cs`
- `Assets/_Project/Scripts/Crafting/FactoryWeapons.cs`
- `Assets/_Project/Scripts/Dungeon/DungeonRoomExtras.cs`
- `Assets/_Project/Scripts/Dungeon/LootChest.cs`
- `Assets/_Project/Scripts/Dungeon/Room.cs`
- `Assets/_Project/Scripts/Enemies/Enemy.cs`
- `Assets/_Project/Scripts/Factory/FactoryMachine.cs`
- `Assets/_Project/Scripts/Inventory/BaseStorageChest.cs`
- `Assets/_Project/Scripts/Inventory/Inventory1.cs`
- `Assets/_Project/Scripts/Inventory/ItemDatabase.cs`
- `Assets/_Project/Scripts/Inventory/ItemPickup.cs`
- `Assets/_Project/Scripts/Inventory/PlayerItemUse.cs`
- `Assets/_Project/Scripts/Player/PlayerBuffs.cs`
- `Assets/_Project/Scripts/Player/PlayerController.cs`
- `Assets/_Project/Scripts/UI/CraftingUI.cs`
- `Assets/_Project/Scripts/UI/HUD.cs`
- `Assets/_Project/Scripts/UI/MainMenu.cs`
- `Assets/_Project/Scripts/UI/MainMenuControlsPanel.cs`
- `Assets/_Project/Scripts/UI/PauseMenu.cs`
- `Assets/_Project/Scripts/UI/PlayerHUD.cs`

Nové skripty:

- `Assets/_Project/Scripts/Crafting/RecipeRules.cs`
- `Assets/_Project/Scripts/Inventory/ItemDefinition.cs`
- `Assets/_Project/Scripts/UI/GameplayFeedback.cs`

## 5. Overenie a známe obmedzenia

**PASS – kompilácia:** aktuálne runtime C# zdroje cez Roslyn proti Unity 6.3 managed referenciám, bez chýb a warningov.

**PASS – jadro:** 30 040 assertions; 5 000 náhodných pridávaní/odoberaní, zachovanie množstva, stack/capacity limity, migrácia starých stackov, 9 skutočných JSON receptov, agregovanie duplicitných ingrediencií, rollback pri plnom batohu, výskum a odmietnutie opakovaného výskumu. Testuje sa reálny zdrojový kód; Unity služby sú stubované. Nejde o Play Mode test.

**PASS – dáta:** 13 jedinečných predmetov, 9 validných receptov. Všetkých 83 pôvodných `.meta` súborov v zálohovanom rozsahu je nezmenených. Serializované object IDs a GUID referencie oboch upravených scén zostali zachované. `git diff --check` prešiel.

**Referenčná kontrola:** 52 scene/prefab súborov; jeden starší chýbajúci script GUID v test.unity, uvedený nižšie. Aktívne MainMenu/LevelScene nemajú v tomto scane nevyriešený script GUID.

**NEVYKONANÉ – Unity Play Mode a vizuálna kontrola:** editor sa nepodarilo spustiť priamo, cez Start-Process ani desktopový launcher; bez nového okna/logu. Preto nie sú potvrdené runtime interakcie, vykreslenie na rôznych rozlíšeniach, scény, zvuk ani TMP/raycaster výnimky. Statická kontrola nenahrádza import a otvorenie scény v Unity. Integračný test je archivovaný mimo Assets v `CleanupEvidence/V021PlayProbe.cs.txt`; automatický spúšťací marker je odstránený z koreňa projektu.

Inventár a výroba stále nemajú kompletné uloženie naprieč vypnutím hry. Existujúci PlayerPrefs výskum zostal zachovaný. Nové upgrady sa neserializujú do permanentného profilu. Výber položiek je teraz myšou; plné gamepadové navigovanie inventára zostáva ďalší krok. IMGUI HUD nebol prestavaný na kompletný TMP Canvas.

## 6. Zostávajúce chyby / riziká

- `Assets/Scenes/test.unity` obsahuje starý chýbajúci `GJPixelArtRuntime`, GUID `0c13aa492f70a854d9bb024e3c2ba5cd`. Je zdokumentovaný už v pôvodných cleanup validáciách. Zdroj skriptu v Assets nie je; nebol nahradený prázdnou náhradou ani potichu odstránený. Hlavná hra používa LevelScene.
- Hlásené výnimky zničeného TextMeshPro/GraphicRaycaster sa v dostupnom logu nereprodukovali. Opravené boli konkrétne lifecycle/input problémy, nie pridané catch bloky skrývajúce chyby. Vyžaduje sa runtime roundtrip test.
- Nové rozloženie menu a HUD je zatiaľ bez vizuálneho QA v editore. Treba overiť malé rozlíšenia, zalamovanie a kombináciu ďalších panelov.
- Statické metódy inventára počítajú s tým, že ostatné systémy nebudú meniť `items` priamo; zoznam zostal verejný kvôli spätnej kompatibilite. Noví producenti majú používať TryAddItem/TryExchange.

## 7. Manuálny testovací postup

1. Otvor projekt v Unity 6000.3.26f1, počkaj na import, skontroluj Console. LevelScene spusti z MainMenu.
2. Pri 1920×1080, 1280×720 a 2560×1440 over HP/hlad/pancier, inventár, detaily, factory HUD a boss panel. TAB otvorí/skryje inventár; kliknutie na predmet nesmie vystreliť.
3. Naplň batoh (v Inspectore možno znížiť capacity na 2). Zober viac než 50 iron: vytvoria sa stacky. Nezmestený pickup zostane na zemi. Uvoľni miesto a zober zvyšok.
4. Craftuj 5 iron → metal_plate. Pri chýbajúcich surovinách ani pri plnom výslednom batohu nesmie nič ubudnúť. Over aj prípad, keď spotrebovanie posledného stacku uvoľní slot na výsledok.
5. Spusti výrobu, naplň batoh, skús prevziať hotový predmet. Musí zostať v stroji. Uvoľni miesto, prevezmi ho raz. Rovnaký test sprav pri výbere zo skladu.
6. Otvor truhlicu cez E, sleduj zmenu sprite, množstvo odmien a opakované E. Neskúšaj otvárať cez stenu; nemá to fungovať. Plný batoh nesmie zmazať loot.
7. Použi potion pri plnom a zníženom HP. Aplikuj 5 weapon upgradov a ďalší nesmie ubudnúť. Aplikuj armor počas Shield buffu a over základ 50 % po skončení buffu.
8. Spusti niekoľko výprav: skontroluj priechody/maze, trap nepriateľov a ich imunitu, oba bossové vzory, vyčistenie miestnosti, garantovaný boss upgrade a návrat.
9. Zomri s viacerými stackmi jedného ID: strata nového lootu sa musí vypočítať raz; zásoby pred výpravou ostanú.
10. Otvor crafting/storage/forge a stláč pohyb, dash, streľbu, 1–3 a E. Žiadny skrytý gameplay vstup nesmie pretekať. ESC pauza → pokračovať musí obnoviť pohyb.
11. Pauza → MainMenu → Play opakuj aspoň trikrát. Otvor/zavri Settings a Controls, posuň hlasitosť, sleduj Console: žiadny MissingReferenceException, zničený TMP/raycaster ani duplicitný AudioSource/music manager.
12. Over factory research, jednorazové odpočítanie surovín, výdaj prototypu, návrat pôvodnej zbrane po smrti/návrate a zachovanie plánu.

## 8. Odporúčané ďalšie kroky

Dokončiť vyššie uvedený Play Mode/visual QA pred itch.io buildom. Následne vyvážiť kapacitu/stacky a odmeny podľa reálneho hrania; rozhodnúť o obnove alebo vyradení starého GJPixelArtRuntime v testovacej scéne; až potom plánovať plné ukladanie inventára, navigáciu gamepadom a postupný prechod IMGUI panelov na TMP Canvas.
