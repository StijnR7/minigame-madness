// Maakt alle SVG-art voor Minigame Madness.
// Draaien:  node art/tools/generate.js   (vanuit de repo-map)
// Uitvoer:  art/svg/*.svg  en  server/public/skins/*.svg (voor de telefoon)
//
// Waarom een script i.p.v. losse tekeningen? Zo staan alle kleuren en maten op één plek.
// Kleur aanpassen = hieronder 1 regel wijzigen en opnieuw draaien.

const fs = require("fs");
const path = require("path");

const OUT = path.join(__dirname, "..", "svg");
const PHONE_OUT = path.join(__dirname, "..", "..", "server", "public", "skins");
fs.mkdirSync(OUT, { recursive: true });
fs.mkdirSync(PHONE_OUT, { recursive: true });

// ---------- Palet ----------
// Spelerkleuren: zelfde "base" als PlayerInfo.cs en controller.html! (houd ze gelijk)
// De spelerkleur zit in de SJAAL van je dier (en in je kart/bumper).
const PLAYERS = {
  rood:  { id: 1, base: "#FF4D5E", shade: "#D62845", light: "#FF8A96" },
  blauw: { id: 2, base: "#3D8BFF", shade: "#1F5FD6", light: "#8CBBFF" },
  groen: { id: 3, base: "#34D07B", shade: "#1A9E57", light: "#8BEDB4" },
  geel:  { id: 4, base: "#FFCC00", shade: "#E59A00", light: "#FFE36E" },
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
  beak: "#FFA62B",
  dark: "#262338",
};

const LINE = 8; // dikte van de outline (in een 256px tekening)
const O = (w = LINE) => `stroke="${C.outline}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;

function svg(w, h, body) {
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}">\n${body}\n</svg>\n`;
}
function save(name, content) {
  fs.writeFileSync(path.join(OUT, name), content);
}

// Boonvormig lijf (rond, onderkant breed). t = bovenkant, b = onderkant, hw = halve breedte.
function bean(t, b, hw) {
  const h = b - t, c = 128;
  return `M${c} ${t} C${c + hw * 0.64} ${t} ${c + hw} ${t + h * 0.32} ${c + hw} ${t + h * 0.64} ` +
    `C${c + hw} ${b - h * 0.1} ${c + hw * 0.6} ${b} ${c} ${b} C${c - hw * 0.6} ${b} ${c - hw} ${b - h * 0.1} ${c - hw} ${t + h * 0.64} ` +
    `C${c - hw} ${t + h * 0.32} ${c - hw * 0.64} ${t} ${c} ${t} Z`;
}

// ---------- Gezicht: ogen ----------
// Getekend rond (0,0); de aanroeper schuift/schaalt het oog op zijn plek.
// lid = kleur van de huid rond het oog (voor het hangende ooglid bij "verdrietig").
function eye(mood, lid, uid, side) {
  const o = `stroke="${C.outline}" stroke-width="5"`;
  if (mood === "blij") {
    return `<path d="M-15 6 Q0 -14 15 6" fill="none" stroke="${C.outline}" stroke-width="7" stroke-linecap="round"/>`;
  }
  const rx = mood === "geschrokken" ? 21 : 17;
  const ry = mood === "geschrokken" ? 25 : 22;
  const pr = mood === "geschrokken" ? 6 : 10;
  const px = mood === "geschrokken" ? 0 : 3;
  const py = mood === "verdrietig" ? 7 : mood === "geschrokken" ? 0 : 3;
  let s = `<ellipse rx="${rx}" ry="${ry}" fill="${C.white}" ${o}/>
    <circle cx="${px}" cy="${py}" r="${pr}" fill="${C.outline}"/>
    <circle cx="${px - 3}" cy="${py - 4}" r="${pr > 7 ? 4 : 2.5}" fill="${C.white}"/>`;
  if (mood === "verdrietig") {
    // hangend ooglid: buitenkant lager dan binnenkant
    const dir = side === "L" ? 1 : -1;
    const x1 = -22 * dir, y1 = -2, x2 = 22 * dir, y2 = -16;
    const id = `lid${uid}${side}`;
    s += `
    <clipPath id="${id}"><ellipse rx="${rx}" ry="${ry}"/></clipPath>
    <polygon clip-path="url(#${id})" points="${x1},${y1} ${x2},${y2} ${x2},-40 ${x1},-40" fill="${lid}"/>
    <ellipse rx="${rx}" ry="${ry}" fill="none" ${o}/>
    <line x1="${x1 + 4 * dir}" y1="${y1 - 0.6}" x2="${x2 - 4 * dir}" y2="${y2 + 2.6}" stroke="${C.outline}" stroke-width="5" stroke-linecap="round"/>`;
  }
  return s;
}

