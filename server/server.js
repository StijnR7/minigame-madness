// Minigame Madness - relay server
// Telefoons (controllers) en Unity (host) praten allebei via WebSocket met deze server.
// De server doet zelf geen game-logica: hij beheert kamers en stuurt berichten door.
// Uitzondering: skins. De server zorgt dat elke skin maar door één speler per kamer gekozen is,
// net zoals hij de plekken 1-4 verdeelt. (Hij kent als enige alle telefoons, ook als Unity nog laadt.)

const path = require("path");
const http = require("http");
const express = require("express");
const QRCode = require("qrcode");
const { WebSocketServer } = require("ws");
const { randomUUID } = require("crypto");

const PORT = process.env.PORT || 3000; // Render geeft zelf een PORT mee
const MAX_PLAYERS = 4;
const SKIN_COUNT = 8; // skins 0-7 (namen staan in controller.html en PlayerInfo.cs)
// Letters zonder I/O/0/1 zodat je de code niet verkeerd kunt lezen
const CODE_LETTERS = "ABCDEFGHJKLMNPQRSTUVWXYZ";

const app = express();
app.set("trust proxy", true); // zodat req.protocol "https" is achter de proxy van Render
app.use(express.static(path.join(__dirname, "public")));

// QR-code als PNG. Unity downloadt deze en laat hem zien in de lobby.
// (Zo hoeft Unity zelf geen QR-library te hebben.)
app.get("/qr.png", async (req, res) => {
  const room = String(req.query.room || "").toUpperCase().replace(/[^A-Z]/g, "");
  const url = `${req.protocol}://${req.get("host")}/controller.html?room=${room}`;
  try {
    const png = await QRCode.toBuffer(url, { width: 512, margin: 2 });
    res.type("png").send(png);
  } catch (err) {
    res.status(500).send("QR mislukt");
  }
});

// Handig om te checken of de server leeft (Render health check)
app.get("/health", (req, res) => res.send("ok"));

const server = http.createServer(app);
const wss = new WebSocketServer({ server, maxPayload: 16 * 1024 });

// rooms: code -> { host: ws, players: Map<id, { ws, name, skin }> }
const rooms = new Map();

function makeCode() {
  let code;
  do {
    code = "";
    for (let i = 0; i < 4; i++) code += CODE_LETTERS[Math.floor(Math.random() * CODE_LETTERS.length)];
  } while (rooms.has(code));
  return code;
}

function send(ws, obj) {
  if (ws && ws.readyState === ws.OPEN) ws.send(JSON.stringify(obj));
}

// Laagste vrije id 1..4 (id bepaalt ook de kleur van de speler)
function freeId(room) {
  for (let id = 1; id <= MAX_PLAYERS; id++) if (!room.players.has(id)) return id;
  return 0;
}

// ---------- Skins ----------
function skinTaken(room, skin, exceptId = 0) {
  for (const [id, p] of room.players) if (id !== exceptId && p.skin === skin) return true;
  return false;
}

// Liefst de skin die de telefoon vraagt (bijv. onthouden na een refresh), anders de eerste vrije
function pickSkin(room, wanted) {
  if (Number.isInteger(wanted) && wanted >= 0 && wanted < SKIN_COUNT && !skinTaken(room, wanted)) return wanted;
  for (let s = 0; s < SKIN_COUNT; s++) if (!skinTaken(room, s)) return s;
  return 0; // kan niet gebeuren: 8 skins, max 4 spelers
}

// Alle telefoons laten weten wie welke skin heeft, zodat bezette skins grijs worden
function sendSkins(room) {
  const taken = [...room.players].map(([id, p]) => ({ id, skin: p.skin }));
  for (const p of room.players.values()) send(p.ws, { type: "skins", taken });
}

