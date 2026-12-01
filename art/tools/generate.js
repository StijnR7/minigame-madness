// Maakt alle SVG-art voor Minigame Madness.
// Draaien:  node art/tools/generate.js   (vanuit de repo-map)
// Uitvoer:  art/svg/*.svg
//
// Waarom een script i.p.v. losse tekeningen? Zo staan alle kleuren en maten op één plek.
// Kleur aanpassen = hieronder 1 regel wijzigen en opnieuw draaien.

const fs = require("fs");
const path = require("path");

const OUT = path.join(__dirname, "..", "svg");
fs.mkdirSync(OUT, { recursive: true });

// ---------- Palet ----------
// Spelerkleuren: zelfde "base" als PlayerInfo.cs en controller.html! (houd ze gelijk)
const PLAYERS = {
  rood:  { id: 1, base: "#FF4D5E", shade: "#D62845", light: "#FF8A96", extra: "tuft" },
  blauw: { id: 2, base: "#3D8BFF", shade: "#1F5FD6", light: "#8CBBFF", extra: "antennes" },
  groen: { id: 3, base: "#34D07B", shade: "#1A9E57", light: "#8BEDB4", extra: "blaadje" },
  geel:  { id: 4, base: "#FFCC00", shade: "#E59A00", light: "#FFE36E", extra: "oortjes" },
};

const C = {
  outline: "#1E1433", // alle lijnen: heel donker paars (nooit puur zwart)
  bgDark: "#1B1033",
  bg: "#2A1B4D",
  bgLight: "#3D2A6B",
  pink: "#FF7AD9",
  cyan: "#4DE8FF",
  orange: "#FF9F1C",
  white: "#FFFFFF",
  blush: "#FF7AA8",
  tongue: "#FF6B8B",
  water: "#7FD8FF",
  gold: "#FFD23F",
  silver: "#C9D3E6",
  bronze: "#E08A4F",
};

const LINE = 8; // dikte van de outline (in een 256px tekening)

function svg(w, h, body) {
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">\n${body}\n</svg>\n`;
}
function save(name, content) {
  fs.writeFileSync(path.join(OUT, name), content);
}

// ---------- Blob (de speler) ----------
// Vorm: een gummy-druppel, onderkant breed en plat (staat stevig).
const BODY = "M128 44 C188 44 222 102 222 160 C222 204 184 224 128 224 C72 224 34 204 34 160 C34 102 68 44 128 44 Z";

function extraFor(p) {
  const o = `stroke="${C.outline}" stroke-width="${LINE}" stroke-linejoin="round" stroke-linecap="round"`;
  switch (p.extra) {
    case "tuft": // haarplukje
      return `<path d="M104 56 Q96 22 116 12 Q114 34 128 48 Q128 14 152 8 Q140 32 150 56 Z" fill="${p.base}" ${o}/>`;
    case "antennes":
      return `<path d="M104 56 L88 18 M152 56 L168 18" fill="none" ${o}/>
  <circle cx="88" cy="18" r="11" fill="${p.light}" ${o}/>
  <circle cx="168" cy="18" r="11" fill="${p.light}" ${o}/>`;
    case "blaadje": // kiemplantje
      return `<path d="M128 50 Q126 30 132 16" fill="none" ${o}/>
  <path d="M131 22 Q150 2 174 12 Q160 34 131 22 Z" fill="#7BE36A" ${o}/>
  <path d="M129 28 Q110 10 90 22 Q106 40 129 28 Z" fill="#5CCB4E" ${o}/>`;
    case "oortjes":
      return `<ellipse cx="84" cy="66" rx="20" ry="30" transform="rotate(-25 84 66)" fill="${p.base}" ${o}/>
  <ellipse cx="172" cy="66" rx="20" ry="30" transform="rotate(25 172 66)" fill="${p.base}" ${o}/>
  <ellipse cx="85" cy="68" rx="9" ry="16" transform="rotate(-25 85 68)" fill="${C.blush}"/>
  <ellipse cx="171" cy="68" rx="9" ry="16" transform="rotate(25 171 68)" fill="${C.blush}"/>`;
  }
  return "";
}

