// Snelle automatische test van de server: `npm test`
// Start de server, maakt een host + 5 telefoons en checkt of alles goed wordt doorgestuurd.
const { spawn } = require("child_process");
const path = require("path");
const WebSocket = require("ws");

const PORT = 3999;
const URL = `ws://localhost:${PORT}`;
const server = spawn(process.execPath, [path.join(__dirname, "..", "server.js")], { env: { ...process.env, PORT } });

function client() {
  const ws = new WebSocket(URL);
  ws.inbox = [];
  ws.on("message", (d) => ws.inbox.push(JSON.parse(d)));
  return new Promise((ok) => ws.on("open", () => ok(ws)));
}
const wacht = (ms) => new Promise((r) => setTimeout(r, ms));
const send = (ws, o) => ws.send(JSON.stringify(o));
function check(voorwaarde, tekst) {
  if (!voorwaarde) throw new Error("MISLUKT: " + tekst);
  console.log("  ok -", tekst);
}

(async () => {
  await wacht(600); // server laten opstarten
  const host = await client();
  send(host, { type: "host" });
  await wacht(100);
  const code = host.inbox[0].code;
  check(/^[A-Z]{4}$/.test(code), "host krijgt 4-letter kamercode");

  const phones = [];
  for (let i = 0; i < 5; i++) {
    const p = await client();
    send(p, { type: "join", code, name: "P" + i });
    phones.push(p);
  }
  await wacht(150);
  check(phones.slice(0, 4).every((p, i) => p.inbox[0].type === "welcome" && p.inbox[0].id === i + 1), "4 spelers krijgen id 1-4");
  check(phones[4].inbox[0].type === "error", "5e speler wordt geweigerd");
  check(host.inbox.filter((m) => m.type === "join").length === 4, "host ziet 4 joins");

  send(phones[1], { type: "input", action: "tap" });
  await wacht(100);
  const tap = host.inbox.find((m) => m.action === "tap");
  check(tap && tap.id === 2, "input komt bij host aan met juiste id");

  send(host, { type: "feedback", to: 3, text: "hoi" });
  send(host, { type: "layout", layout: "button", to: 0 });
  await wacht(100);
  check(phones[2].inbox.some((m) => m.type === "feedback"), "bericht met 'to' komt bij juiste speler");
  check(!phones[0].inbox.some((m) => m.type === "feedback"), "...en niet bij anderen");
  check(phones.slice(0, 4).every((p) => p.inbox.some((m) => m.layout === "button")), "bericht zonder 'to' gaat naar iedereen");

  phones[0].close();
  await wacht(100);
  check(host.inbox.some((m) => m.type === "leave" && m.id === 1), "host krijgt leave bij disconnect");

  const nieuw = await client();
  send(nieuw, { type: "join", code, name: "Nieuw" });
  await wacht(100);
  check(nieuw.inbox[0].id === 1, "vrijgekomen plek (id 1) wordt hergebruikt");

  host.close();
  await wacht(150);
  check(phones[1].inbox.some((m) => m.type === "error"), "spelers krijgen error als host wegvalt");

  console.log("\nAlles geslaagd ✔");
  server.kill();
  process.exit(0);
})().catch((e) => {
  console.error(e.message);
  server.kill();
  process.exit(1);
});