// ---------- Gezicht: monden (getekend rond (128,162), daarna verschoven/geschaald) ----------
function mouth(mood, uid) {
  const st = `fill="none" stroke="${C.outline}" stroke-width="7" stroke-linecap="round"`;
  switch (mood) {
    case "normaal": return `<path d="M112 162 Q128 176 144 162" ${st}/>`;
    case "blij": return `<clipPath id="mond${uid}"><path d="M100 154 Q128 200 156 154 Z"/></clipPath>
    <path d="M100 154 Q128 200 156 154 Z" fill="${C.outline}"/>
    <ellipse cx="128" cy="184" rx="18" ry="11" fill="${C.tongue}" clip-path="url(#mond${uid})"/>
    <path d="M100 154 Q128 200 156 154 Z" fill="none" stroke="${C.outline}" stroke-width="6" stroke-linejoin="round"/>`;
    case "geschrokken": return `<ellipse cx="128" cy="172" rx="11" ry="15" fill="${C.outline}"/>`;
    case "verdrietig": return `<path d="M112 174 Q128 160 144 174" ${st}/>`;
  }
}

// Snavel (pinguïn, uil). Getekend rond (128,146).
function beak(mood) {
  const f = `fill="${C.beak}" ${O(5)}`;
  switch (mood) {
    case "normaal": return `<path d="M112 140 Q128 132 144 140 Q128 164 112 140 Z" ${f}/>`;
    case "blij": return `<ellipse cx="128" cy="150" rx="12" ry="9" fill="${C.outline}"/>
    <path d="M114 151 Q128 170 142 151 Q128 157 114 151 Z" ${f}/>
    <path d="M110 138 Q128 128 146 138 Q128 150 110 138 Z" ${f}/>`;
    case "geschrokken": return `<ellipse cx="128" cy="154" rx="10" ry="13" fill="${C.outline}"/>
    <path d="M116 162 Q128 176 140 162 Q128 167 116 162 Z" ${f}/>
    <path d="M110 138 Q128 128 146 138 Q128 150 110 138 Z" ${f}/>`;
    case "verdrietig": return `<path d="M114 145 Q128 139 142 145 Q128 166 114 145 Z" ${f}/>`;
  }
}

// Haaienbek met tandjes. Getekend rond (128,162).
function sharkMouth(mood) {
  // tandjes langs de bovenrand van een kwadratische curve (x0,y0) -> (128,cy) -> (x1,y0)
  const teeth = (x0, y0, cy, n, size = 7) => {
    let s = "";
    for (let i = 1; i <= n; i++) {
      const t = i / (n + 1);
      const x = x0 + (256 - 2 * x0) * t;
      const y = y0 + 2 * (cy - y0) * t * (1 - t);
      s += `<path d="M${(x - size * 0.7).toFixed(1)} ${(y - 1).toFixed(1)} L${x.toFixed(1)} ${(y + size).toFixed(1)} L${(x + size * 0.7).toFixed(1)} ${(y - 1).toFixed(1)} Z" fill="#fff"/>`;
    }
    return s;
  };
  const edge = `fill="none" ${O(5)}`;
  switch (mood) {
    case "normaal": return `<path d="M96 156 Q128 188 160 156 Q128 168 96 156 Z" fill="${C.outline}"/>${teeth(96, 156, 162, 5)}<path d="M96 156 Q128 188 160 156 Q128 168 96 156 Z" ${edge}/>`;
    case "blij": return `<path d="M88 150 Q128 204 168 150 Q128 166 88 150 Z" fill="${C.outline}"/>
    <ellipse cx="128" cy="182" rx="16" ry="7" fill="${C.tongue}"/>${teeth(88, 150, 158, 6, 9)}<path d="M88 150 Q128 204 168 150 Q128 166 88 150 Z" ${edge}/>`;
    case "geschrokken": return `<ellipse cx="128" cy="172" rx="16" ry="20" fill="${C.outline}"/>
    <path d="M118 156 L122 164 L126 156 Z M130 156 L134 164 L138 156 Z" fill="#fff"/>
    <ellipse cx="128" cy="172" rx="16" ry="20" ${edge}/>`;
    case "verdrietig": return `<path d="M102 178 Q128 156 154 178 Q128 170 102 178 Z" fill="${C.outline}"/>${teeth(102, 172, 164, 3, 5)}<path d="M102 178 Q128 156 154 178 Q128 170 102 178 Z" ${edge}/>`;
  }
}