// Ogen. cx = midden van het oog.
function eye(cx, cy, mood, p, side) {
  const o = `stroke="${C.outline}" stroke-width="5"`;
  if (mood === "blij") {
    // dichtgeknepen ^ ^
    return `<path d="M${cx - 15} ${cy + 6} Q${cx} ${cy - 14} ${cx + 15} ${cy + 6}" fill="none" stroke="${C.outline}" stroke-width="7" stroke-linecap="round"/>`;
  }
  const rx = mood === "geschrokken" ? 21 : 17;
  const ry = mood === "geschrokken" ? 25 : 22;
  const pr = mood === "geschrokken" ? 6 : 10;
  const px = mood === "geschrokken" ? 0 : 3;
  const py = mood === "verdrietig" ? 7 : mood === "geschrokken" ? 0 : 3;
  let s = `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${C.white}" ${o}/>
  <circle cx="${cx + px}" cy="${cy + py}" r="${pr}" fill="${C.outline}"/>
  <circle cx="${cx + px - 3}" cy="${cy + py - 4}" r="${pr > 7 ? 4 : 2.5}" fill="${C.white}"/>`;
  if (mood === "verdrietig") {
    // hangend ooglid: buitenkant lager dan binnenkant
    const dir = side === "L" ? 1 : -1;
    const x1 = cx - 22 * dir, y1 = cy - 2;   // buitenkant
    const x2 = cx + 22 * dir, y2 = cy - 16;  // binnenkant
    const id = `lid${side}${p.id}`;
    s += `
  <clipPath id="${id}"><ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}"/></clipPath>
  <g clip-path="url(#${id})">
    <polygon points="${x1},${y1} ${x2},${y2} ${x2},${cy - 40} ${x1},${cy - 40}" fill="${p.base}"/>
  </g>
  <ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="none" ${o}/>
  <line x1="${x1 + 4 * dir}" y1="${y1 - 0.6}" x2="${x2 - 4 * dir}" y2="${y2 + 2.6}" stroke="${C.outline}" stroke-width="5" stroke-linecap="round"/>`;
  }
  return s;
}

function mouth(mood, p) {
  const st = `fill="none" stroke="${C.outline}" stroke-width="7" stroke-linecap="round"`;
  switch (mood) {
    case "normaal":
      return `<path d="M112 162 Q128 176 144 162" ${st}/>`;
    case "blij":
      return `<clipPath id="mond${p.id}"><path d="M100 154 Q128 200 156 154 Z"/></clipPath>
  <path d="M100 154 Q128 200 156 154 Z" fill="${C.outline}"/>
  <ellipse cx="128" cy="184" rx="18" ry="11" fill="${C.tongue}" clip-path="url(#mond${p.id})"/>
  <path d="M100 154 Q128 200 156 154 Z" fill="none" stroke="${C.outline}" stroke-width="6" stroke-linejoin="round"/>`;
    case "geschrokken":
      return `<ellipse cx="128" cy="172" rx="11" ry="15" fill="${C.outline}"/>`;
    case "verdrietig":
      return `<path d="M112 174 Q128 160 144 174" ${st}/>`;
  }
}

function drop(x, y, scale = 1) {
  // waterdruppel (zweet of traan)
  return `<path transform="translate(${x} ${y}) scale(${scale})" d="M0 -18 C8 -6 12 2 12 8 A12 12 0 0 1 -12 8 C-12 2 -8 -6 0 -18 Z" fill="${C.water}" stroke="${C.outline}" stroke-width="4" stroke-linejoin="round"/>
  <circle cx="${x - 4 * scale}" cy="${y + 6 * scale}" r="${3 * scale}" fill="${C.white}"/>`;
}

function blob(name, p, mood, { shadow = true } = {}) {
  const cid = `body${p.id}${mood}`;
  return `<defs><clipPath id="${cid}"><path d="${BODY}"/></clipPath></defs>
  ${shadow ? `<ellipse cx="128" cy="232" rx="82" ry="12" fill="#000" opacity="0.25"/>` : ""}
  ${extraFor(p)}
  <path d="${BODY}" fill="${p.base}"/>
  <g clip-path="url(#${cid})">
    <ellipse cx="160" cy="236" rx="128" ry="70" fill="${p.shade}"/>
    <ellipse cx="86" cy="86" rx="24" ry="14" transform="rotate(-35 86 86)" fill="${C.white}" opacity="0.65"/>
    <circle cx="112" cy="68" r="6" fill="${C.white}" opacity="0.65"/>
  </g>
  <path d="${BODY}" fill="none" stroke="${C.outline}" stroke-width="${LINE}" stroke-linejoin="round"/>
  <ellipse cx="78" cy="152" rx="13" ry="8" fill="${C.blush}" opacity="0.6"/>
  <ellipse cx="178" cy="152" rx="13" ry="8" fill="${C.blush}" opacity="0.6"/>
  ${eye(100, 124, mood, p, "L")}
  ${eye(156, 124, mood, p, "R")}
  ${mouth(mood, p)}
  ${mood === "geschrokken" ? drop(206, 86, 1.1) : ""}
  ${mood === "verdrietig" ? drop(84, 162, 0.8) : ""}`;
}

const MOODS = ["normaal", "blij", "geschrokken", "verdrietig"];
for (const [name, p] of Object.entries(PLAYERS)) {
  for (const mood of MOODS) {
    save(`blob_${name}_${mood}.svg`, svg(256, 256, blob(name, p, mood)));
  }
}

