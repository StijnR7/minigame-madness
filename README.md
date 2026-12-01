# 🎮 Minigame Madness

Lokale party game voor max 4 spelers (schoolproject, doelgroep 15-16 jaar).
De game draait in **Unity** op een groot scherm; spelers scannen een **QR-code** en gebruiken hun **telefoon als controller** (gewone webpagina, geen app).
Korte minigames (30-60 sec) achter elkaar, punten na elke game, podium aan het eind. Focus: snel, veel juice (screenshake, popups, trillen, geluid).

> **Art is bewust minimaal** (gekleurde vierkantjes/rondjes en piepjes uit code). Mooie art/models komen later; zie [Art vervangen](#art-vervangen).

---

## Inhoud
1. [Hoe het werkt](#hoe-het-werkt)
2. [Mappenstructuur](#mappenstructuur)
3. [Installeren](#installeren)
4. [Testen](#testen)
5. [Online zetten (Render)](#online-zetten-render)
6. [Nieuwe minigame maken](#nieuwe-minigame-maken)
7. [Berichten (protocol)](#berichten-protocol)
8. [Art vervangen](#art-vervangen)
9. [Status & TODO](#status--todo)
10. [Changelog](#changelog)

---

## Hoe het werkt

```
[Telefoon 1-4 (HTML/JS)] ⇄ WebSocket ⇄ [Node.js relay server] ⇄ WebSocket ⇄ [Unity host]
```

- **Server** (`server/`): Node.js met `express` + `ws`. Serveert de controller-pagina, maakt kamers met een 4-letter code, stuurt berichten door. Maakt ook de QR-code (`/qr.png?room=CODE`). Doet zelf géén game-logica.
- **Controller** (`server/public/controller.html`): één HTML-bestand. Toont layouts (`wait`, `button`, `joystick`, `buttons4`, `gyro`) die Unity kiest.
- **Unity** (`unity/MinigameMadness/`): de echte game. `PartyServer` praat met de server, `GameManager` regelt lobby → minigames → podium.

**Waarom een server online?** Schoolwifi blokkeert vaak verkeer tussen apparaten. Als telefoons én Unity allebei met een server op internet praten, werkt het altijd.

**Waarom maakt de server de QR-code (en niet ZXing in Unity)?** Dan hoeft Unity geen extra DLL te hebben; Unity downloadt gewoon een plaatje. Minder gedoe.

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
  Assets/Scripts/UI/             Hud (UI uit code), Popup, Juice (shake+geluid), Punchable, Art (vormpjes)
  Assets/Scripts/Minigames/      TapRace, QuickDraw, BumperArena
  Assets/Scripts/Test/           PartyInputLogger, AutoTest
  Assets/Editor/ProjectSetup.cs  menu "Minigame Madness" (scenes maken, Windows build)
render.yaml              config om de server op Render te hosten
CLAUDE.md                afspraken voor AI-assistenten (Claude) die aan dit project werken
```

**Waarom alles in code (geen prefabs)?** Zo kunnen meerdere mensen tegelijk werken zonder merge-conflicten in scènes, en is alles makkelijk te lezen. `GameBootstrap` maakt bij Play automatisch `PartyServer` + `GameManager` aan (behalve als de scène zelf al een `PartyServer` heeft, zoals `TestInput`).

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

### Stap 2: Unity ontvangt input
1. `npm start` in `server/`.
2. Open in Unity de scène `Assets/Scenes/TestInput.unity` en druk op Play.
3. De link staat linksboven; open hem in browsertabs. Alle input wordt gelogd. Toetsen 1-5 = layout wisselen, V = trillen, F = feedback.

### Stap 3: het hele spel
1. `npm start` in `server/`.
2. Open `Assets/Scenes/Main.unity`, druk op Play.
3. Scan de QR-code met je telefoon (telefoon en PC op hetzelfde netwerk, en vervang `localhost` door het IP-adres van je PC in `Config.cs`), of open de link in browsertabs.
4. Druk op **spatie** om te starten.

### Testen met echte telefoons op school
Gebruik de online server (zie Render hieronder) en zet in `Assets/Scripts/Net/Config.cs`:
`DefaultServerUrl = "wss://<jouw-app>.onrender.com"`.

### Automatische test zonder telefoons (bots)
```bash
cd server
node test/fake-phones.js 3 3998        # start een server + 3 bots die random input geven
```
Daarna Unity (of een build) starten met `-server ws://localhost:3998 -autostart -screenshots <map>`.
Bouwen kan via menu **Minigame Madness → Build Windows** (of batchmode: `Unity.exe -batchmode -quit -projectPath unity/MinigameMadness -executeMethod ProjectSetup.BuildWindows`).
`-autostart` start het spel bij 2+ spelers en sluit na het podium af; `-screenshots` maakt elke 1,5 sec een screenshot. Fouten staan in het `-logFile`.

## Online zetten (Render)

1. Push deze repo naar GitHub.
2. Ga naar [render.com](https://render.com) → *New* → *Blueprint* → kies de repo. `render.yaml` regelt de rest (map `server`, `npm install`, `npm start`).
   (Of handmatig: *New Web Service*, Root Directory `server`, Build `npm install`, Start `npm start`.)
3. Je krijgt een URL zoals `https://minigame-madness.onrender.com`. Zet in Unity `Config.cs` → `wss://minigame-madness.onrender.com`.
4. Of start een build met `MinigameMadness.exe -server wss://minigame-madness.onrender.com`.

⚠️ Gratis Render-servers slapen na 15 min zonder verkeer; de eerste verbinding kan ~30-60 sec duren. Unity blijft het automatisch opnieuw proberen. Tip: open de URL even in je browser vóór de les.

## Nieuwe minigame maken

1. Maak `Assets/Scripts/Minigames/MijnGame.cs` en erf van `Minigame` (kijk naar `TapRace.cs`, die is het simpelst).
2. Vul in: `Title`, `Instructions`, `Layout` (welke controller), `Duration`.
3. `Setup()`: bouw het speelveld met `Art.Spawn(...)` (parent = `transform`) en UI met `Hud.Label(ui, ...)`.
4. `OnInput(player, msg)`: reageer op `msg.action` (`tap`, `move`, `choice`, `tilt`).
5. `ScoreFor(player)`: getal, hoger = beter. Punten (100/60/30/10) worden automatisch verdeeld.
6. `EndGame()` aanroepen als het spel eerder klaar is.
7. Voeg `typeof(MijnGame)` toe aan `GameManager.Playlist`.
8. Juice toevoegen: `Juice.Shake()`, `Juice.Play(Sound.X)`, `Punchable.Punch(transform)`, `Popup.AtWorld(...)`, `Server.Vibrate(id)`, `Server.SendFeedback(id, "tekst")`.

## Berichten (protocol)

Alles is JSON. Unity gebruikt één klasse `Msg` (velden: `type, id, name, code, action, to, layout, text, x, y, value, ms`).

| Van → naar | Bericht | Betekenis |
|---|---|---|
| Unity → server | `{type:"host"}` | maak een kamer |
| server → Unity | `{type:"room", code}` | kamercode |
| telefoon → server | `{type:"join", code, name}` | meedoen |
| server → telefoon | `{type:"welcome", id, name}` | je id (1-4, bepaalt je kleur) |
| server → telefoon | `{type:"error", text}` | kamer vol / niet gevonden / host weg |
| server → Unity | `{type:"join", id, name}` / `{type:"leave", id}` | speler komt/gaat |
| telefoon → Unity | `{type:"input", action:"tap"}` | knop (button-layout of DASH) |
| telefoon → Unity | `{type:"input", action:"move", x, y}` | joystick, -1..1, y omhoog = +, ~20x/sec, 0,0 bij loslaten |
| telefoon → Unity | `{type:"input", action:"choice", value}` | buttons4, 0-3 |
| telefoon → Unity | `{type:"input", action:"tilt", x, y}` | gyro, -1..1 |
| Unity → telefoon | `{type:"layout", layout}` | `wait` / `button` / `joystick` / `buttons4` / `gyro` |
| Unity → telefoon | `{type:"vibrate", ms}` | trillen (werkt niet op iPhone) |
| Unity → telefoon | `{type:"feedback", text}` | popup-tekst op de telefoon |

`to` in een Unity-bericht: `0` = alle spelers, `1-4` = één speler. Spelerkleuren: 1 rood, 2 blauw, 3 groen, 4 geel (staan in `PlayerInfo.cs` én `controller.html`, houd ze gelijk).

## Art vervangen

- Vormpjes komen uit `Art.cs` (`Art.Square`, `Art.Circle`). Vervang `Art.Spawn(...)` in een minigame door je eigen sprite/prefab.
- Geluiden worden gegenereerd in `Juice.cs` (`MakeClip`). Vervang door echte `AudioClip`s (bijv. via `Resources.Load`).
- UI gebruikt het standaard Unity-font (`LegacyRuntime.ttf`) via `Hud.cs`; een eigen font kan daar op één plek.

## Status & TODO

**Klaar (en getest):**
- Server + controller (alle 5 layouts, trillen, feedback, reconnect-knop, scherm-aan-houden)
- Unity: `PartyServer`, lobby met QR, `GameManager`, tussenstand, podium met confetti
- Minigames: Tap Race, Quick Draw, Bumper Arena
- Volledig potje automatisch getest met 3 en 4 bots (geen fouten)

**Nog te doen / ideeën:**
- Echte art, models, geluid en muziek
- Testen op echte telefoons (vooral iPhone: trillen werkt daar niet, gyro vraagt toestemming)
- Server deployen op Render en `Config.cs` aanpassen
- Volgende minigames: Don't Press, Balance Bridge (gyro), Memory Flash (buttons4), Odd One Out, Higher or Lower, Hot Potato Bomb, Draw It Fast
- Als de server wegvalt tijdens een potje, moeten spelers opnieuw scannen (nieuwe kamercode)

## Changelog

Nieuwste bovenaan. **Bij elke wijziging hier een regel toevoegen: wat + waarom** (zie `CLAUDE.md`).

### 2026-12-01 — Eerste versie
- **Server** (`server/server.js`): kamers met 4-letter code (zonder I/O, makkelijk leesbaar), max 4 spelers met id 1-4 (laagste vrije plek, zodat een telefoon na een refresh meestal zijn oude plek/kleur terugkrijgt), doorsturen telefoon↔Unity, opruimen bij disconnect, ping elke 25 sec (anders sluit Render stille verbindingen). QR-code endpoint `/qr.png` zodat Unity geen QR-library nodig heeft.
- **Controller**: alle layouts uit de spec; `pointerdown` i.p.v. `click` zodat taps meteen binnenkomen (belangrijk voor Quick Draw). Joystick stuurt alleen bij verandering, max 20x/sec.
- **Unity**: Unity 6000.2.3f1, alles uit code opgebouwd (geen prefabs → minder merge-conflicten). Legacy UI Text i.p.v. TextMeshPro (geen TMP Essentials-import nodig). Oude Input Manager (`Input.GetKeyDown`).
- **Minigame-basisklasse** met automatische puntenverdeling op rang (100/60/30/10), zodat een nieuwe minigame alleen `ScoreFor()` hoeft te geven.
- **Tap Race** rangschikt op finish-volgorde i.p.v. tijd (bij test finishten 2 bots in hetzelfde frame en kregen allebei 100 punten).
- **Bumper Arena** balletjes trager gemaakt (MoveForce 14→9, damping 1.5→2) omdat ze in de test in 1 sec de arena uit schoten.
- Testtools: `npm test`, `host-test.html`, `fake-phones.js`, `AutoTest` (`-autostart`, `-screenshots`).