function drop(x, y, scale = 1) {
  // waterdruppel (zweet of traan)
  return `<path transform="translate(${x} ${y}) scale(${scale})" d="M0 -18 C8 -6 12 2 12 8 A12 12 0 0 1 -12 8 C-12 2 -8 -6 0 -18 Z" fill="${C.water}" stroke="${C.outline}" stroke-width="4" stroke-linejoin="round"/>
  <circle cx="${x - 4 * scale}" cy="${y + 6 * scale}" r="${3 * scale}" fill="${C.white}"/>`;
}

// Sjaal in de spelerkleur. y = bovenkant midden-ish, x1/x2 = uiteinden (net buiten het lijf).
function scarf(p, { y, x1, x2 }) {
  const k = x2 - 40; // waar de knoop zit
  return `<path d="M${k} ${y + 16} L${k - 12} ${y + 58} L${k + 10} ${y + 56} Z" fill="${p.base}" ${O(6)}/>
  <path d="M${k + 4} ${y + 18} L${k + 22} ${y + 56} L${k + 36} ${y + 46} Z" fill="${p.shade}" ${O(6)}/>
  <path d="M${x1} ${y} Q128 ${y + 18} ${x2} ${y} L${x2} ${y + 24} Q128 ${y + 42} ${x1} ${y + 24} Z" fill="${p.base}" ${O(6)}/>
  <path d="M${x1 + 8} ${y + 12} Q128 ${y + 30} ${x2 - 8} ${y + 12}" fill="none" stroke="${p.light}" stroke-width="4" stroke-linecap="round" stroke-dasharray="10 9"/>
  <circle cx="${k + 4}" cy="${y + 20}" r="11" fill="${p.shade}" ${O(6)}/>`;
}