// ---------- Bumper-bal (Bumper Arena, van bovenaf) ----------
for (const [name, p] of Object.entries(PLAYERS)) {
  const id = `bal${p.id}`;
  save(`bumper_${name}.svg`, svg(256, 256, `<defs>
    <clipPath id="${id}"><circle cx="128" cy="128" r="104"/></clipPath>
  </defs>
  <circle cx="128" cy="128" r="104" fill="${p.base}"/>
  <g clip-path="url(#${id})">
    <circle cx="160" cy="168" r="120" fill="none" stroke="${p.shade}" stroke-width="40"/>
    <ellipse cx="86" cy="80" rx="28" ry="16" transform="rotate(-40 86 80)" fill="#fff" opacity="0.6"/>
  </g>
  <circle cx="128" cy="128" r="104" fill="none" stroke="${C.outline}" stroke-width="${LINE}"/>
  <circle cx="128" cy="128" r="116" fill="none" stroke="${C.white}" stroke-width="6" stroke-dasharray="18 14" opacity="0.8"/>
  ${eye(104, 118, "normaal", p, "L")}
  ${eye(152, 118, "normaal", p, "R")}
  <path d="M114 156 Q128 168 142 156" fill="none" stroke="${C.outline}" stroke-width="7" stroke-linecap="round"/>`));
}

// ---------- Kart (Tap Race, zijaanzicht, met blob-chauffeur) ----------
function wheel(cx) {
  return `<circle cx="${cx}" cy="148" r="26" fill="${C.outline}"/>
  <circle cx="${cx}" cy="148" r="11" fill="${C.silver}"/>
  <circle cx="${cx - 3}" cy="145" r="3" fill="#fff"/>`;
}
for (const [name, p] of Object.entries(PLAYERS)) {
  const o = `stroke="${C.outline}" stroke-width="${LINE}" stroke-linejoin="round"`;
  save(`kart_${name}.svg`, svg(256, 192, `<ellipse cx="128" cy="176" rx="104" ry="10" fill="#000" opacity="0.25"/>
  <!-- chauffeur: mini-blob -->
  <g transform="translate(70 4) scale(0.42)">${blob(name, p, "blij", { shadow: false }).replace(/id="(body|lid|mond)/g, 'id="k$1').replace(/url\(#(body|lid|mond)/g, "url(#k$1")}</g>
  <!-- spoiler -->
  <path d="M30 88 L22 60 L58 60 L56 96" fill="${p.shade}" ${o}/>
  <!-- carrosserie -->
  <path d="M24 140 C20 112 34 96 60 96 L120 96 C140 96 150 80 176 80 L198 80 C226 82 240 108 236 140 Z" fill="${p.base}" ${o}/>
  <path d="M40 132 L224 132" stroke="${p.shade}" stroke-width="10" stroke-linecap="round"/>
  <circle cx="200" cy="108" r="12" fill="#fff" stroke="${C.outline}" stroke-width="5"/>
  <text x="200" y="114" font-family="Arial Black, Arial" font-weight="900" font-size="16" text-anchor="middle" fill="${C.outline}">${p.id}</text>
  <ellipse cx="80" cy="108" rx="18" ry="6" fill="#fff" opacity="0.5"/>
  <!-- uitlaatwolkjes -->
  <circle cx="14" cy="128" r="9" fill="#fff" opacity="0.7"/>
  <circle cx="4" cy="116" r="6" fill="#fff" opacity="0.5"/>
  ${wheel(66)}
  ${wheel(192)}`));
}

// ---------- Arena (Bumper Arena, van bovenaf) ----------
{
  const segs = 24;
  let ring = "";
  for (let i = 0; i < segs; i++) {
    const a1 = (i / segs) * Math.PI * 2, a2 = ((i + 1) / segs) * Math.PI * 2;
    const R = 500, r = 450, c = 512;
    const pt = (rad, a) => `${(c + Math.cos(a) * rad).toFixed(1)},${(c + Math.sin(a) * rad).toFixed(1)}`;
    ring += `<path d="M${pt(R, a1)} A${R} ${R} 0 0 1 ${pt(R, a2)} L${pt(r, a2)} A${r} ${r} 0 0 0 ${pt(r, a1)} Z" fill="${i % 2 ? C.white : C.pink}"/>`;
  }
  save("arena.svg", svg(1024, 1024, `<defs>
    <radialGradient id="vloer" cx="50%" cy="45%" r="55%">
      <stop offset="0" stop-color="${C.bgLight}"/><stop offset="1" stop-color="${C.bg}"/>
    </radialGradient>
  </defs>
  ${ring}
  <circle cx="512" cy="512" r="500" fill="none" stroke="${C.outline}" stroke-width="14"/>
  <circle cx="512" cy="512" r="450" fill="url(#vloer)" stroke="${C.outline}" stroke-width="14"/>
  <circle cx="512" cy="512" r="300" fill="none" stroke="${C.cyan}" stroke-width="10" stroke-dasharray="40 30" opacity="0.5"/>
  <circle cx="512" cy="512" r="120" fill="none" stroke="${C.pink}" stroke-width="10" opacity="0.5"/>
  <path d="M512 452 L527 497 L574 497 L536 525 L551 570 L512 542 L473 570 L488 525 L450 497 L497 497 Z" fill="${C.gold}" opacity="0.7"/>`));
}

