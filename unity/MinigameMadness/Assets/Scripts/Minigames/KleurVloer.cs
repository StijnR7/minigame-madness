using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// KLEUR VLOER (ontwerp: Kleur Vloer.dc.html): free for all, geen botsingen tussen spelers.
// Een veld van 10x5 gekleurde vlakken (elke kleur heeft ook een eigen icoon, voor kleurenblinden).
// Er verschijnt een kleur: ga op een vlak in die kleur staan voordat de tijd op is.
// Dan vallen alle andere vlakken weg; wie er niet op staat valt mee en is af.
// Elke ronde minder tijd, meer kleuren. Laatste overlevende wint, wie als eerste valt krijgt de minste punten.
public class KleurVloer : Minigame
{
    public override string Title => "KLEUR VLOER";
    public override string Instructions => "Er komt een kleur: ga er snel op staan!\nDe rest valt weg. Elke ronde minder tijd. Laatste die staat wint!";
    public override string Layout => "joystick";
    public override string ButtonLabel => "SPRINT";
    public override float Duration => 300f; // veiligheidsgrens; stopt zelf als er 1 over is
    protected override bool ShowTimer => false; // eigen tijdbalk bovenin

    const int Cols = 10, Rows = 5;
    const float Pitch = 1.5f, TileSize = 1.4f;
    const float Speed = 4.6f, SprintSpeed = 7.5f, SprintTime = 0.4f, SprintCooldown = 2f;
    // Veld uit het ontwerp: linksboven op (360, 250) pixels
    static readonly Vector2 FieldTopLeft = DesignPx(360, 250);

    struct TileColor { public string name, icon; public Color color, dark; }
    static readonly TileColor[] Colors =
    {
        new TileColor { name = "ROOD", icon = "cirkel", color = new Color32(255, 77, 94, 255), dark = new Color32(214, 40, 69, 255) },
        new TileColor { name = "BLAUW", icon = "ruit", color = new Color32(61, 139, 255, 255), dark = new Color32(31, 95, 214, 255) },
        new TileColor { name = "GROEN", icon = "driehoek", color = new Color32(52, 208, 123, 255), dark = new Color32(26, 158, 87, 255) },
        new TileColor { name = "GEEL", icon = "ster", color = new Color32(255, 204, 0, 255), dark = new Color32(229, 154, 0, 255) },
        new TileColor { name = "ROZE", icon = "plus", color = new Color32(255, 122, 217, 255), dark = new Color32(214, 80, 176, 255) },
        new TileColor { name = "CYAAN", icon = "vierkant", color = new Color32(77, 232, 255, 255), dark = new Color32(31, 184, 214, 255) },
    };

    class Tile { public Transform root; public SpriteRenderer fill, shade, icon; public int color; public Vector2 home; }

    class Runner
    {
        public PlayerInfo player;
        public Transform t;
        public SpriteRenderer animal;
        public Vector2 pos, input;
        public bool alive = true;
        public int diedInRound;
        public float sprintUntil, nextSprint;
        public ArcadePanel tag;
    }

    readonly List<Tile> tiles = new List<Tile>();
    readonly List<Runner> runners = new List<Runner>();
    int round, target = -1;
    bool canMove = true, warned;
    ArcadePanel roundTag, timeTag;
    Text bannerText;
    Image swatch, swatchIcon, barFill;

    static Vector2 TileCenter(int col, int row) => FieldTopLeft + new Vector2(col * Pitch + Pitch / 2, -(row * Pitch + Pitch / 2));
    static Vector2 FieldMin => FieldTopLeft + new Vector2(0.2f, -Rows * Pitch + 0.2f);
    static Vector2 FieldMax => FieldTopLeft + new Vector2(Cols * Pitch - 0.2f, -0.2f);