// ---------- De 8 dieren ----------
// Volgorde = skin-nummer (0-7). Zelfde volgorde als SKINS in controller.html en PlayerInfo.SkinNames!
//
// Elk dier:
//   fill     = huidkleur, body = vorm van het lijf
//   behind   = achter het lijf (oren, staart, vinnen)
//   inside   = op het lijf, binnen de outline (buik, strepen)
//   front    = voor het lijf (armen, pootjes, ogen-bulten)
//   face     = { lx, rx, ey, es = oog-schaal, my, ms = mond-schaal, mouth: "mond"|"snavel"|"haai", lid, blush }
//   faceBack = onder de ogen (snuit, oogvlekken), faceFront = boven de mond (neusje, snorharen)
//   scarf    = waar de sjaal zit
const ANIMALS = {
  vos: {
    fill: "#FF8A3D",
    body: bean(64, 224, 90),
    // dikke pluimstaart rechts, met witte punt
    behind: `<path d="M194 214 Q272 222 252 132 Q244 92 214 98 Q236 132 216 160 Q206 178 194 186 Z" fill="#FF8A3D" ${O()}/>
  <path d="M252 132 Q244 92 214 98 Q226 112 230 126 Q242 124 252 132 Z" fill="#FFF4E6" ${O(5)}/>
  <path d="M54 110 L42 20 L118 66 Z" fill="#FF8A3D" ${O()}/>
  <path d="M202 110 L214 20 L138 66 Z" fill="#FF8A3D" ${O()}/>
  <path d="M60 92 L52 40 L98 66 Z" fill="#5A2E1A"/>
  <path d="M196 92 L204 40 L158 66 Z" fill="#5A2E1A"/>`,
    inside: `<path d="M20 146 Q76 130 128 172 Q180 130 236 146 L236 260 L20 260 Z" fill="#FFF4E6"/>
  <path d="M20 146 Q76 130 128 172 Q180 130 236 146" fill="none" stroke="#E6D2BE" stroke-width="4"/>`,
    faceFront: `<ellipse cx="128" cy="154" rx="9" ry="6" fill="${C.outline}"/>`,
    face: { lx: 100, rx: 156, ey: 124, es: 0.95, my: 168, ms: 0.8, mouth: "mond", lid: "#FF8A3D" },
    scarf: { y: 194, x1: 40, x2: 216 },
  },
  panda: {
    fill: "#FFFFFF",
    body: bean(56, 224, 94),
    behind: `<circle cx="62" cy="74" r="28" fill="${C.dark}" ${O()}/><circle cx="194" cy="74" r="28" fill="${C.dark}" ${O()}/>`,
    front: `<ellipse cx="40" cy="186" rx="17" ry="30" transform="rotate(18 40 186)" fill="${C.dark}" ${O(6)}/>
  <ellipse cx="216" cy="186" rx="17" ry="30" transform="rotate(-18 216 186)" fill="${C.dark}" ${O(6)}/>`,
    faceBack: `<ellipse cx="98" cy="128" rx="25" ry="32" transform="rotate(28 98 128)" fill="${C.dark}"/>
  <ellipse cx="158" cy="128" rx="25" ry="32" transform="rotate(-28 158 128)" fill="${C.dark}"/>`,
    faceFront: `<path d="M118 150 Q128 144 138 150 Q128 164 118 150 Z" fill="${C.dark}" ${O(3)}/>`,
    face: { lx: 100, rx: 156, ey: 126, es: 0.85, my: 172, ms: 0.75, mouth: "mond", lid: C.dark },
    scarf: { y: 196, x1: 40, x2: 216 },
  },
  kikker: {
    fill: "#7ED957",
    body: bean(80, 224, 104),
    behind: `<circle cx="86" cy="86" r="34" fill="#7ED957" ${O()}/><circle cx="170" cy="86" r="34" fill="#7ED957" ${O()}/>`,
    // bulten nog eens zonder outline eroverheen, zodat de lijf-lijn er niet doorheen loopt
    front: `<circle cx="86" cy="88" r="29" fill="#7ED957"/><circle cx="170" cy="88" r="29" fill="#7ED957"/>
  <ellipse cx="72" cy="68" rx="9" ry="5" transform="rotate(-30 72 68)" fill="#fff" opacity="0.6"/>`,
    inside: `<ellipse cx="128" cy="216" rx="76" ry="46" fill="#D4F7A8"/>`,
    face: { lx: 86, rx: 170, ey: 86, es: 1.05, my: 146, ms: 1.2, mouth: "mond", lid: "#7ED957", blush: [58, 198, 136] },
    scarf: { y: 198, x1: 28, x2: 228 },
  },
  pinguin: {
    fill: "#2E3F73",
    body: bean(40, 224, 86),
    behind: `<ellipse cx="44" cy="152" rx="16" ry="42" transform="rotate(22 44 152)" fill="#2E3F73" ${O()}/>
  <ellipse cx="212" cy="152" rx="16" ry="42" transform="rotate(-22 212 152)" fill="#2E3F73" ${O()}/>`,
    inside: `<path d="M128 94 C98 62 52 86 58 132 C62 182 82 230 128 230 C174 230 194 182 198 132 C204 86 158 62 128 94 Z" fill="#fff"/>`,
    front: `<ellipse cx="98" cy="226" rx="24" ry="11" fill="${C.beak}" ${O(5)}/><ellipse cx="158" cy="226" rx="24" ry="11" fill="${C.beak}" ${O(5)}/>`,
    face: { lx: 102, rx: 154, ey: 118, es: 0.9, my: 146, ms: 1, mouth: "snavel", lid: "#fff" },
    scarf: { y: 172, x1: 44, x2: 212 },
  },
  kat: {
    fill: "#A9AFCB",
    body: bean(58, 224, 92),
    // staart rechts omhoog, met een vrij uiteinde (anders lijkt het een handvat)
    behind: `<path d="M196 212 Q256 212 250 152 Q248 120 234 98" fill="none" stroke="${C.outline}" stroke-width="30" stroke-linecap="round"/>
  <path d="M196 212 Q256 212 250 152 Q248 120 234 98" fill="none" stroke="#A9AFCB" stroke-width="15" stroke-linecap="round"/>
  <path d="M249 140 L253 156 M246 120 L251 128" stroke="#7C83A6" stroke-width="6" stroke-linecap="round"/>
  <path d="M56 108 L60 30 L118 70 Z" fill="#A9AFCB" ${O()}/>
  <path d="M200 108 L196 30 L138 70 Z" fill="#A9AFCB" ${O()}/>
  <path d="M66 90 L68 48 L100 70 Z" fill="${C.blush}"/>
  <path d="M190 90 L188 48 L156 70 Z" fill="${C.blush}"/>`,
    inside: `<path d="M116 62 L118 84 M128 58 L128 84 M140 62 L138 84" stroke="#7C83A6" stroke-width="7" stroke-linecap="round"/>
  <path d="M30 120 L52 126 M28 140 L50 142 M226 120 L204 126 M228 140 L206 142" stroke="#7C83A6" stroke-width="7" stroke-linecap="round"/>`,
    faceBack: `<ellipse cx="128" cy="164" rx="32" ry="19" fill="#fff"/>`,
    faceFront: `<path d="M121 148 L135 148 L128 156 Z" fill="${C.tongue}" ${O(3)}/>
  <path d="M86 160 L46 152 M86 168 L46 172 M170 160 L210 152 M170 168 L210 172" stroke="${C.outline}" stroke-width="4" stroke-linecap="round"/>`,
    face: { lx: 100, rx: 156, ey: 122, es: 1, my: 168, ms: 0.7, mouth: "mond", lid: "#A9AFCB" },
    scarf: { y: 196, x1: 40, x2: 216 },
  },
  beer: {
    fill: "#A0663A",
    body: bean(54, 224, 96),
    behind: `<circle cx="64" cy="72" r="26" fill="#A0663A" ${O()}/><circle cx="192" cy="72" r="26" fill="#A0663A" ${O()}/>
  <circle cx="66" cy="74" r="12" fill="#E8C39E"/><circle cx="190" cy="74" r="12" fill="#E8C39E"/>`,
    inside: `<ellipse cx="128" cy="234" rx="64" ry="46" fill="#E8C39E"/>`,
    faceBack: `<ellipse cx="128" cy="164" rx="40" ry="28" fill="#E8C39E" ${O(5)}/>`,
    faceFront: `<ellipse cx="128" cy="150" rx="12" ry="8" fill="${C.outline}"/><ellipse cx="124" cy="147" rx="4" ry="2" fill="#fff" opacity="0.7"/>`,
    face: { lx: 98, rx: 158, ey: 118, es: 0.95, my: 170, ms: 0.65, mouth: "mond", lid: "#A0663A" },
    scarf: { y: 198, x1: 36, x2: 220 },
  },
  uil: {
    fill: "#7B5EA7",
    body: bean(50, 224, 92),
    behind: `<path d="M68 86 L46 22 L110 60 Z" fill="#7B5EA7" ${O()}/><path d="M188 86 L210 22 L146 60 Z" fill="#7B5EA7" ${O()}/>`,
    inside: `<ellipse cx="128" cy="218" rx="64" ry="58" fill="#D9C7EF"/>
  <path d="M106 222 q6 8 12 0 M138 222 q6 8 12 0 M122 240 q6 8 12 0" fill="none" stroke="#A58BCB" stroke-width="5" stroke-linecap="round"/>`,
    front: `<path d="M42 140 Q28 190 62 218 Q56 180 66 146 Z" fill="#5E4588" ${O(6)}/>
  <path d="M214 140 Q228 190 194 218 Q200 180 190 146 Z" fill="#5E4588" ${O(6)}/>`,
    faceBack: `<circle cx="98" cy="120" r="34" fill="#F5E6C8" ${O(6)}/><circle cx="158" cy="120" r="34" fill="#F5E6C8" ${O(6)}/>`,
    face: { lx: 98, rx: 158, ey: 120, es: 1.05, my: 150, ms: 0.8, mouth: "snavel", lid: "#F5E6C8", blush: [62, 194, 156] },
    scarf: { y: 182, x1: 40, x2: 216 },
  },
  haai: {
    fill: "#6F8FB8",
    body: bean(62, 224, 96),
    behind: `<path d="M98 72 Q126 0 172 16 Q150 38 158 74 Z" fill="#6F8FB8" ${O()}/>
  <path d="M46 166 L4 196 L56 202 Z" fill="#6F8FB8" ${O()}/>
  <path d="M210 166 L252 196 L200 202 Z" fill="#6F8FB8" ${O()}/>`,
    inside: `<path d="M20 150 Q128 204 236 150 L236 260 L20 260 Z" fill="#F2F6FB"/>`,
    front: `<path d="M196 112 Q188 124 196 136 M206 108 Q198 122 206 136 M216 108 Q209 120 214 132" fill="none" stroke="${C.outline}" stroke-width="4" stroke-linecap="round"/>`,
    face: { lx: 98, rx: 154, ey: 116, es: 0.85, my: 166, ms: 1, mouth: "haai", lid: "#6F8FB8" },
    scarf: { y: 200, x1: 38, x2: 218 },
  },
};
const SKIN_KEYS = Object.keys(ANIMALS);

