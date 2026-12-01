// Zet alle SVG-art om naar PNG's voor Unity.
// Draaien:  cd art && npm install && npm run png      (of: npm run build = eerst SVG's maken, dan PNG's)
// Uitvoer:  unity/MinigameMadness/Assets/Resources/Art/*.png
//
// Waarom PNG? Unity kan zonder extra package geen SVG tonen. PNG's in een "Resources"-map
// kan Art.cs in Unity met de naam inladen: Resources.Load<Sprite>("Art/skin_vos_rood_blij").
// Waarom resvg? Dat is een SVG-renderer zonder extra programma's (werkt op Windows/Mac/Linux).

const fs = require("fs");
const path = require("path");
const { Resvg } = require("@resvg/resvg-js");

const IN = path.join(__dirname, "..", "svg");
const OUT = path.join(__dirname, "..", "..", "unity", "MinigameMadness", "Assets", "Resources", "Art");
fs.mkdirSync(OUT, { recursive: true });

// Hoe breed (pixels) een plaatje wordt. Standaard = de breedte uit de SVG.
// Spelers/karts zijn in de game ~1-2 units = 100-200 pixels op 1080p, dus 256 is scherp genoeg.
const WIDTH = { achtergrond: 1920, arena: 1024 };

let count = 0;
for (const file of fs.readdirSync(IN)) {
  if (!file.endsWith(".svg")) continue;
  const name = file.replace(/\.svg$/, "");
  const svg = fs.readFileSync(path.join(IN, file));
  const opts = WIDTH[name] ? { fitTo: { mode: "width", value: WIDTH[name] } } : { fitTo: { mode: "original" } };
  const png = new Resvg(svg, opts).render().asPng();
  fs.writeFileSync(path.join(OUT, name + ".png"), png);
  count++;
}
console.log(`${count} PNG's gemaakt in ${path.relative(process.cwd(), OUT)}`);