    protected override void Setup()
    {
        // Donker vlak onder het veld, met rand en harde schaduw
        Vector2 center = FieldTopLeft + new Vector2(Cols * Pitch / 2, -Rows * Pitch / 2), size = new Vector2(Cols * Pitch, Rows * Pitch) + Vector2.one * 0.3f;
        Art.Spawn("Schaduw", Art.Square, Hud.Ink, center + new Vector2(0.1f, -0.1f), size + Vector2.one * 0.12f, transform, -12);
        Art.Spawn("Rand", Art.Square, Hud.Ink, center, size + Vector2.one * 0.12f, transform, -11);
        Art.Spawn("Diepte", Art.Square, new Color32(11, 6, 24, 255), center, size, transform, -10);

        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                var t = new Tile { home = TileCenter(c, r) };
                t.root = new GameObject("Vlak").transform;
                t.root.SetParent(transform, false);
                t.root.localPosition = t.home;
                Art.Spawn("Rand", Art.Square, Hud.Ink, new Vector2(0, -0.06f), Vector2.one * TileSize, t.root, -8);
                t.shade = Art.Spawn("Schaduw", Art.Square, Color.white, new Vector2(0, -0.06f), Vector2.one * (TileSize - 0.1f), t.root, -7);
                t.fill = Art.Spawn("Kleur", Art.Square, Color.white, new Vector2(0, 0.02f), new Vector2(TileSize - 0.1f, TileSize - 0.18f), t.root, -6);
                t.icon = Art.SpawnArt("icoon_cirkel", new Vector2(0, 0.02f), 0.58f, t.root, -5, Color.white);
                tiles.Add(t);
            }

