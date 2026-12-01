// Nep-telefoons om Unity te testen zonder echte telefoons.
//   node test/fake-phones.js [aantal] [poort]
// Start zelf een server, wacht tot Unity een kamer maakt, en laat dan 'aantal' (standaard 3)
// nep-spelers joinen die random input sturen passend bij de layout die Unity kiest.
// Unity starten met:  -server ws://localhost:<poort>  (eventueel met -autostart)
//
// Tegen de ONLINE server (kamercode staat in de lobby of in de Unity-log):
//   node test/fake-phones.js 3 wss://minigame-madness-06au.onrender.com ABCD
const { spawn } = require("child_process");
const path = require("path");
const WebSocket = require("ws");

const COUNT = Number(process.argv[2]) || 3;
const REMOTE = /^wss?:/.test(process.argv[3] || "") ? process.argv[3] : null;
const PORT = REMOTE ? 0 : Number(process.argv[3]) || 3998;
const URL = REMOTE || `ws://localhost:${PORT}`;
const NAMES = ["Bot Anna", "Bot Bram", "Bot Cem", "Bot Dewi"];

if (REMOTE) {
  const code = (process.argv[4] || "").toUpperCase();
  console.log(`Bots joinen kamer ${code} op ${REMOTE}`);
  for (let i = 0; i < COUNT; i++) setTimeout(() => phone(code, NAMES[i]), i * 300);
} else startLocalServer();

function startLocalServer() {
const server = spawn(process.execPath, [path.join(__dirname, "..", "server.js")], { env: { ...process.env, PORT } });
server.stdout.on("data", (d) => {
  const text = d.toString();
  process.stdout.write("[server] " + text);
  const m = text.match(/Kamer ([A-Z]{4}) gemaakt/);
  if (m) for (let i = 0; i < COUNT; i++) setTimeout(() => phone(m[1], NAMES[i]), 500 + i * 300);
  if (/Kamer [A-Z]{4} opgeruimd/.test(text)) {
    console.log("Unity is weg, klaar.");
    server.kill();
    process.exit(0);
  }
});
console.log(`Wacht op Unity op ws://localhost:${PORT} ...`);
}

function phone(code, name) {
  const ws = new WebSocket(URL);
  let layout = "wait";
  const send = (o) => ws.readyState === 1 && ws.send(JSON.stringify(o));
  ws.on("open", () => send({ type: "join", code, name }));
  ws.on("message", (d) => {
    const msg = JSON.parse(d);
    if (msg.type === "layout") layout = msg.layout;
    if (msg.type === "feedback") console.log(`  ${name} ziet: ${msg.text.replace(/\n/g, " ")}`);
    if (msg.type === "error") console.log(`  ${name} error: ${msg.text}`);
    if (msg.type === "error" && REMOTE) process.exit(0); // Unity is weg
  });
  // Elke bot heeft een eigen tempo, zodat er een winnaar is
  const speed = 0.3 + Math.random() * 0.5;
  setInterval(() => {
    if (layout === "button" && Math.random() < speed) send({ type: "input", action: "tap" });
    if (layout === "joystick" || layout === "joystick2") {
      const a = Math.random() * Math.PI * 2;
      send({ type: "input", action: "move", x: +Math.cos(a).toFixed(2), y: +Math.sin(a).toFixed(2) });
      if (Math.random() < 0.15) send({ type: "input", action: "tap", value: layout === "joystick2" ? Math.floor(Math.random() * 2) : 0 });
    }
    // In de lobby af en toe een andere skin proberen (test dat de server dubbele skins weigert)
    if (layout === "skins" && Math.random() < 0.03) send({ type: "skin", value: Math.floor(Math.random() * 8) });
    if (layout === "buttons4" && Math.random() < 0.15) send({ type: "input", action: "choice", value: Math.floor(Math.random() * 4) });
  }, 100);
}
