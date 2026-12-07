# 🎮 Minigame Madness

Lokale party game voor max 4 spelers (schoolproject, doelgroep 15-16 jaar).
De game draait in **Unity** op een groot scherm; spelers scannen een **QR-code** en gebruiken hun **telefoon als controller** (gewone webpagina, geen app).
Korte minigames (30-60 sec) achter elkaar, punten na elke game, podium aan het eind. Focus: snel, veel juice (screenshake, popups, trillen, geluid).

> **Art:** de dieren, karts, bumpers, arena en achtergrond komen uit `art/` (van Andy) en staan als PNG in Unity. Speelvelden (baan, platforms, obstakels) en geluid zijn nog simpel/uit code. Zie [Art](#art).

---

## Inhoud
1. [Hoe het werkt](#hoe-het-werkt)
2. [Mappenstructuur](#mappenstructuur)
3. [Installeren](#installeren)
4. [Testen](#testen)
5. [Online zetten (Render)](#online-zetten-render)
6. [Nieuwe minigame maken](#nieuwe-minigame-maken)
7. [Berichten (protocol)](#berichten-protocol)
8. [Art](#art)
9. [Status & TODO](#status--todo)
10. [Changelog](#changelog)

---

## Hoe het werkt

```
[Telefoon 1-4 (HTML/JS)] ⇄ WebSocket ⇄ [Node.js relay server] ⇄ WebSocket ⇄ [Unity host]
```

- **Server** (`server/`): Node.js met `express` + `ws`. Serveert de controller-pagina, maakt kamers met een 4-letter code, stuurt berichten door. Maakt ook de QR-code (`/qr.png?room=CODE`). Doet zelf géén game-logica.
- **Controller** (`server/public/controller.html`): één HTML-bestand, **liggend** (landscape). Toont layouts (`wait`, `skins`, `button`, `joystick`, `joystick2`, `buttons4`, `gyro`) die Unity kiest; Unity kan ook de tekst op de knoppen zetten. In de lobby kies je met `skins` je dier. Rechtsboven staat je ping.
- **Unity** (`unity/MinigameMadness/`): de echte game. `PartyServer` praat met de server, `GameManager` regelt lobby → minigames → podium.

**Waarom een server online?** Telefoons en PC hoeven **niet op hetzelfde wifi** te zitten: een telefoon op 4G/5G of een ander netwerk werkt ook, want iedereen praat met de server op internet (`wss://minigame-madness-06au.onrender.com`). Schoolwifi blokkeert vaak verkeer tussen apparaten, maar dit omzeilt dat.

**Waarom geen Bluetooth?** Op iPhones kan een website geen Bluetooth gebruiken (geen Web Bluetooth in Safari), op Android moet de PC zich als Bluetooth-apparaat voordoen (lastig in Unity) en moet elke telefoon apart koppelen. Dan zou je een echte app nodig hebben; via internet werkt het met alleen een QR-code.

**Waarom maakt de server de QR-code (en niet ZXing in Unity)?** Dan hoeft Unity geen extra DLL te hebben; Unity downloadt gewoon een plaatje. Minder gedoe.

## Minigames

Per potje: **3 Actie + 1 Party + 1 Brein**, willekeurig gekozen en geschud (`GameManager.PerRound`). Zo is een potje vooral actie, met af en toe iets om na te denken.

| Game | Soort | Controller | Hoe |
|---|---|---|---|
| **Kart Race** | Actie | joystick + BOOST | Wijs waar je heen wilt; 3 rondjes over een ovaal. Gele pijlen = boost, gras remt, afsnijden telt niet |
| **Parkour Run** | Actie | button (SPRING) | Je rent vanzelf; spring (2x) over blokken, muren en gaten. Sneller naarmate de tijd loopt. Verste afstand wint |
| **Blob Voetbal** | Actie (team) | joystick + SCHIET | 1v1 (2 spelers) of 2v2 (4). Dash + bal raken = hard schot. Eerste met 3 goals, anders na 60 sec wie voorstaat, gelijk = golden goal |
| **Tank Battle** | Actie (team) | joystick2 (SCHILD + SCHIET) | 1v1, 1v1v1 (3 spelers) of 2v2. Kogels stuiteren 2x, schild kaatst terug, 3 hartjes, power-ups (dubbel, turbo, hart). Laatste team over wint |
| **Kleur Vloer** | Actie | joystick + SPRINT | Veld van 10x5 kleurvlakken (elke kleur eigen icoon). Er verschijnt een kleur: ga erop staan voor de tijd op is, de rest valt weg. Elke ronde minder tijd en meer kleuren. Geen botsingen. Laatste die staat wint |
| **Monster Truck** | Actie | joystick + TOETER | Ram anderen met je voorkant: onderdelen vliegen eraf. Alles eraf = wiel; wiel geraakt = KAPOT (+3 voor de ander), na 3 sec terug aan een parachute. Gereedschapskist, inhaal-bonus |
| **Alien Invasie** | Actie | joystick (vizier) + SCHIET | Aliens komen omhoog achter heuvels, hooi en hek. Eerste die raakt krijgt hem: alien +1, bonus +3, mens -2 |
| **Blob Brawl** | Actie | joystick2 (SPRING + SLA) | Vechten op platforms. Meer schade % = verder wegvliegen. Van het scherm = leven kwijt, 3 levens |
| **Tap Race** | Party | button | Tik zo snel je kan, eerste bij de finish wint |
| **Quick Draw** | Party | button | Wacht op NU!, dan tikken. Te vroeg = af. 3 rondes |
| **Bumper Arena** | Actie | joystick + dash | Duw elkaar uit een krimpende arena |
| **Hete Aardappel** | Party | button | Tik om de bom door te gooien; geheime lont; ontploft hij bij jou = af |
| **Kleur Chaos** | Brein | buttons4 | Woord "ROOD" in blauwe letters → druk BLAUW. Snelste goede +3/+2/+1, fout −1 |
| **Memory Flash** | Brein | buttons4 | Onthoud de flitsende kleuren, tik ze na. Elke ronde 1 langer. Fout = af |
| **Munten Jacht** | Actie | joystick + dash | Verzamel munten (goud = 5). Dash tegen iemand: hij verliest 2 munten |
| **Ballon Blazen** | Party | button | Tik = groter = meer punten, maar geheime grens = KNAL (0). 3 rondes, durf je? |

## Mappenstructuur

```
server/
  server.js              relay server (kamers, doorsturen, QR)
  public/controller.html telefoon-controller
  public/host-test.html  nep-Unity in de browser, om server+controller te testen
  test/smoke-test.js     automatische servertest (npm test)
  test/fake-phones.js    nep-telefoons (bots) om Unity zonder telefoons te testen
unity/MinigameMadness/   Unity 6 project (6000.2.3f1)
  Assets/Scenes/Main.unity       de game (alleen een camera; de rest wordt in code gemaakt)
  Assets/Scenes/TestInput.unity  testscène die alle input logt
  Assets/Scripts/Net/            PartyServer, Msg, Config (server-URL)
  Assets/Scripts/Core/           GameManager, Minigame (basisklasse), Lobby, Screens, PlayerInfo, GameBootstrap
  Assets/Scripts/UI/             Hud (UI uit code + arcade-panelen), UiFx (Skew/Spin/Wobble/Pulse/Bob), StripeBackground,
                                 Popup, Juice (shake+geluid), Punchable, Art (plaatjes, dieren, gezichten)
  Assets/Resources/Fonts/        Fredoka-Bold.ttf (+ OFL-licentie)
  Assets/Resources/Art/          PNG's van alle art (gemaakt door art/tools/export-png.js, niet met de hand aanpassen)
  Assets/Editor/ArtImporter.cs   zet die PNG's automatisch goed (sprite, 1 unit breed)
  Assets/Scripts/Minigames/      11 minigames (zie "Minigames" hieronder)
  Assets/Scripts/Test/           PartyInputLogger, AutoTest
  Assets/Editor/ProjectSetup.cs  menu "Minigame Madness" (scenes maken, Windows build)
art/
  stijlgids.html         art style guide (palet, dieren, objecten, stijlregels) — open via een lokale server
  tools/generate.js      maakt alle SVG's: `node art/tools/generate.js` (kleuren staan bovenin)
  tools/export-png.js    zet de SVG's om naar PNG's voor Unity
  svg/                   gegenereerde SVG's + palet.json
server/public/fonts/     Fredoka.ttf voor de telefoon (+ OFL-licentie)
server/public/skins/     skin-plaatjes voor de telefoon (ook gemaakt door art/tools/generate.js, niet met de hand aanpassen)
render.yaml              config om de server op Render te hosten
CLAUDE.md                afspraken voor AI-assistenten (Claude) die aan dit project werken
```

**Waarom alles in code (geen prefabs)?** Zo kunnen meerdere mensen tegelijk werken zonder merge-conflicten in scènes, en is alles makkelijk te lezen. `GameBootstrap` maakt bij Play automatisch `PartyServer` + `GameManager` aan (behalve als de scène zelf al een `PartyServer` heeft, zoals `TestInput`).

## Snel spelen

**Zonder Unity:** download de nieuwste `MinigameMadness-Windows.zip` bij [Releases](https://github.com/StijnR7/minigame-madness/releases), pak uit en dubbelklik `MinigameMadness.exe`.

**Nieuwe release maken** (na een update): bouw de game (`Start Minigame Madness.bat` of menu *Build Windows*), zip de map `unity/MinigameMadness/Builds/Windows` en zet hem online met
`gh release create v0.X MinigameMadness-Windows.zip --title "..." --notes "..."`. De .exe staat bewust niet in de repo zelf (te groot, en `Builds/` staat in `.gitignore`).

**Met de code (voor het team):**

Dubbelklik op **`Start Minigame Madness.bat`** (in de hoofdmap van de repo). Dat:
1. maakt de online server wakker (wacht tot hij reageert),
2. bouwt de game als hij nog niet gebouwd is (eenmalig, een paar minuten; Unity 6000.2.3f1 moet geïnstalleerd zijn),
3. start de game volledig scherm.

Tip: rechtermuisklik op het bestand → *Snelkoppeling maken* en zet die op je bureaublad.

## Installeren

Nodig: [Node.js](https://nodejs.org) 18+, Unity Hub met **Unity 6000.2.3f1**, Git.

```bash
git clone <repo-url>
cd minigame-madness/server
npm install
```

Unity: Unity Hub → *Add* → kies de map `unity/MinigameMadness`. De eerste keer openen duurt even (packages worden gedownload, o.a. NativeWebSocket via Git).

## Testen

### Stap 1: server + controller (zonder Unity)
```bash
cd server
npm test          # automatische test: kamers, max 4 spelers, doorsturen, disconnects
npm start         # server op http://localhost:3000
```
1. Open `http://localhost:3000/host-test.html` → je krijgt een kamercode (deze pagina doet alsof hij Unity is).
2. Open de link eronder (`/controller.html?room=XXXX`) in een paar andere tabs → vul namen in.
3. Klik in de test-host op layouts (button/joystick/...) en kijk of de input in het log verschijnt.

Tip: in Chrome DevTools (F12) → device toolbar kun je een telefoon nadoen.

> **Let op:** Unity gebruikt standaard de **online** server (`Config.OnlineServerUrl`). Voor stap 2/3 met je lokale server: zet in `Assets/Scripts/Net/Config.cs` `DefaultServerUrl = LocalServerUrl`, of start een build met `-server ws://localhost:3000`. Of sla `npm start` over en test gewoon tegen de online server.

### Stap 2: Unity ontvangt input
1. `npm start` in `server/`.
2. Open in Unity de scène `Assets/Scenes/TestInput.unity` en druk op Play.
3. De link staat linksboven; open hem in browsertabs. Alle input wordt gelogd. Toetsen 1-5 = layout wisselen, V = trillen, F = feedback.

### Stap 3: het hele spel
1. `npm start` in `server/`.
2. Open `Assets/Scenes/Main.unity`, druk op Play.
3. Open de link uit de lobby in een paar browsertabs (of scan de QR, maar met een lokale server moet de telefoon dan op hetzelfde wifi zitten).
4. Druk op **spatie** om te starten.

### Testen met echte telefoons (school, thuis, 4G)
Gewoon Unity op Play drukken: de standaard is de online server. Scan de QR-code, klaar. Telefoons mogen op elk netwerk zitten.

### Online server checken
```bash
cd server
npm run test:online     # dezelfde test als npm test, maar tegen wss://minigame-madness-06au.onrender.com
```

### Automatische test zonder telefoons (bots)
```bash
cd server
node test/fake-phones.js 3 3998        # start een server + 3 bots die random input geven
```
Daarna Unity (of een build) starten met `-server ws://localhost:3998 -autostart -screenshots <map>` (en `-games 8` om alle minigames te spelen).
Bouwen kan via menu **Minigame Madness → Build Windows** (of batchmode: `Unity.exe -batchmode -quit -projectPath unity/MinigameMadness -executeMethod ProjectSetup.BuildWindows`).
`-only KartRace,BlobBrawl` speelt alleen die games; `-games 11` speelt ze allemaal. `-autostart` start het spel bij 2+ spelers en sluit na het podium af; `-screenshots` maakt elke 1,5 sec een screenshot. Fouten staan in het `-logFile`.

Bots tegen de online server (kamercode uit de lobby of de Unity-log):
```bash
node test/fake-phones.js 3 wss://minigame-madness-06au.onrender.com ABCD
```

## Online zetten (Render)

**Staat al online:** https://minigame-madness-06au.onrender.com (Unity gebruikt `wss://minigame-madness-06au.onrender.com`).
Render deployt automatisch opnieuw bij elke push naar `main`. Na een server-wijziging: even wachten en dan `npm run test:online`.

Zelf opnieuw opzetten (bijv. eigen account):
1. [render.com](https://render.com) → *New* → *Blueprint* → kies de repo. `render.yaml` regelt de rest (map `server`, `npm install`, `npm start`).
   (Of handmatig: *New Web Service*, Root Directory `server`, Build `npm install`, Start `npm start`.)
2. Zet de nieuwe URL in `Config.cs` → `OnlineServerUrl` (met `wss://`).

⚠️ Gratis Render-servers slapen na 15 min zonder verkeer; de eerste verbinding kan ~30-60 sec duren. Unity blijft het automatisch opnieuw proberen. Tip: open https://minigame-madness-06au.onrender.com even in je browser vóór de les.

⚠️ Achter de proxy van Render merkt de server pas **~10 sec later** dat een verbinding dicht is. Daarom sturen de controller (bij `pagehide`) en Unity (bij afsluiten) eerst zelf `{type:"leave"}`. Valt een telefoon echt weg (batterij leeg), dan duurt het dus ~10 sec voordat Unity het ziet.

## Vertraging

Een tik gaat: telefoon → server → Unity. Gemeten op 2026-12-01:
- Server in **Oregon (VS)**: **~165 ms** per tik (2x de oceaan over).
- Server in **Frankfurt** (nu): **~21 ms** per tik (gemeten vanuit Nederland).
- Opnieuw opzetten? Houd `region: frankfurt` in `render.yaml`. Render kan de regio van een bestaande service niet veranderen; dan moet je hem verwijderen en opnieuw aanmaken (*New → Blueprint*) en de nieuwe URL in `Config.OnlineServerUrl` zetten.
- Telefoon toont rechtsboven zijn ping (groen < 80 ms, geel < 180, rood erboven); de lobby toont de ping van Unity.
- In code al gedaan: knoppen reageren op `pointerdown`; joystick stuurt een verandering meteen (max 30x/sec) i.p.v. op een vaste 50 ms-timer; `PartyServer` verwerkt berichten vóór de game-scripts (`DefaultExecutionOrder(-100)`).
- Nog lager: server op je eigen PC (zelfde wifi nodig) → ~5-20 ms. Nog niet ingebouwd.

## Nieuwe minigame maken

1. Maak `Assets/Scripts/Minigames/MijnGame.cs` en erf van `Minigame` (kijk naar `TapRace.cs`, die is het simpelst).
2. Vul in: `Title`, `Instructions`, `Layout` (welke controller), `Duration`, eventueel `ButtonLabel` (tekst op de knop).
3. `Setup()`: bouw het speelveld met `Art.Spawn(...)` (parent = `transform`) en UI met `Hud.Label(ui, ...)`.
4. `OnInput(player, msg)`: reageer op `msg.action` (`tap`, `move`, `choice`, `tilt`).
5. `ScoreFor(player)`: getal, hoger = beter. Punten (100/60/30/10) worden automatisch verdeeld.
6. `EndGame()` aanroepen als het spel eerder klaar is.
7. Voeg `(typeof(MijnGame), Category.Actie)` (of `Party`/`Brein`) toe aan `GameManager.Playlist`.
8. Juice toevoegen: `Juice.Shake()`, `Juice.Play(Sound.X)`, `Punchable.Punch(transform)`, `Popup.AtWorld(...)`, `Server.Vibrate(id)`, `Server.SendFeedback(id, "tekst")`.

## Berichten (protocol)

Alles is JSON. Unity gebruikt één klasse `Msg` (velden: `type, id, name, code, action, to, layout, text, x, y, value, ms`).

| Van → naar | Bericht | Betekenis |
|---|---|---|
| Unity → server | `{type:"host"}` | maak een kamer |
| server → Unity | `{type:"room", code}` | kamercode |
| telefoon → server | `{type:"join", code, name, skin}` | meedoen; `skin` = vorige skin (onthouden), mag weg of -1 |
| server → telefoon | `{type:"welcome", id, name, skin}` | je id (1-4, bepaalt je kleur) + je skin (gevraagde als die vrij is, anders eerste vrije) |
| server → telefoon | `{type:"error", text}` | kamer vol / niet gevonden / host weg |
| server → Unity | `{type:"join", id, name, skin}` / `{type:"leave", id}` | speler komt/gaat |
| telefoon → server | `{type:"skin", value}` | andere skin kiezen (0-7). Bezet? Dan `feedback` "Die skin is al bezet!" en Unity hoort niks |
| server → Unity | `{type:"skin", id, skin}` | speler heeft een (vrije) andere skin gekozen |
| server → telefoons | `{type:"skins", taken:[{id, skin}]}` | wie welke skin heeft (na join/leave/wissel), zodat bezette skins grijs worden |
| telefoon/Unity → server | `{type:"leave"}` | ik stop (meteen opruimen, i.p.v. ~10 sec wachten op Render) |
| telefoon → Unity | `{type:"input", action:"tap", value}` | knop. `value` 0 = grote knop / DASH / knop A, 1 = knop B (joystick2) |
| telefoon → Unity | `{type:"input", action:"move", x, y}` | joystick, -1..1, y omhoog = +, ~20x/sec, 0,0 bij loslaten |
| telefoon → Unity | `{type:"input", action:"choice", value}` | buttons4, 0-3 |
| telefoon → Unity | `{type:"input", action:"tilt", x, y}` | gyro, -1..1 |
| telefoon/Unity → server → terug | `{type:"ping", x}` → `{type:"pong", x}` | vertraging meten (x = eigen tijdstempel in ms), wordt niet doorgestuurd |
| Unity → telefoon | `{type:"layout", layout, text}` | `wait` / `skins` / `button` / `joystick` / `joystick2` / `buttons4` / `gyro`. `text` = knoptekst (bijv. `"SPRING"`, bij joystick2 `"SPRING|SLA"`), leeg = standaard |
| Unity → telefoon | `{type:"vibrate", ms}` | trillen (werkt niet op iPhone) |
| Unity → telefoon | `{type:"feedback", text}` | popup-tekst op de telefoon |

`to` in een Unity-bericht: `0` = alle spelers, `1-4` = één speler. Spelerkleuren: 1 rood, 2 blauw, 3 groen, 4 geel (staan in `PlayerInfo.cs` én `controller.html`, houd ze gelijk).

**Skins** (0-7): Vos, Panda, Kikker, Pinguïn, Kat, Beer, Uil, Haai. Elk dier heeft zijn eigen kleuren; de **sjaal** heeft de kleur van je plek. **De server zorgt dat elke skin per kamer maar door één speler gekozen is.** Volgorde staat in `PlayerInfo.SkinNames`, `SKINS` in `controller.html` en `SKIN_KEYS` in `art/tools/generate.js`: houd ze gelijk.

## Art

### UI-stijl: "1B Arcade-chaos"
Gekozen uit drie ontwerpen (Stijlrichtingen). Kenmerken: **scheve panelen** (skewX -10°), **dikke rand + harde schaduw rechtsonder** in `#1E1433`, **comic-knallen** (8-puntige ster) achter titels en grote popups, **ruitjes** voor nummers, **schuivende schuine strepen** als achtergrond, font **Fredoka**. Geldt voor Unity én de telefoon.

In Unity (`Hud.cs` / `UiFx.cs`):
- `Hud.Panel(parent, kleur, anker, pos, maat, rotatie)` — scheef paneel met rand en schaduw (`ArcadePanel`, kleur wisselen met `SetColor`).
- `Hud.TextPanel(parent, "TEKST", grootte, paneelkleur, tekstkleur, anker, pos)` — paneel dat precies om de tekst past (`SetText` past de maat aan).
- `Hud.Burst(...)` comic-knal, `Hud.Diamond(...)` ruitje met tekst.
- `Hud.Label` gebruikt Fredoka met donkere rand + schaduw (`outline: false` voor donkere tekst op een licht paneel).
- Bewegen: `AddComponent<Skew>()` (scheef), `<Wobble>()`, `<Pulse>()`, `<Spin>()`, `<Bob>()` (stuiteren zoals de dieren).
- Palet staat in `Hud` (`Hud.Ink`, `Hud.Pink`, `Hud.Cyan`, `Hud.Orange`, ...).
Op de telefoon: zelfde regels in de CSS van `controller.html` (`.paneel`, `--ink`, `--scheef`).

### Plaatjes

**Art aanpassen of toevoegen:**
```bash
cd art
npm install          # eenmalig (installeert de SVG -> PNG omzetter)
npm run build        # = generate.js (SVG's maken) + export-png.js (PNG's in Unity zetten)
```
Daarna Unity openen: de PNG's in `Assets/Resources/Art` worden automatisch sprites (`Editor/ArtImporter.cs`), elk precies **1 unit breed**.

**In code (`Art.cs`):**
- `Art.SpawnPlayer(p, pos, breedte, parent, order)` — het dier van een speler (juiste skin + sjaalkleur).
- `Art.SpawnRider(p, "kart" | "bumper", pos, breedte, parent, order)` — dier in een kart/bumper. Geeft `(root, animal)`; zet physics op `root`. Het kind `Beeld` kun je spiegelen.
- `Art.SpawnArt("arena", pos, breedte, ...)` — elk ander plaatje uit `art/svg` (naam zonder .svg).
- `Art.PlayerImage(...)` — dier als UI-plaatje (lobby, tussenstand, podium).
- Gezichten: `Art.SetFace(dier, Face.Blij)` (blijft) of `Art.FlashFace(dier, Face.Geschrokken, 0.5f)` (even). Gezichten: `Normaal`, `Blij`, `Geschrokken`, `Verdrietig`.
- In een minigame: `Avatar(p, dier)` aanroepen, dan kijkt aan het eind de winnaar automatisch blij en de laatste verdrietig.
- Ontbreekt een plaatje? Dan krijg je een gekleurd vierkantje/rondje en een waarschuwing `[Art] Plaatje niet gevonden` in de console.

Nog zonder echte art: speelvelden (racebaan, platforms, parkour-blokken, munten, ballonnen, bom) en het podium-plaatje (`podium.svg` wordt nog niet gebruikt; het podium bouwt blokken met dieren erop).
- Vormpjes komen uit `Art.cs` (`Art.Square`, `Art.Circle`).
- Geluiden worden gegenereerd in `Juice.cs` (`MakeClip`). Vervang door echte `AudioClip`s (bijv. via `Resources.Load`).
- UI gebruikt het standaard Unity-font (`LegacyRuntime.ttf`) via `Hud.cs`; een eigen font kan daar op één plek.

## Status & TODO

**Klaar (en getest):**
- Server + controller (alle 5 layouts, trillen, feedback, reconnect-knop, scherm-aan-houden)
- Unity: `PartyServer`, lobby met QR, `GameManager`, tussenstand, podium met confetti
- 11 minigames (zie tabel), allemaal automatisch getest met 4 bots
- Controller liggend, met ping-meter
- Volledig potje automatisch getest met 3 en 4 bots (geen fouten)
- Server online op Render in Frankfurt (~21 ms per tik); Unity gebruikt die standaard → telefoons hoeven niet op hetzelfde wifi

**Nog te doen / ideeën:**
- Art voor speelvelden en objecten (racebaan, platforms, parkour-blokken, munten, ballonnen, bom)
- Geluid en muziek
- Testen op echte telefoons (vooral iPhone: trillen werkt daar niet, gyro vraagt toestemming)
- Volgende minigames: Balance Bridge (gyro, nog geen gyro-game!), Odd One Out, Higher or Lower, Draw It Fast
- Als de server wegvalt tijdens een potje, moeten spelers opnieuw scannen (nieuwe kamercode)

## Changelog

Nieuwste bovenaan. **Bij elke wijziging hier een regel toevoegen: wat + waarom** (zie `CLAUDE.md`).

### 2026-12-07 — Nieuwe minigame: Alien Invasie
- **Waarom:** idee + ontwerp (Alien Invasie.dc.html) met 26 nieuwe SVG's (aliens roze/cyaan/paars/bonus + geraakt, mensen boer/oma + geraakt, vizieren en laserpistolen per kleur, 3 lagen, maan, UFO, splat).
- `AlienInvasie.cs`: joystick beweegt je vizier (in jouw kleur, met naamlabel), SCHIET = laserstraal vanaf je pistool onderin naar je vizier (0,3 s tussen schoten).
- Drie rijen achter drie lagen (heuvels, hooi, hek): de laag ligt vóór de aliens van zijn rij, dus ze komen echt "erachter vandaan". Voorste rij gaat voor bij een schot.
- Eerste die raakt krijgt hem (daarna "TE LAAT!"), mis = "MIS". Alien +1, bonus-alien +3 (komt korter omhoog), mens -2 (met AU! en schudden).
- Steeds sneller: aliens komen vaker en blijven korter staan naarmate de tijd loopt (zelfde formules als het ontwerp).

### 2026-12-07 — Monster Truck: ver terugstuiteren na een botsing
- **Waarom:** na een klap bleven de trucks tegen elkaar plakken met hun snelheid erin, dus je ramde steeds dezelfde (niet leuk, en je kwam er niet uit).
- Na een botsing gaat de snelheid naar 0 en krijgen allebei een **terugstoot** (`kick`) die langzaam uitloopt: geraakte 8,5, rammer 6, gewoon tegen elkaar aan 5 (`KnockVictim/KnockAttacker/KnockBump`, `KnockDecay`).
- Daarna even **geen gas** (`StunVictim` 0,5 s, `StunAttacker` 0,35 s): de geraakte kan wegkomen, de rammer moet opnieuw aanloop nemen.
- De terugstoot kaatst ook tegen banden en autowrakken, zodat je niet tegen de rand blijft hangen.

### 2026-12-03 — Nieuwe minigame: Monster Truck Demolition
- **Waarom:** idee + ontwerp (Monster Truck.dc.html) met 62 nieuwe SVG's (trucks in 5 kapot-stadia per kleur, wiel, wrak, losse onderdelen, parachute, modderarena, banden, hellingen, autowrakken, gereedschapskist, effecten, inhaal-icoon).
- `MonsterTruck.cs`: beweging en botsingen zelf geschreven (geen physics), zodat precies te bepalen is wie raakt: je moet met je **voorkant** (richting) en genoeg snelheid op de ander af rijden. Bij gelijktijdige klap telt de snelste.
- Volgorde onderdelen: spiegels > deur > wiel > dak > motorkap; daarna ben je een wiel (kleiner, +30% snelheid). Wiel geraakt = explosie, dier vliegt weg met sterretjes, na 3 sec terug aan een parachute met 3-2-1.
- Punten: +1 per onderdeel, +2 als je als wiel raakt, +3 voor een wiel kapot maken. Tegen frustratie: 2 sec onkwetsbaar (knipperen), gereedschapskist elke 15 sec (1 onderdeel terug), inhaal-bonus (+12% snelheid voor de laatste, met icoontje).
- Extra: TOETER = turbo met vlam (toonhoogte per dier), BAM!/KRAK!/BOEM!/BOING!, vonken + modderspatten, rook bij een kapotte motor, bandensporen, onderdelen blijven liggen, slow-motion bij een harde klap, commentator-balk, onderdelen-meter per speler.

### 2026-12-03 — Nieuwe minigame: Kleur Vloer
- **Waarom:** idee + ontwerp (Kleur Vloer.dc.html): free-for-all "ga snel op de goede kleur staan".
- `KleurVloer.cs`: 10x5 vlakken in 4-6 kleuren, elke kleur met een eigen icoon (`icoon_*.svg`, ook herkenbaar zonder kleur te zien). Banner "GA NAAR ROOD!" met kleur-vlakje en tijdbalk. Tijd per ronde = 3,2 s x 0,82 per ronde (min 0,6 s), vanaf ronde 3 meer kleuren, vanaf ronde 7 staat de kleur maar op een paar vlakken. Vlak voor het einde trillen de verkeerde vlakken; daarna vallen ze weg en wie niet goed staat valt mee.
- Geen botsingen tussen spelers (geen physics). SPRINT = even sneller (cooldown 2 s).
- Punten: laatste overlevende de meeste; wie als eerste viel de minste (in dezelfde ronde gevallen = gelijke plek).

### 2026-12-01 — Controllers verbinden vanzelf opnieuw + karts botsen niet meer
- **Waarom:** controllers vielen soms ineens weg. Oorzaken: telefoon op slot/andere app (browser sluit de verbinding) en het herstarten van de Render-server (gebeurt bij **elke push** naar GitHub, dan zijn alle kamers weg).
- **Telefoon** (`controller.html`): na een keer meedoen verbindt hij vanzelf opnieuw (steeds iets langer wachten, max 3 sec; ook meteen als je terugkomt in de browser). Er verschijnt een banner "OPNIEUW VERBINDEN..." i.p.v. een scherm met knop; pas na ~2 minuten de knop.
- **Server:** bij `welcome` krijg je een `token` (bewaard per kamer in `sessionStorage`). Met dat token (of je vorige plek `want`) krijg je bij terugkomen **dezelfde plek** terug (kleur, score), ook als de server de oude verbinding nog niet dicht had gezien. Unity mag bij `host` zijn oude `code` terugvragen.
- **Unity** (`PartyServer`): vraagt na herverbinden dezelfde kamercode terug, dus na een server-herstart komen telefoons vanzelf weer in de goede kamer.
- Getest: server tijdens het spelen gestopt en opnieuw gestart: Unity kreeg dezelfde kamer, de telefoon kwam zonder knop terug als speler #1. Smoke-test checkt token en kamercode.
- **Kart Race:** karts rijden door elkaar heen (geen botsingen tussen spelers).
- Tip: push liever niet naar `main` terwijl er gespeeld wordt (Render herstart dan); het spel herstelt zich nu wel binnen een paar seconden.

### 2026-12-01 — Release v0.1: speelbare .exe op GitHub
- **Waarom:** de game spelen zonder Unity te installeren.
- GitHub Release `v0.1` met `MinigameMadness-Windows.zip` (de Windows-build + `LEES MIJ.txt`). Niet in de repo zelf, want builds zijn groot en horen niet in git.

### 2026-12-01 — Nieuwe looks voor 9 minigames + Parkour-map "Daken-sprint"
- **Waarom:** ontwerpen uit Claude Design (Minigames.dc.html, Parkour Run Map.dc.html), stijl 1B.
- **Voor alle games** (`Minigame`): rood naam-label linksboven (`ShowTitleTag`), timer in een wit ruitje rechtsboven, `NameTag()` = naam-label in de spelerkleur bij een dier. `Hud.Sky/SkyMid` = donkere "lucht"-kleur per speler.
- **Tap Race:** banen in de luchtkleur van de speler met gekleurde strook, naam-labels.
- **Quick Draw:** scherm wordt helemaal groen bij NU!, grote gele NU!-kaart, grond-strook met dieren, ronde-label, gele ruitjes per gewonnen ronde.
- **Bumper Arena:** donkere achtergrond met stralen.
- **Hete Aardappel:** grote tafel met oranje ring, naam-labels, "LONT ???"-label, rook boven wie af is.
- **Kleur Chaos:** crème kaart met het woord, instructie-balk, tijdbalk die leegloopt, kleuren-legenda.
- **Memory Flash:** donker bord met 4 grote vlakken (donker/fel), spelers aan de zijkanten met naam-labels, gele info-balk.
- **Munten Jacht:** geblokt veld met gele rand, zilveren/gouden munten met rand en gloed, score-labels.
- **Ballon Blazen:** grond-strook, ballonnen met dikke rand en glimmer, gele info-balk, "GEHEIME GRENS ?".
- **Blob Brawl:** vloer met cyaan rand, roze/gele zwevende platforms met rand en schaduw, levens-labels per speler.
- **Parkour Run "Daken-sprint":** lucht per speler, skyline die langzamer meeschuift (diepte), dak met gekleurde rand, kratten met X, hekken met waarschuwingsstrepen + rode balk, gaten met roze slijm.

### 2026-12-01 — Team-games: Blob Voetbal + Tank Battle
- **Waarom:** wens voor 2v2-games; ontwerpen uit Claude Design (Blob Voetbal.dc.html, Tank Battle.dc.html).
- **Teams** (`Minigame.TeamOf`, `TeamsText`): 4 spelers = 2v2 (eerste twee = rood+blauw), 2 spelers = 1v1, en bij Tank Battle 3 spelers = ieder voor zich. Teamgenoten krijgen dezelfde score, dus dezelfde punten.
- **Alleen met het juiste aantal spelers:** `GameManager.OnlyFor` — Voetbal alleen met 2 of 4, Tank met 2-4. Bij een ander aantal wordt de game niet gekozen.
- **Blob Voetbal:** grasveld met lijnen, teamkleur-panelen, doelen (`doel_*.svg`), 2 stuiterpaaltjes, bal met physics, dash = schot, GOAL!-knal + confetti, golden goal.
- **Tank Battle:** arena met geblokte vloer, kratten en blokken (`krat_top`, `blok`), tanks per kleur met dier in het luik, stuiterende kogels (eigen botsing tegen muren), schild, power-ups, hartjes, explosie + wrak + rook, OEPS! bij eigen team raken.
- **Nieuwe art** uit het ontwerp in `art/svg` (bal, doelen, tanks, kogels, explosie, rook, schild, muzzle, power-ups, hartjes, krat, blok, vlam) en als PNG in Unity.
- Nog niet gedaan uit dat ontwerp: nieuwe looks voor de 9 andere minigames (Minigames.dc.html) en de Parkour-map "Daken-sprint".

### 2026-12-01 — Kart Race: nieuwe map "Slijmcircuit"
- **Waarom:** ontwerp "Kart Race Map" (stijl 1B): bochtig circuit over het hele scherm i.p.v. het ovaal.
- Middenlijn = het SVG-pad uit het ontwerp, omgezet naar punten (`BuildTrack`). Baan met donkere rand + schaduw, rood/witte stoeprand, asfalt `#3A3058`, gele stippellijn. 3 boost-pijlen, slijm (BLEH!, −55% snelheid) in de chicane en S-bocht, 2 draaiende stuitersterren die je terugkaatsen.
- **Je kunt niet van de baan af:** kom je tegen de stoeprand, dan bots je terug (geen gras meer).
- **Confetti** bij de finish na elk rondje (meer bij de laatste), en na je laatste rondje sta je **meteen stil**.
- Stand per speler rechts in het midden als scheve labels.

### 2026-12-01 — Start-script: game + server met één dubbelklik
- **Waarom:** opstarten was te veel stappen (server wakker maken, juiste .exe zoeken, eventueel eerst bouwen).
- `Start Minigame Madness.bat`: maakt de Render-server wakker (`/health`, max ~90 sec), bouwt de game als `Builds/Windows/MinigameMadness.exe` nog niet bestaat, en start hem. `.gitattributes`: .bat-bestanden altijd met Windows-regeleindes (anders werkt `goto` niet goed). `build.log` staat in `.gitignore`.

### 2026-12-01 — Altijd volledig scherm + past op elk scherm
- **Waarom:** de game opende als klein venster (Unity onthield de venstergrootte van een test), en op een 16:10-laptop vielen links/rechts stukken weg.
- Start nu altijd volledig scherm op de schermresolutie (`GameBootstrap.StartFullscreen`); **F11** wisselt tussen volledig scherm en venster. Testen met `-screen-fullscreen 0` blijft een venster.
- `CameraFit`: de camera laat altijd de hele 19.2 units breedte zien (op 16:10 of 4:3 zie je iets meer boven/onder). UI-canvas op `Expand`, zodat de 1920x1080-indeling altijd past. Achtergrond en racegras groter gemaakt.

### 2026-12-01 — UI-stijl "1B Arcade-chaos" overal (Unity + telefoon)
- **Waarom:** er waren drie UI-stijlen ontworpen (Snoep-stickers, Arcade-chaos, Speelbord); gekozen is **1B Arcade-chaos** (het meest "madness").
- **Font Fredoka** (Google Fonts, OFL-licentie): `Resources/Fonts/Fredoka-Bold.ttf` voor Unity (vaste Bold gemaakt uit de variabele font, want Unity's tekst kan geen variabele fonts), `server/public/fonts/Fredoka.ttf` voor de telefoon.
- **Nieuwe bouwstenen** in `Hud.cs` (Panel, TextPanel, Burst, Diamond) en `UiFx.cs` (Skew via de mesh, Spin, Wobble, Pulse, Bob). Zie "Art > UI-stijl".
- **Achtergrond:** schuivende schuine strepen + grote cirkel (`StripeBackground.cs`), i.p.v. `achtergrond.svg` (past niet bij 1B; het bestand blijft bestaan).
- **Schermen opnieuw:** lobby (titel-banners met knal, QR in wit scheef paneel, kamercode-label, spelers als scheve chips met stuiterend dier, pulserende START), intro (gele titel-banner + knal, uitleg op wit paneel, aftellen in rood ruitje), tussenstand (roze titel, scheve rijen, plek in ruitje, +punten-label), podium (scheve blokken, ruitjes, knal achter de winnaar, naam-labels), timer als donker label, grote popups met knal en scheef.
- **Telefoon:** zelfde stijl: strepen, Fredoka, titel-banners bij meedoen, scheve knoppen met harde schaduw (indrukken = schaduw weg), scheve skin-tegels (plaatje zelf recht), comic-feedback.
- Bug bij testen: in ruitjes met donkere tekst werd het cijfer een vlek (donkere rand over donkere tekst); rand nu alleen bij lichte tekst.

### 2026-12-01 — Parkour Run: terugzetten met aanloop
- **Waarom:** na een BONK of een gat werd je vlak voor het obstakel teruggezet, zonder snelheid. Daardoor bleef je hangen.
- Nu ga je **4 units terug** (`KnockBack`) en zoekt `SafeSpot()` een plek met minstens **3 units vrije aanloop** (`RunUp`) vóór het volgende obstakel. Staat die plek vlak voor een muur, op een blok of in een gat, dan schuift hij verder terug tot vóór dat obstakel.
- Na een klap kom je ook sneller weer op snelheid (versnelling 8 → 12).

### 2026-12-01 — Art van Andy in de game
- **Waarom:** de dieren-skins en objecten (karts, bumpers, arena, finish, achtergrond) waren klaar maar zaten nog niet in Unity.
- **SVG → PNG:** `art/tools/export-png.js` (met `@resvg/resvg-js`, geen extra programma's nodig) zet alle 140 SVG's om naar `Assets/Resources/Art/*.png`. Waarom PNG: Unity kan zonder extra package geen SVG tonen. `npm run build` in `art/` doet SVG + PNG in één keer.
- **`Editor/ArtImporter.cs`:** maakt de PNG's automatisch sprites, elk 1 unit breed (pixels-per-unit = breedte), zodat schalen in code simpel is.
- **`Art.cs`** kan nu echte plaatjes laden (`Load`, `SpawnArt`), dieren spawnen (`SpawnPlayer`), dieren in karts/bumpers (`SpawnRider`) en gezichten wisselen (`Expression`-component, `SetFace`/`FlashFace`). Ontbreekt iets, dan valt hij terug op vormpjes.
- **Overal dieren:** lobby (dier in je vakje, blij bij skin wisselen), tussenstand (1e blij, laatste verdrietig), podium (dier op zijn blok), en alle 11 minigames. Gezichten reageren: geschrokken bij een klap/te vroeg/bom, blij bij finish/munt/goed antwoord, verdrietig als je af bent. `Minigame.Avatar()` zet aan het eind automatisch winnaar blij en laatste verdrietig.
- Karts (Tap Race, Kart Race) en bumpers (Bumper Arena) met het dier erin. De kart is van opzij getekend; in Kart Race (bovenaanzicht) wordt hij gespiegeld als je naar links rijdt, anders stond hij op z'n kop.
- Achtergrond `achtergrond.svg` achter alles; achtergrondkleur nu `#1B1033` uit het palet. Bumper Arena gebruikt `arena.svg`, Tap Race `finish.svg`.

### 2026-12-01 — Skins: elke speler een eigen dier
- **Waarom:** spelers wilden skins i.p.v. alleen kleuren, en niemand mag dezelfde hebben. Eerste versie (blobs met hoedjes) was te weinig verschil, dus het zijn nu echte dieren.
- **8 dieren:** Vos, Panda, Kikker, Pinguïn, Kat, Beer, Uil, Haai. Elk met een eigen vorm (oren, snavel, vinnen, staart) en eigen kleuren. De spelerkleur (1 rood ... 4 geel) zit in een **sjaal**. 8 zodat de 4e speler nog uit 5 kan kiezen. Pinguïn en uil hebben een snavel, de haai een tandenbek, ook in alle 4 gezichten.
- Karts en bumpers zijn nu zonder figuur (alleen spelerkleur); in Unity zet je het dier erin, anders waren het 32 karts.
- **Server bewaakt uniek:** bij join krijg je de gevraagde skin als die vrij is (telefoon onthoudt je vorige), anders de eerste vrije. Nieuw bericht `skin` (wisselen), `skins` (wie heeft wat) en `skin`-veld in `join`/`welcome`. Waarom de server: die kent als enige alle telefoons, ook als Unity nog laadt; twee spelers die tegelijk dezelfde skin kiezen kan dus niet.
- **Controller:** nieuwe layout `skins` (4x2 raster, jouw skin omlijnd, bezette skins grijs met kleur-stipje van de eigenaar).
- **Unity:** lobby zet telefoons op `skins` i.p.v. `button` (tikken om te wiebelen is vervangen door skin kiezen; bij wisselen wiebelt je blokje). Zodra het spel start krijgen telefoons een andere layout, dus wisselen kan alleen in de lobby. `PlayerInfo.skin` + `SkinName`, skinnaam staat onder je naam in de lobby. Art zelf zit nog niet in Unity.
- Tests: `npm test` checkt nu ook unieke skins, weigeren, tegelijk kiezen en join met bezette skin. Bots (`fake-phones.js`) wisselen in de lobby af en toe van skin. Unity is niet gecompileerd (geen Unity op deze laptop): even checken bij openen.

### 2026-12-01 — 3 actie-games (race, parkour, vechten) + potje vooral actie
- **Waarom:** de games voelden te rustig (veel tikken/nadenken). Wens: meer actief, zoals race-, parkour- en vechtgames; denkspelletjes mogen blijven maar minder vaak.
- **Kart Race** (`KartRace.cs`): ovale baan, joystick = richting, BOOST = turbo, boost-pijlen, gras remt, een beetje driften. Voortgang telt alleen op de baan, zodat afsnijden door het gras niks oplevert.
- **Parkour Run** (`ParkourRun.cs`): auto-runner met 4 banen onder elkaar, zelfde parcours voor iedereen (eerlijk). Blokken (1 sprong), muren (dubbele sprong), gaten. Op blokken kun je staan; tegen de zijkant = BONK. Sprong-hoogtes zo gekozen dat je niet in de baan erboven komt.
- **Blob Brawl** (`BlobBrawl.cs`): platform-vechter. Schade-% maakt je lichter (verder wegvliegen), joystick omhoog/omlaag = klap naar boven/beneden, door elkaar heen lopen, door zwevende platforms omhoog springen (PlatformEffector2D). 3 levens.
- **Nieuwe controller-layout `joystick2`**: joystick + 2 knoppen (A/B schuin, zoals een gamepad). Knoppen sturen `value` 0/1.
- **Knopteksten vanuit Unity**: `Minigame.ButtonLabel` → `layout`-bericht krijgt `text` ("SPRING", "BOOST", "SPRING|SLA").
- **Soorten games** (`Category`: Actie/Party/Brein) en per potje 3+1+1. `-only` en `-games` om te testen.

### 2026-12-01 — Server verhuisd naar Frankfurt: 165 ms → 21 ms
- **Waarom:** de eerste Render-service stond in Oregon (VS); elke tik ging 2x de oceaan over (~165 ms). Opnieuw aangemaakt in Frankfurt: gemeten **~21 ms** per tik (mediaan van 15 taps).
- Nieuwe URL: `https://minigame-madness-06au.onrender.com` (de oude `minigame-madness.onrender.com` is weg). Aangepast in `Config.cs`, `package.json` (`test:online`), `fake-phones.js` en de README.

### 2026-12-01 — Art style: gummy blobs (stijlgids + SVG's)
- **Waarom:** eerste stap naar echte art. Eerst een stijl afspreken en laten zien, pas daarna in Unity zetten.
- Nieuwe map `art/`: `stijlgids.html` met palet, stijlregels en alle tekeningen. Bekijken: `python -m http.server 5517 --directory art` en dan `http://localhost:5517/stijlgids.html`.
- Stijl (eerste versie, nu vervangen door dieren): ronde **gummy-blobs** met grote ogen, dikke donkerpaarse outline (`#1E1433`, nooit zwart), één hard schaduwvlak, glimmertje linksboven, donkerpaarse achtergrond met confetti. Font-voorstel: Fredoka.
- 4 spelers (zelfde kleuren als `PlayerInfo.cs`) × 4 gezichten: normaal, blij, geschrokken, verdrietig. Elke blob heeft een eigen "hoofddingetje" (plukje / antennes / blaadje / oortjes), zodat je ze ook zonder kleur herkent (kleurenblind).
- Objecten: karts (Tap Race), bumperballen + arena (Bumper Arena), finish-strook, podium, achtergrond 1920x1080.
- Alles wordt gemaakt door `art/tools/generate.js` (geen losse tekenbestanden), zodat kleuren op één plek staan. Nog geen art voor de 5 nieuwe minigames. **Nog niet gekoppeld aan Unity**: `Art.cs` gebruikt nog vierkantjes/rondjes.

### 2026-12-01 — Liggende controller, minder vertraging, 5 nieuwe minigames
- **Controller liggend** (landscape): alle layouts opnieuw ingedeeld (joystick links + DASH rechts zoals een gamepad, 4 knoppen 2x2). Android: volledig scherm + liggend vastzetten bij MEEDOEN. iPhone kan dat niet; daar verschijnt "Draai je telefoon" zolang hij rechtop staat. Gyro rekent nu om voor liggend (nog niet getest op een echte telefoon).
- **Vertraging gemeten: ~165 ms per tik.** Oorzaak: Render-server staat in Oregon (VS). `render.yaml` → `region: frankfurt`; de service moet opnieuw aangemaakt worden (zie "Vertraging"). Verder: joystick stuurt direct i.p.v. op een 50 ms-timer, `PartyServer` verwerkt input vóór game-logica, en ping-meters op telefoon (rechtsboven) en in de lobby (nieuw bericht `ping`/`pong`).
- **5 nieuwe minigames:** Hete Aardappel, Kleur Chaos, Memory Flash, Munten Jacht, Ballon Blazen (zie tabel "Minigames"). Waarom deze: ze gebruiken de bestaande layouts (button/buttons4/joystick), zijn in 30-60 sec klaar en hebben veel spanning (geheime lont, geheime ballongrens). Geen gyro-game omdat iPhone daar eerst toestemming voor vraagt en dat nog niet getest is.
- **5 games per potje** (willekeurig uit 8), anders duurt een potje te lang. Testen met alle 8: `-games 8`.
- Bug gevonden bij testen: Hete Aardappel crashte als de bom ontplofte terwijl hij nog in de lucht was; opgelost.
- `fake-phones.js` bots drukken vaker op buttons4.

### 2026-12-01 — Online server (Render), geen zelfde wifi meer nodig
- **Waarom:** spelers moeten mee kunnen doen zonder op hetzelfde wifi te zitten (4G, ander netwerk). Bluetooth is overwogen maar valt af: werkt niet in iPhone-browsers en vraagt koppelen per telefoon.
- Server draait op https://minigame-madness.onrender.com. `Config.cs` gebruikt nu standaard `wss://minigame-madness.onrender.com` (`LocalServerUrl` blijft beschikbaar voor lokaal testen).
- **Nieuw bericht `{type:"leave"}`**: online bleek dat Render een gesloten verbinding pas ~10 sec later doorgeeft. Daardoor kreeg een telefoon na een refresh een andere plek/kleur. Nu meldt de controller zich af bij `pagehide` en Unity bij afsluiten; de server ruimt dan meteen op (`disconnect()` in `server.js`, mag dubbel aangeroepen worden).
- `npm run test:online` test de online server; de smoke-test wacht nu "tot het binnen is" (max 5 sec) i.p.v. vaste tijden, omdat internet trager is dan localhost.
- `fake-phones.js` kan ook een kamer op de online server joinen.
- Lobby-tekst zegt nu dat verbinden tot 1 minuut kan duren (Render-server die wakker wordt).

### 2026-12-01 — Eerste versie
- **Server** (`server/server.js`): kamers met 4-letter code (zonder I/O, makkelijk leesbaar), max 4 spelers met id 1-4 (laagste vrije plek, zodat een telefoon na een refresh meestal zijn oude plek/kleur terugkrijgt), doorsturen telefoon↔Unity, opruimen bij disconnect, ping elke 25 sec (anders sluit Render stille verbindingen). QR-code endpoint `/qr.png` zodat Unity geen QR-library nodig heeft.
- **Controller**: alle layouts uit de spec; `pointerdown` i.p.v. `click` zodat taps meteen binnenkomen (belangrijk voor Quick Draw). Joystick stuurt alleen bij verandering, max 20x/sec.
- **Unity**: Unity 6000.2.3f1, alles uit code opgebouwd (geen prefabs → minder merge-conflicten). Legacy UI Text i.p.v. TextMeshPro (geen TMP Essentials-import nodig). Oude Input Manager (`Input.GetKeyDown`).
- **Minigame-basisklasse** met automatische puntenverdeling op rang (100/60/30/10), zodat een nieuwe minigame alleen `ScoreFor()` hoeft te geven.
- **Tap Race** rangschikt op finish-volgorde i.p.v. tijd (bij test finishten 2 bots in hetzelfde frame en kregen allebei 100 punten).
- **Bumper Arena** balletjes trager gemaakt (MoveForce 14→9, damping 1.5→2) omdat ze in de test in 1 sec de arena uit schoten.
- Testtools: `npm test`, `host-test.html`, `fake-phones.js`, `AutoTest` (`-autostart`, `-screenshots`).
