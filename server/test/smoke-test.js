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

  // Skins: iedereen krijgt een andere skin, en een bezette skin kun je niet kiezen
  const skinVan = (p) => p.inbox.find((m) => m.type === "welcome").skin;
  await check(() => new Set(phones.slice(0, 4).map(skinVan)).size === 4, "4 spelers krijgen elk een andere skin");
  await check(() => host.inbox.filter((m) => m.type === "join").every((m) => typeof m.skin === "number"), "host krijgt skin bij join");
  send(phones[1], { type: "skin", value: skinVan(phones[0]) }); // skin van speler 1 proberen
  await check(() => phones[1].inbox.some((m) => m.type === "feedback" && /bezet/.test(m.text)), "bezette skin wordt geweigerd");
  await check(() => !host.inbox.some((m) => m.type === "skin"), "...en Unity hoort er niks van");
  send(phones[1], { type: "skin", value: 7 });
  send(phones[2], { type: "skin", value: 7 }); // tegelijk dezelfde skin: maar één mag hem hebben
  // Wie van de twee hem krijgt hangt (online) af van welk bericht eerst aankomt: precies één mag hem hebben
  const winnaar = () => host.inbox.find((m) => m.type === "skin" && m.skin === 7 && (m.id === 2 || m.id === 3));
  await check(() => winnaar(), "vrije skin kiezen werkt (host krijgt skin-bericht)");
  const verliezer = () => phones[winnaar().id === 2 ? 2 : 1];
  await check(() => verliezer().inbox.some((m) => m.type === "feedback" && /bezet/.test(m.text)), "tweede speler krijgt dezelfde skin niet");
  await check(() => host.inbox.filter((m) => m.type === "skin" && m.skin === 7).length === 1, "...en maar één speler heeft skin 7");
  await check(() => phones[0].inbox.some((m) => m.type === "skins" && m.taken.some((t) => t.id === winnaar().id && t.skin === 7)), "alle telefoons zien wie welke skin heeft");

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
  if (REMOTE) { // lokaal is speler 4 hierboven al weg; online even netjes afmelden zodat er een plek vrij is
    send(phones[3], { type: "leave" });
    await check(() => host.inbox.some((m) => m.type === "leave" && m.id === 4), "plek vrijmaken voor de volgende test");
  }
  const nieuw2 = await client();
  send(nieuw2, { type: "join", code, name: "Nieuw2", skin: 7 }); // 7 is van speler 2: mag niet
  await check(() => nieuw2.inbox[0]?.type === "welcome" && nieuw2.inbox[0].skin !== 7, "join met bezette skin krijgt een andere");

  // Terugkomen met token: zelfde plek, ook als de oude verbinding nog "open" staat
  const tok = phones[2].inbox.find((m) => m.type === "welcome").token;
  await check(() => typeof tok === "string" && tok.length > 10, "welcome bevat een token");
  const terug = await client();
  send(terug, { type: "join", code, name: "P2", token: tok });
  await check(() => terug.inbox.find((m) => m.type === "welcome")?.id === 3, "met token krijg je je eigen plek terug");
  await check(() => !host.inbox.some((m) => m.type === "leave" && m.id === 3), "...zonder dat Unity een 'leave' krijgt");

  // Unity vraagt na herverbinden zijn oude kamercode terug (code die vrij is)
  const vrij = Array.from({ length: 4 }, () => "ABCDEFGHJKLMNPQRSTUVWXYZ"[Math.floor(Math.random() * 24)]).join(""); // willekeurig, zodat een oude test-kamer niet in de weg zit
  const host2 = await client();
  send(host2, { type: "host", code: vrij });
  await check(() => host2.inbox[0]?.code === vrij, "host kan een vrije kamercode terugvragen");
  const host3 = await client();
  send(host3, { type: "host", code: vrij });
  await check(() => host3.inbox[0]?.code && host3.inbox[0].code !== vrij, "bezette code: je krijgt een nieuwe");
  host2.close(); host3.close();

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