        // Spelers (geen physics: ze lopen door elkaar heen)
        Vector2[] spots = { DesignPx(600, 470), DesignPx(1620, 470), DesignPx(600, 810), DesignPx(1620, 810) };
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            var r = new Runner { player = p, pos = spots[i % spots.Length] };
            r.t = new GameObject(p.name).transform;
            r.t.SetParent(transform, false);
            Art.Spawn("Ring", Art.Circle, p.Color, new Vector2(0, -0.35f), new Vector2(0.82f, 0.3f), r.t, 9);
            Art.Spawn("Ring binnen", Art.Circle, new Color(0.12f, 0.08f, 0.2f, 0.8f), new Vector2(0, -0.35f), new Vector2(0.66f, 0.18f), r.t, 10);
            r.animal = Art.SpawnPlayer(p, new Vector2(0, 0.1f), 0.95f, r.t, 11);
            Avatar(p, r.animal);
            r.tag = Hud.TextPanel(ui, p.name, 28, p.Color, Hud.Ink, new Vector2(0, 1), new Vector2(170, -200 - i * 80), i % 2 == 0 ? -2f : 2f);
            runners.Add(r);
        }

        // Banner bovenin: kleur-vlakje + "GA NAAR / ROOD!", tijdbalk eronder, ronde rechtsboven
        var banner = Hud.Panel(ui, Hud.Ink, Hud.Top, new Vector2(0, -100), new Vector2(620, 140), 0, 8f);
        swatch = Hud.Box(banner.transform, Hud.Disabled, new Vector2(0, 0.5f), new Vector2(75, 0), new Vector2(116, 116));
        swatch.gameObject.AddComponent<Outline>().effectColor = Color.white;
        swatchIcon = Hud.Box(swatch.transform, Color.white, Hud.Center, Vector2.zero, new Vector2(56, 56), Art.Load("icoon_cirkel"));
        swatchIcon.preserveAspect = true;
        bannerText = Hud.Label(banner.transform, "", 74, new Vector2(0, 0.5f), new Vector2(150, 0), Color.white, TextAnchor.MiddleLeft);
        var bar = Hud.Box(ui, Hud.Ink, Hud.Top, new Vector2(0, -200), new Vector2(560, 28));
        bar.gameObject.AddComponent<Skew>();
        barFill = Hud.Box(bar.transform, Hud.Disabled, new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(552, 20));
        barFill.rectTransform.pivot = new Vector2(0, 0.5f);
        roundTag = Hud.TextPanel(ui, "RONDE 1", 40, Hud.Yellow, Hud.Ink, new Vector2(1, 1), new Vector2(-150, -80), -2f);
        timeTag = Hud.TextPanel(ui, "-", 26, Hud.Ink, Color.white, new Vector2(1, 1), new Vector2(-130, -150));

        NewLayout();
        SetBanner(-1);
        Draw();
    }

    // ---------- Rondes ----------

    protected override void StartGame() => StartCoroutine(Rounds());

    IEnumerator Rounds()
    {
        while (true)
        {
            round++;
            // Elke ronde minder tijd (3,2 s keer 0,82 per ronde, minimaal 0,6 s) en vanaf ronde 3 meer kleuren
            float time = Mathf.Max(0.6f, 3.2f * Mathf.Pow(0.82f, round - 1));
            int colorCount = Mathf.Min(Colors.Length, 4 + (round - 1) / 2);
            NewLayout(colorCount, round >= 7 ? Mathf.Max(2, 12 - round) : 0);
            foreach (var t in tiles) { t.root.gameObject.SetActive(true); t.root.localPosition = t.home; t.root.localScale = Vector3.one; t.root.rotation = Quaternion.identity; }
            canMove = true;
            roundTag.SetText("RONDE " + round);
            timeTag.SetText(time.ToString("0.0").Replace('.', ',') + " s");
            if (round > 1 && round % 2 == 1) Popup.AtScreen("SNELLER!", new Vector2(0, 300), Hud.Orange, 60);

            // Even "KLAAR?" en dan de kleur
            SetBanner(-1);
            yield return new WaitForSeconds(round == 1 ? 0.6f : 1.0f);
            var present = tiles.Select(t => t.color).Distinct().ToList();
            target = present[Random.Range(0, present.Count)];
            if (fewColor >= 0) target = fewColor;
            SetBanner(target);
            Punchable.Punch(bannerText.transform.parent, 0.3f);
            Juice.Play(Sound.Go, 1f + round * 0.05f, 0.4f);
            foreach (var r in runners.Where(x => x.alive))
            {
                Server.SendFeedback(r.player.id, Colors[target].name + "!");
                Server.Vibrate(r.player.id, 60);
            }

            // Tijd loopt; vlak voor het einde gaan de verkeerde vlakken trillen
            warned = false;
            for (float left = time; left > 0; left -= Time.deltaTime)
            {
                barFill.rectTransform.sizeDelta = new Vector2(552f * left / time, 20);
                warned = left < 0.7f;
                yield return null;
            }
            barFill.rectTransform.sizeDelta = new Vector2(0, 20);
            warned = false;

            // Weg met de rest! Wie niet op de goede kleur staat valt.
            canMove = false;
            foreach (var t in tiles.Where(t => t.color != target)) StartCoroutine(Fall(t.root, 0.55f));
            Juice.Shake(0.3f, 0.25f);
            Juice.Play(Sound.Hit, 0.6f, 0.6f);
            foreach (var r in runners.Where(x => x.alive))
            {
                var tile = TileAt(r.pos);
                if (tile != null && tile.color == target)
                {
                    Art.FlashFace(r.animal, Face.Blij, 0.8f);
                    continue;
                }
                r.alive = false;
                r.diedInRound = round;
                StartCoroutine(Fall(r.t, 0.7f));
                Art.SetFace(r.animal, Face.Verdrietig);
                Popup.AtWorld("AF!", r.pos + Vector2.up, r.player.Color, 70);
                r.tag.SetColor(Hud.Disabled);
                r.tag.SetText(r.player.name + "  AF");
                Server.Vibrate(r.player.id, 600);
                Server.SendFeedback(r.player.id, "Gevallen! 😵");
                Juice.Play(Sound.Bad);
            }
            yield return new WaitForSeconds(1.3f);

            int alive = runners.Count(r => r.alive);
            if (alive <= (Players.Count > 1 ? 1 : 0))
            {
                var winner = runners.FirstOrDefault(r => r.alive);
                if (winner != null) Popup.AtWorld("WINNAAR!", winner.pos + Vector2.up, Hud.Yellow, 90);
                yield return new WaitForSeconds(1f);
                EndGame();
                yield break;
            }
        }
    }

    int fewColor = -1;

    // Nieuwe verdeling van kleuren. 'few' > 0 = de doelkleur komt maar op zoveel vlakken voor (extra moeilijk)
    void NewLayout(int colorCount = 4, int few = 0)
    {
        fewColor = few > 0 ? Random.Range(0, colorCount) : -1;
        var ids = new List<int>();
        for (int i = 0; i < tiles.Count; i++)
            ids.Add(few > 0 ? (i < few ? fewColor : (fewColor + 1 + i % (colorCount - 1)) % colorCount) : i % colorCount);
        ids = ids.OrderBy(_ => Random.value).ToList();
        for (int i = 0; i < tiles.Count; i++)
        {
            var t = tiles[i];
            t.color = ids[i];
            var c = Colors[t.color];
            t.fill.color = c.color;
            t.shade.color = c.dark;
            var icon = Art.Load("icoon_" + c.icon);
            if (icon != null) t.icon.sprite = icon;
        }
    }

    void SetBanner(int colorIndex)
    {
        if (colorIndex < 0)
        {
            bannerText.text = "<size=24><color=#C9B8F0>LET OP DE KLEUR</color></size>\nKLAAR?";
            swatch.color = Hud.Disabled;
            swatchIcon.enabled = false;
            barFill.color = Hud.Disabled;
            barFill.rectTransform.sizeDelta = new Vector2(552, 20);
            return;
        }
        var c = Colors[colorIndex];
        string hex = ColorUtility.ToHtmlStringRGB(c.color);
        bannerText.text = $"<size=24><color=#C9B8F0>GA NAAR</color></size>\n<color=#{hex}>{c.name}!</color>";
        swatch.color = c.color;
        swatchIcon.sprite = Art.Load("icoon_" + c.icon);
        swatchIcon.enabled = true;
        barFill.color = c.color;
    }

    Tile TileAt(Vector2 p)
    {
        Vector2 local = p - FieldTopLeft;
        int col = Mathf.FloorToInt(local.x / Pitch), row = Mathf.FloorToInt(-local.y / Pitch);
        if (col < 0 || col >= Cols || row < 0 || row >= Rows) return null;
        return tiles[row * Cols + col];
    }

    // Wegvallen: kleiner worden, draaien en naar beneden
    IEnumerator Fall(Transform t, float time)
    {
        Vector3 start = t.localPosition, startScale = t.localScale;
        float spin = Random.Range(-40f, 40f);
        for (float a = 0; a < time; a += Time.deltaTime)
        {
            float k = a / time;
            t.localPosition = start + Vector3.down * k * k * 0.8f;
            t.localScale = startScale * Mathf.Lerp(1f, 0.3f, k);
            t.rotation = Quaternion.Euler(0, 0, spin * k);
            yield return null;
        }
        t.gameObject.SetActive(false);
    }

    // ---------- Bewegen ----------

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        var r = runners.Find(x => x.player == p);
        if (r == null || !r.alive) return;
        if (m.action == "move") r.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        else if (m.action == "tap" && Time.time >= r.nextSprint)
        {
            r.sprintUntil = Time.time + SprintTime;
            r.nextSprint = Time.time + SprintCooldown;
            Punchable.Punch(r.t, 0.25f);
            Juice.Play(Sound.Tap, 1.4f, 0.3f);
        }
    }

    protected override void GameUpdate()
    {
        foreach (var r in runners)
        {
            if (!r.alive || !canMove) continue;
            float speed = Time.time < r.sprintUntil ? SprintSpeed : Speed;
            r.pos += r.input * speed * Time.deltaTime;
            r.pos = Vector2.Max(FieldMin, Vector2.Min(FieldMax, r.pos)); // binnen het veld blijven
            if (Mathf.Abs(r.input.x) > 0.2f) r.animal.flipX = r.input.x < 0;
        }
        Draw();
    }

    void Draw()
    {
        foreach (var r in runners)
            if (r.alive) r.t.localPosition = new Vector3(r.pos.x, r.pos.y, -r.pos.y * 0.01f); // lager = ervoor
        foreach (var t in tiles)
        {
            // Waarschuwing: verkeerde vlakken trillen vlak voordat ze vallen
            if (!canMove) continue; // tijdens het vallen doet Fall() de beweging
            bool shake = warned && t.color != target;
            t.root.localPosition = shake ? t.home + Random.insideUnitCircle * 0.05f : t.home;
        }
    }

    // Overleven = beste. Eerder gevallen = minder punten (zelfde ronde = gelijk).
    protected override float ScoreFor(PlayerInfo p)
    {
        var r = runners.Find(x => x.player == p);
        return r.alive ? 1000 : r.diedInRound;
    }
}