function animal(key, p, mood, { shadow = true, withScarf = true } = {}) {
  const a = ANIMALS[key];
  const f = a.face;
  const uid = `${key}${p.id}${mood}`;
  const blush = f.blush || [f.lx - 24, f.rx + 24, f.ey + 30];
  const eyeAt = (x, side) => `<g transform="translate(${x} ${f.ey}) scale(${f.es})">${eye(mood, f.lid, uid, side)}</g>`;
  let m;
  if (f.mouth === "snavel") m = `<g transform="translate(128 ${f.my}) scale(${f.ms}) translate(-128 -146)">${beak(mood)}</g>`;
  else if (f.mouth === "haai") m = `<g transform="translate(128 ${f.my}) scale(${f.ms}) translate(-128 -162)">${sharkMouth(mood)}</g>`;
  else m = `<g transform="translate(128 ${f.my}) scale(${f.ms}) translate(-128 -162)">${mouth(mood, uid)}</g>`;
  return `<defs><clipPath id="b${uid}"><path d="${a.body}"/></clipPath></defs>
  ${shadow ? `<ellipse cx="128" cy="236" rx="84" ry="12" fill="#000" opacity="0.25"/>` : ""}
  ${a.behind || ""}
  <path d="${a.body}" fill="${a.fill}"/>
  <g clip-path="url(#b${uid})">
    ${a.inside || ""}
    <ellipse cx="164" cy="240" rx="130" ry="64" fill="${C.outline}" opacity="0.14"/>
    <ellipse cx="88" cy="${f.ey - 40}" rx="22" ry="12" transform="rotate(-35 88 ${f.ey - 40})" fill="#fff" opacity="0.55"/>
  </g>
  <path d="${a.body}" fill="none" ${O()}/>
  ${a.front || ""}
  ${withScarf ? scarf(p, a.scarf) : ""}
  <ellipse cx="${blush[0]}" cy="${blush[2]}" rx="13" ry="8" fill="${C.blush}" opacity="0.6"/>
  <ellipse cx="${blush[1]}" cy="${blush[2]}" rx="13" ry="8" fill="${C.blush}" opacity="0.6"/>
  ${a.faceBack || ""}
  ${eyeAt(f.lx, "L")}
  ${eyeAt(f.rx, "R")}
  ${m}
  ${a.faceFront || ""}
  ${mood === "geschrokken" ? drop(f.rx + 46, f.ey - 34, 1) : ""}
  ${mood === "verdrietig" ? drop(f.lx - 12, f.ey + 40, 0.8) : ""}`;
}