wss.on("connection", (ws) => {
  ws.role = null; // "host" of "player"
  ws.isAlive = true;
  ws.on("pong", () => (ws.isAlive = true));

  ws.on("message", (data) => {
    let msg;
    try {
      msg = JSON.parse(data);
    } catch {
      return; // kapotte JSON negeren
    }
    if (!msg || typeof msg.type !== "string") return;

    // --- Ping: meteen terugsturen (niet doorsturen), zodat telefoon/Unity hun vertraging kunnen meten ---
    if (msg.type === "ping") {
      msg.type = "pong";
      send(ws, msg);
      return;
    }

    // --- Unity maakt een kamer ---
    if (msg.type === "host" && !ws.role) {
      // Unity mag zijn oude kamercode terugvragen (na een herstart van de server of een netwerk-hikje),
      // dan kunnen de telefoons gewoon opnieuw verbinden met dezelfde code.
      const wanted = String(msg.code || "").toUpperCase();
      const code = /^[A-Z]{4}$/.test(wanted) && !rooms.has(wanted) ? wanted : makeCode();
      ws.role = "host";
      ws.code = code;
      rooms.set(code, { host: ws, players: new Map() });
      send(ws, { type: "room", code });
      console.log(`Kamer ${code} gemaakt`);
      return;
    }

    // --- Telefoon joint een kamer ---
    if (msg.type === "join" && !ws.role) {
      const code = String(msg.code || "").toUpperCase();
      const room = rooms.get(code);
      if (!room) return send(ws, { type: "error", text: "Kamer niet gevonden" });
      // Terugkomen na een verbroken verbinding: met je 'token' krijg je je eigen plek terug
      // (ook als de server de oude verbinding nog niet als dicht heeft gezien). Anders je vorige
      // plek ('want') als die vrij is, en anders de eerste vrije plek.
      const token = typeof msg.token === "string" && msg.token.length <= 40 && msg.token ? msg.token : randomUUID();
      let id = 0;
      for (const [pid, p] of room.players) {
        if (p.token === token) {
          id = pid;
          p.ws.gone = true; // oude verbinding: geen 'leave' meer sturen
          p.ws.close();
          room.players.delete(pid);
        }
      }
      const want = Number(msg.want);
      if (!id && want >= 1 && want <= MAX_PLAYERS && !room.players.has(want)) id = want;
      if (!id) id = freeId(room);
      if (!id) return send(ws, { type: "error", text: "Kamer is vol (max 4)" });

      const name = String(msg.name || "").trim().slice(0, 12) || `Speler ${id}`;
      ws.role = "player";
      ws.code = code;
      ws.playerId = id;
      const skin = pickSkin(room, msg.skin);
      room.players.set(id, { ws, name, skin, token });

      send(ws, { type: "welcome", id, name, skin, token });
      send(room.host, { type: "join", id, name, skin });
      sendSkins(room);
      console.log(`${name} (#${id}) joint ${code} als skin ${skin}`);
      return;
    }

    const room = rooms.get(ws.code);
    if (!room) return;

    // --- Expliciet afmelden (telefoon of Unity sluit af) ---
    // Achter de proxy van Render komt een 'close' pas ~10 sec later binnen.
    // Met dit bericht ruimen we meteen op.
    if (msg.type === "leave") {
      disconnect(ws);
      ws.close();
      return;
    }

    // --- Telefoon kiest een andere skin ---
    if (msg.type === "skin" && ws.role === "player") {
      const me = room.players.get(ws.playerId);
      const skin = Number(msg.value);
      if (!me || !Number.isInteger(skin) || skin < 0 || skin >= SKIN_COUNT) return;
      if (skinTaken(room, skin, ws.playerId)) {
        send(ws, { type: "feedback", text: "Die skin is al bezet!" });
        sendSkins(room); // zodat de telefoon weer de juiste stand ziet
        return;
      }
      me.skin = skin;
      send(room.host, { type: "skin", id: ws.playerId, skin });
      sendSkins(room);
      return;
    }

    // --- Telefoon -> Unity: alles doorsturen met id erbij ---
    if (ws.role === "player") {
      msg.id = ws.playerId;
      send(room.host, msg);
      return;
    }

    // --- Unity -> telefoon(s): 'to' = één speler, geen/0 = iedereen ---
    if (ws.role === "host") {
      const to = Number(msg.to) || 0;
      if (to) {
        const p = room.players.get(to);
        if (p) send(p.ws, msg);
      } else {
        for (const p of room.players.values()) send(p.ws, msg);
      }
    }
  });

  ws.on("close", () => disconnect(ws));
});

// Speler of host weghalen. Kan 2x aangeroepen worden (eerst 'leave', later 'close'),
// daarom de 'gone'-vlag: de tweede keer doen we niks.
function disconnect(ws) {
  if (ws.gone) return;
  ws.gone = true;
  const room = rooms.get(ws.code);
  if (!room) return;

  if (ws.role === "host") {
    // Host weg = kamer weg. Spelers krijgen een foutmelding.
    for (const p of room.players.values()) {
      send(p.ws, { type: "error", text: "Het grote scherm is weggevallen" });
      p.ws.close();
    }
    rooms.delete(ws.code);
    console.log(`Kamer ${ws.code} opgeruimd`);
  } else if (ws.role === "player") {
    const me = room.players.get(ws.playerId);
    if (!me || me.ws !== ws) return; // plek is al overgenomen door een nieuwe verbinding van dezelfde speler
    room.players.delete(ws.playerId);
    send(room.host, { type: "leave", id: ws.playerId });
    sendSkins(room); // zijn skin is weer vrij
    console.log(`Speler #${ws.playerId} verliet ${ws.code}`);
  }
}

// Elke 25 sec een ping: dode verbindingen opruimen en voorkomen dat
// proxies (zoals bij Render) een stille verbinding dichtgooien.
setInterval(() => {
  for (const ws of wss.clients) {
    if (!ws.isAlive) {
      ws.terminate();
      continue;
    }
    ws.isAlive = false;
    ws.ping();
  }
}, 25000);

server.listen(PORT, () => {
  console.log(`Server draait op http://localhost:${PORT}`);
  console.log(`Test-host: http://localhost:${PORT}/host-test.html`);
});