// ---------- Finish-vlag-tegel (Tap Race) ----------
{
  let cells = "";
  for (let y = 0; y < 8; y++) for (let x = 0; x < 2; x++)
    cells += `<rect x="${x * 32}" y="${y * 32}" width="32" height="32" fill="${(x + y) % 2 ? C.outline : C.white}"/>`;
  save("finish.svg", svg(64, 256, cells));
}

// ---------- Podium ----------
{
  const blok = (x, h, kleur, nr) => `<rect x="${x}" y="${300 - h}" width="180" height="${h}" rx="16" fill="${kleur}" stroke="${C.outline}" stroke-width="${LINE}"/>
  <rect x="${x + 12}" y="${300 - h + 12}" width="156" height="16" rx="8" fill="#fff" opacity="0.45"/>
  <text x="${x + 90}" y="${300 - h + 100}" font-family="Arial Black, Arial" font-weight="900" font-size="80" text-anchor="middle" fill="${C.outline}">${nr}</text>`;
  save("podium.svg", svg(580, 310, `${blok(200, 260, C.gold, 1)}${blok(10, 190, C.silver, 2)}${blok(390, 140, C.bronze, 3)}
  <path d="M290 10 L302 28 L322 22 L314 42 L332 54 L310 58 L310 80 L290 66 L270 80 L270 58 L248 54 L266 42 L258 22 L278 28 Z" fill="${C.gold}" stroke="${C.outline}" stroke-width="5" stroke-linejoin="round"/>`));
}

// ---------- Achtergrond (1920x1080) met confetti ----------
{
  // vaste "random" zodat de achtergrond elke keer hetzelfde wordt
  let seed = 7;
  const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);
  const kleuren = [C.pink, C.cyan, C.orange, C.gold, "#FF4D5E", "#3D8BFF", "#34D07B"];
  let confetti = "";
  for (let i = 0; i < 90; i++) {
    const x = (rnd() * 1920).toFixed(0), y = (rnd() * 1080).toFixed(0);
    const k = kleuren[Math.floor(rnd() * kleuren.length)];
    const rot = (rnd() * 360).toFixed(0);
    const s = 0.6 + rnd() * 1.2;
    const vorm = Math.floor(rnd() * 4);
    let shape;
    if (vorm === 0) shape = `<circle r="${(7 * s).toFixed(1)}" fill="${k}"/>`;
    else if (vorm === 1) shape = `<rect x="${-10 * s}" y="${-4 * s}" width="${20 * s}" height="${8 * s}" rx="${3 * s}" fill="${k}"/>`;
    else if (vorm === 2) shape = `<path d="M0 ${-12 * s} L${3.5 * s} ${-3.5 * s} L${12 * s} 0 L${3.5 * s} ${3.5 * s} L0 ${12 * s} L${-3.5 * s} ${3.5 * s} L${-12 * s} 0 L${-3.5 * s} ${-3.5 * s} Z" fill="${k}"/>`;
    else shape = `<path d="M${-14 * s} 0 Q${-7 * s} ${-9 * s} 0 0 T${14 * s} 0" fill="none" stroke="${k}" stroke-width="${4 * s}" stroke-linecap="round"/>`;
    confetti += `<g transform="translate(${x} ${y}) rotate(${rot})" opacity="${(0.25 + rnd() * 0.35).toFixed(2)}">${shape}</g>`;
  }
  save("achtergrond.svg", svg(1920, 1080, `<defs>
    <radialGradient id="bg" cx="50%" cy="40%" r="75%">
      <stop offset="0" stop-color="${C.bgLight}"/><stop offset="0.6" stop-color="${C.bg}"/><stop offset="1" stop-color="${C.bgDark}"/>
    </radialGradient>
  </defs>
  <rect width="1920" height="1080" fill="url(#bg)"/>
  ${confetti}`));
}

// Palet ook als JSON, handig voor de stijlgids (en later voor Unity)
fs.writeFileSync(path.join(OUT, "palet.json"), JSON.stringify({ players: PLAYERS, kleuren: C }, null, 2));

console.log("Klaar! SVG's staan in", OUT);