// Oude bestanden opruimen (bijv. als een skin hernoemd is)
for (const f of fs.readdirSync(OUT)) if (/^(blob|skin|kart|bumper)_.*\.svg$/.test(f)) fs.unlinkSync(path.join(OUT, f));
for (const f of fs.readdirSync(PHONE_OUT)) if (f.endsWith(".svg")) fs.unlinkSync(path.join(PHONE_OUT, f));

// Alle dieren in alle spelerkleuren en gezichten: skin_<dier>_<kleur>_<gezicht>.svg
// Plus gezicht "normaal" voor de telefoon: server/public/skins/<dier>_<kleur>.svg
const MOODS = ["normaal", "blij", "geschrokken", "verdrietig"];
for (const key of SKIN_KEYS) {
  for (const [name, p] of Object.entries(PLAYERS)) {
    for (const mood of MOODS) {
      const s = svg(256, 256, animal(key, p, mood));
      save(`skin_${key}_${name}_${mood}.svg`, s);
      if (mood === "normaal") fs.writeFileSync(path.join(PHONE_OUT, `${key}_${name}.svg`), s);
    }
  }
}

// ---------- Kart (Tap Race, zijaanzicht) ----------
// Zonder bestuurder: in Unity zet je het dier (sprite) in de stoel. Zo hoef je geen 32 karts te maken.
function wheel(cx) {
  return `<circle cx="${cx}" cy="148" r="26" fill="${C.outline}"/>
  <circle cx="${cx}" cy="148" r="11" fill="${C.silver}"/>
  <circle cx="${cx - 3}" cy="145" r="3" fill="#fff"/>`;
}
for (const [name, p] of Object.entries(PLAYERS)) {
  save(`kart_${name}.svg`, svg(256, 192, `<ellipse cx="128" cy="176" rx="104" ry="10" fill="#000" opacity="0.25"/>
  <path d="M30 88 L22 60 L58 60 L56 96" fill="${p.shade}" ${O()}/>
  <path d="M24 140 C20 112 34 96 60 96 L120 96 C140 96 150 80 176 80 L198 80 C226 82 240 108 236 140 Z" fill="${p.base}" ${O()}/>
  <path d="M72 100 Q100 90 124 100" fill="none" stroke="${p.shade}" stroke-width="10" stroke-linecap="round"/>
  <path d="M40 132 L224 132" stroke="${p.shade}" stroke-width="10" stroke-linecap="round"/>
  <circle cx="200" cy="108" r="12" fill="#fff" stroke="${C.outline}" stroke-width="5"/>
  <text x="200" y="114" font-family="Arial Black, Arial" font-weight="900" font-size="16" text-anchor="middle" fill="${C.outline}">${p.id}</text>
  <ellipse cx="160" cy="96" rx="14" ry="5" fill="#fff" opacity="0.5"/>
  <circle cx="14" cy="128" r="9" fill="#fff" opacity="0.7"/>
  <circle cx="4" cy="116" r="6" fill="#fff" opacity="0.5"/>
  ${wheel(66)}
  ${wheel(192)}`));
}

// ---------- Bumper (Bumper Arena, van bovenaf) ----------
// Rubberen bumper-band in de spelerkleur met een plek in het midden voor het dier.
for (const [name, p] of Object.entries(PLAYERS)) {
  save(`bumper_${name}.svg`, svg(256, 256, `<circle cx="128" cy="128" r="112" fill="${p.base}" ${O()}/>
  <circle cx="128" cy="128" r="112" fill="none" stroke="${p.shade}" stroke-width="14" stroke-dasharray="26 18" opacity="0.7"/>
  <ellipse cx="80" cy="60" rx="26" ry="12" transform="rotate(-35 80 60)" fill="#fff" opacity="0.55"/>
  <circle cx="128" cy="128" r="78" fill="${C.bgLight}" ${O(6)}/>
  <circle cx="128" cy="128" r="78" fill="none" stroke="${p.light}" stroke-width="5" stroke-dasharray="8 10"/>`));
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
fs.writeFileSync(path.join(OUT, "palet.json"), JSON.stringify({ players: PLAYERS, skins: SKIN_KEYS, kleuren: C }, null, 2));

console.log(`Klaar! ${SKIN_KEYS.length} dieren. SVG's staan in`, OUT);
