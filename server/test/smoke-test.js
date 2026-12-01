// Snelle automatische test van de server: `npm test`
// Start de server, maakt een host + 5 telefoons en checkt of alles goed wordt doorgestuurd.
// Online server testen:  npm run test:online   (of SERVER_URL=wss://... node test/smoke-test.js)
const { spawn } = require("child_process");
const path = require("path");
const WebSocket = require("ws");

const PORT = 3999;
const REMOTE = process.env.SERVER_URL; // gezet = geen lokale server starten
const URL = REMOTE || `ws://localhost:${PORT}`;
const server = REMOTE
  ? { kill() {} }
  : spawn(process.execPath, [path.join(__dirname, "..", "server.js")], { env: { ...process.env, PORT } });
console.log("Test tegen " + URL);

function client() {
  const ws = new WebSocket(URL);
  ws.inbox = [];
  ws.on("message", (d) => ws.inbox.push(JSON.parse(d)));
  return new Promise((ok) => ws.on("open", () => ok(ws)));
}
const wacht = (ms) => new Promise((r) => setTimeout(r, ms));
const send = (ws, o) => ws.send(JSON.stringify(o));
// Wacht tot de voorwaarde klopt (max 5 sec), want online kan alles wat langer duren
async function check(voorwaarde, tekst) {
  for (let t = 0; t < 5000 && !voorwaarde(); t += 50) await wacht(50);
  if (!voorwaarde()) throw new Error("MISLUKT: " + tekst);
  console.log("  ok -", tekst);
}

(async () => {
  if (!REMOTE) await wacht(600); // server laten opstarten
  const host = await client();
  send(host, { type: "host" });
  await check(() => host.inbox[0], "host krijgt antwoord");
  const code = host.inbox[0].code;
  await check(() => /^[A-Z]{4}$/.test(code), "host krijgt 4-letter kamercode");

  const phones = [];
  for (let i = 0; i < 5; i++) {
    const p = await client();
    send(p, { type: "join", code, name: "P" + i });
    phones.push(p);
  }
  await check(() => phones.slice(0, 4).every((p, i) => p.inbox[0]?.type === "welcome" && p.inbox[0].id === i + 1), "4 spelers krijgen id 1-4");
  await check(() => phones[4].inbox[0]?.type === "error", "5e speler wordt geweigerd");
  await check(() => host.inbox.filter((m) => m.type === "join").length === 4, "host ziet 4 joins");

  send(phones[1], { type: "ping", x: 123 });
  await check(() => phones[1].inbox.some((m) => m.type === "pong" && m.x === 123), "ping krijgt meteen pong terug");
  await check(() => !host.inbox.some((m) => m.type === "ping"), "...en ping gaat niet naar Unity");

  send(phones[1], { type: "input", action: "tap" });
  await check(() => host.inbox.some((m) => m.action === "tap" && m.id === 2), "input komt bij host aan met juiste id");

  send(host, { type: "feedback", to: 3, text: "hoi" });
  send(host, { type: "layout", layout: "button", to: 0 });
  await check(() => phones[2].inbox.some((m) => m.type === "feedback"), "bericht met 'to' komt bij juiste speler");
  await check(() => !phones[0].inbox.some((m) => m.type === "feedback"), "...en niet bij anderen");
  await check(() => phones.slice(0, 4).every((p) => p.inbox.some((m) => m.layout === "button")), "bericht zonder 'to' gaat naar iedereen");

  // Zoals de controller doet bij het sluiten van de pagina: eerst 'leave', dan dicht
  send(phones[0], { type: "leave" });
  phones[0].close();
  await check(() => host.inbox.some((m) => m.type === "leave" && m.id === 1), "host krijgt meteen leave bij afmelden");

  if (!REMOTE) {
    // Lokaal ook testen dat gewoon wegvallen (zonder 'leave') werkt
    phones[3].close();
    await check(() => host.inbox.some((m) => m.type === "leave" && m.id === 4), "host krijgt leave bij wegvallen");
  }

  const nieuw = await client();
  send(nieuw, { type: "join", code, name: "Nieuw" });
  await check(() => nieuw.inbox[0]?.id === 1, "vrijgekomen plek (id 1) wordt hergebruikt");

  send(host, { type: "leave" }); // zoals Unity doet bij afsluiten
  host.close();
  await check(() => phones[1].inbox.some((m) => m.type === "error"), "spelers krijgen error als host wegvalt");

  console.log("\nAlles geslaagd ✔");
  server.kill();
  process.exit(0);
})().catch((e) => {
  console.error(e.message);
  server.kill();
  process.exit(1);
});
