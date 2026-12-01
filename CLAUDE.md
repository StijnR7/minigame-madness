# Afspraken voor Claude (en andere AI-assistenten)

Dit is een schoolproject van scholieren. Meerdere mensen werken eraan, elk met hun eigen Claude.
Lees eerst `README.md` (architectuur, protocol, teststappen, changelog).

## Altijd doen
- **Werk bij élke wijziging `README.md` bij**: voeg bovenaan de **Changelog** een regel toe met *wat* er veranderd is en *waarom* (datum erbij). Pas ook "Status & TODO", de mappenstructuur of het protocol aan als die veranderen. Zo weten de anderen (en hun Claude) wat er gebeurd is.
- Houd code simpel en leesbaar, met korte comments in het **Nederlands**. Leg keuzes kort uit (de makers zijn scholieren).
- Vraag het eerst als iets onduidelijk is of als je een grote beslissing neemt (nieuwe library, ander protocol, andere Unity-versie).
- **UI-stijl = "1B Arcade-chaos"** (scheve panelen, dikke rand + harde schaduw `#1E1433`, knallen, ruitjes, strepen, Fredoka). Gebruik `Hud.Panel` / `Hud.TextPanel` / `Hud.Burst` / `Hud.Diamond` en de kleuren in `Hud` (geen losse kleuren verzinnen). Telefoon: zelfde stijl in `controller.html`.
- **Art**: komt uit `art/` (SVG via `generate.js`, PNG voor Unity via `cd art && npm run build`). Pas nooit de PNG's in `Assets/Resources/Art` of `server/public/skins` met de hand aan. Gebruik in code `Art.SpawnPlayer` / `SpawnRider` / `SpawnArt` en roep `Avatar()` aan in minigames. Geen nieuwe art verzinnen tenzij daarom gevraagd wordt.

## Belangrijke afspraken in de code
- Unity praat standaard met de online server (`Config.OnlineServerUrl`). Spelers hoeven dus niet op hetzelfde wifi. Lokaal testen: `-server ws://localhost:<poort>`.
- Unity-versie: **6000.2.3f1**. Alles wordt in code opgebouwd (geen prefabs); `GameBootstrap` start het spel bij Play.
- Berichtformaat: één `Msg`-klasse (JsonUtility). Nieuw veld nodig? Voeg het toe aan `Msg.cs` én documenteer het in de protocol-tabel in de README.
- Spelerkleuren staan in `PlayerInfo.cs` én `server/public/controller.html` — houd ze gelijk.
- Nieuwe minigame: erf van `Minigame`, zet hem in `GameManager.Playlist` (stappen in README).
- Commit nooit `Library/`, `Builds/`, `node_modules/` (staat in `.gitignore`). Commit wél de `.meta`-bestanden.

## Testen voordat je klaar bent
- Server: `cd server && npm test` (lokaal). Server-wijziging gepusht? Render deployt automatisch; daarna `npm run test:online`.
- Unity compileren zonder editor-venster: `Unity.exe -batchmode -quit -projectPath unity/MinigameMadness -executeMethod ProjectSetup.BuildWindows -logFile build.log` en zoek naar `error CS`.
- Heel spel met bots: `node server/test/fake-phones.js 3 3998` en dan `unity/MinigameMadness/Builds/Windows/MinigameMadness.exe -server ws://localhost:3998 -autostart -screenshots <map> -screen-fullscreen 0 -logFile player.log`. Check de log op exceptions en bekijk de screenshots.
