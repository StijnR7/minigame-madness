using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// ALIEN INVASIE (ontwerp: Alien Invasie.dc.html). Free for all, 45 sec.
// Iedereen heeft een laserpistool en een vizier in zijn eigen kleur (joystick = vizier bewegen, SCHIET = schieten).
// Achter drie lagen (heuvels, hooibalen, hek) komen aliens omhoog: schiet ze voor punten.
// Wie het eerst raakt krijgt de alien; daarna is hij weg ("TE LAAT!" voor de rest).
// Soms komt er een mens omhoog: die raken kost punten.
// Punten: alien +1, bonus-alien +3, mens -2.
public class AlienInvasie : Minigame
{
    public override string Title => "ALIEN INVASIE";
    public override string Instructions => "Beweeg je vizier met de joystick, SCHIET de aliens weg!\nBonus-alien = +3. Raak je een mens: -2!";
    public override string Layout => "joystick";
    public override string ButtonLabel => "SCHIET";
    public override float Duration => 45f;

    const float CrosshairSpeed = 11f, ShootCooldown = 0.3f;
    const int MaxTargets = 7;
    // Vizier mag hier komen (ontwerp: x 160-1760, y 380-860 pixels)
    static readonly Vector2 AimMin = DesignPx(160, 860), AimMax = DesignPx(1760, 380);
    static readonly float[] GunX = { 296, 736, 1176, 1616 }; // laserpistolen onderin (pixels)
    const float GunY = 966;

    // De drie rijen: grootte (px), plekken (x in px), waar de rand van de laag zit (y in px), sortering
    class Row { public float size; public float[] slots; public System.Func<float, float> edge; public int order; }
    static readonly Row[] Rows =
    {
        new Row { size = 110, slots = new float[] { 300, 620, 960, 1300, 1640 }, edge = x => 450 + 26 * Mathf.Sin(x / 240) + 14 * Mathf.Sin(x / 95 + 1.3f), order = -40 },
        new Row { size = 140, slots = new float[] { 240, 600, 960, 1320, 1680 }, edge = x => 680 + 6 * Mathf.Sin(x / 150), order = -30 },
        new Row { size = 170, slots = new float[] { 380, 780, 1160, 1540 }, edge = x => 878 + 5 * Mathf.Sin(x / 130), order = -20 },
    };

    enum State { Rising, Up, Sinking, Hit }

    class Target
    {
        public int row, slot;
        public bool human;
        public string type;           // roze/cyaan/paars/bonus of boer/oma
        public State state;
        public float up, life, hitTime;
        public Vector2 center;        // middelpunt als hij helemaal boven is
        public float size, radius;    // in units
        public SpriteRenderer sr;
        public Shooter by;
    }

    class Shooter
    {
        public PlayerInfo player;
        public Vector2 aim, input;
        public float nextShot;
        public int score;
        public Transform cross;
        public ArcadePanel tag, panel;
        public Text scoreText;
        public Vector2 gun;
        public Image animal;  // dier op het score-paneel (kijkt blij of geschrokken)
    }

    readonly List<Target> targets = new List<Target>();
    readonly HashSet<string> occupied = new HashSet<string>();
    readonly List<Shooter> shooters = new List<Shooter>();
    float nextSpawn = 0.3f;
    Transform ufo;

    protected override void Setup()
    {
        // Nachtlucht met sterren, maan en een vliegende UFO
        Art.Spawn("Lucht", Art.Square, new Color32(18, 10, 36, 255), new Vector2(0, 3f), new Vector2(24, 8), transform, -60);
        Art.Spawn("Lucht laag", Art.Square, new Color32(42, 27, 77, 255), new Vector2(0, -2f), new Vector2(24, 8), transform, -61);
        for (int i = 0; i < 40; i++)
            Art.Spawn("Ster", Art.Circle, i % 3 == 0 ? new Color32(255, 226, 122, 255) : Color.white,
                new Vector2(Random.Range(-9.6f, 9.6f), Random.Range(0.6f, 5.4f)), Vector2.one * Random.Range(0.03f, 0.06f), transform, -59);
        Art.SpawnArt("maan", DesignPx(1450, 170), 2.0f, transform, -58, Hud.Yellow);
        ufo = Art.SpawnArt("ufo", DesignPx(128, 194), 2.56f, transform, -57, Hud.Cyan).transform;

        // De drie lagen (voor de aliens van hun rij)
        Art.SpawnArt("laag_heuvels", DesignPx(960, 280 + 230), 19.2f, transform, -35, new Color32(61, 42, 107, 255));
        Art.SpawnArt("laag_hooi", DesignPx(960, 600 + 150), 19.2f, transform, -25, Hud.Yellow);
        Art.SpawnArt("laag_hek", DesignPx(960, 800 + 140), 19.2f, transform, -15, Hud.Orange);

        // Spelers: vizier + naamlabel, en onderin een paneel met laserpistool en score
        Vector2[] starts = { DesignPx(480, 520), DesignPx(1440, 520), DesignPx(700, 760), DesignPx(1220, 760) };
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            var s = new Shooter { player = p, aim = starts[i % starts.Length], gun = DesignPx(GunX[i % GunX.Length], GunY) };
            s.cross = Art.SpawnArt("crosshair_" + Art.ColorName(p.id), s.aim, 0.96f, transform, 30, p.Color).transform;
            s.tag = Hud.TextPanel(ui, p.name, 18, p.Color, Hud.Ink, Vector2.zero, Vector2.zero, 0f, false, 10f);

            float x = (GunX[i % GunX.Length] - 960f);
            s.panel = Hud.Panel(ui, p.Color, Hud.Bottom, new Vector2(x, 70), new Vector2(330, 90), i % 2 == 0 ? -2f : 2f);
            var gunImg = Hud.Box(s.panel.transform, Color.white, new Vector2(0, 0.5f), new Vector2(50, 22), new Vector2(96, 96), Art.Load("laserpistool_" + Art.ColorName(p.id)));
            gunImg.preserveAspect = true;
            Hud.Label(s.panel.transform, p.name, 28, new Vector2(0, 0.5f), new Vector2(105, 18), Hud.Ink, TextAnchor.MiddleLeft, false).gameObject.AddComponent<Skew>();
            s.scoreText = Hud.Label(s.panel.transform, "0", 46, new Vector2(1, 0.5f), new Vector2(-20, -4), Color.white, TextAnchor.MiddleRight);
            s.animal = Art.PlayerImage(s.panel.transform, p, new Vector2(0, 0.5f), new Vector2(140, -20), 54);
            Avatar(p, s.animal);
            shooters.Add(s);
        }
        DrawCrosshairs();
    }

    // ---------- Input ----------

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        var s = shooters.Find(x => x.player == p);
        if (s == null) return;
        if (m.action == "move") s.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        else if (m.action == "tap" && Time.time >= s.nextShot) Shoot(s);
    }

    void Shoot(Shooter s)
    {
        s.nextShot = Time.time + ShootCooldown;
        Laser(s);
        Punchable.Punch(s.cross, 0.25f);

        // Raak? Voorste rij eerst (die staat ervoor)
        var hit = targets.Where(t => t.up > 0.55f && Vector2.Distance(s.aim, CurrentCenter(t)) < t.radius)
                         .OrderByDescending(t => t.row).FirstOrDefault();
        if (hit == null) { Popup.AtWorld("MIS", s.aim + Vector2.up * 0.5f, Hud.Lilac, 26); return; }
        if (hit.state == State.Hit)
        {
            if (hit.by != s) Popup.AtWorld("TE LAAT!", s.aim + Vector2.up * 0.6f, s.player.Color, 30);
            return;
        }

        hit.state = State.Hit;
        hit.by = s;
        hit.hitTime = 0;
        var sprite = Art.Load((hit.human ? "mens_" : "alien_") + hit.type + "_geraakt");
        if (sprite != null) hit.sr.sprite = sprite;
        Vector2 top = CurrentCenter(hit) + Vector2.up * hit.size * 0.6f;

        if (hit.human)
        {
            AddScore(s, -2);
            Popup.AtWorld("-2", top, Hud.Red, 56);
            Popup.AtWorld("AU!", top + new Vector2(0.6f, 0.4f), Color.white, 44);
            Juice.Shake(0.3f, 0.2f);
            Juice.Play(Sound.Bad);
            Art.FlashFace(s.animal, Face.Geschrokken, 1f);
            Punchable.Punch(s.panel.transform, 0.3f);
            Server.Vibrate(s.player.id, 400);
            Server.SendFeedback(s.player.id, "OEPS, een mens! -2 😬");
        }
        else
        {
            int pts = hit.type == "bonus" ? 3 : 1;
            AddScore(s, pts);
            Popup.AtWorld("+" + pts, top, s.player.Color, pts == 3 ? 60 : 48);
            if (pts == 3) Popup.AtWorld("BONUS!", top + new Vector2(0.7f, 0.4f), Hud.Orange, 44);
            else if (Random.value < 0.3f) Popup.AtWorld("ZAP!", top + new Vector2(0.7f, 0.3f), Hud.Cyan, 36);
            var splat = Art.SpawnArt("splat_alien", CurrentCenter(hit), hit.size * 0.9f, transform, Rows[hit.row].order + 2, Hud.Green);
            splat.gameObject.AddComponent<Fade>().life = 0.6f;
            Juice.Play(Sound.Hit, 1.3f, 0.5f);
            Art.FlashFace(s.animal, Face.Blij, 0.6f);
            Server.Vibrate(s.player.id, pts == 3 ? 200 : 50);
            if (pts == 3) Server.SendFeedback(s.player.id, "BONUS! +3 👽");
        }
    }

    // Laserstraal van je pistool naar je vizier
    void Laser(Shooter s)
    {
        Vector2 from = s.gun + Vector2.up * 0.4f, to = s.aim;
        Vector2 d = to - from;
        var beam = new GameObject("Laser").transform;
        beam.SetParent(transform, false);
        beam.position = (from + to) / 2;
        beam.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        Art.Spawn("Rand", Art.Square, Hud.Ink, Vector2.zero, new Vector2(d.magnitude, 0.14f), beam, 25);
        Art.Spawn("Kleur", Art.Square, s.player.Color, Vector2.zero, new Vector2(d.magnitude, 0.1f), beam, 26);
        Art.Spawn("Kern", Art.Square, Color.white, Vector2.zero, new Vector2(d.magnitude, 0.04f), beam, 27);
        StartCoroutine(FadeBeam(beam));
        var flash = Art.SpawnArt("muzzle", from, 0.5f, transform, 28, Hud.Yellow);
        flash.gameObject.AddComponent<Fade>().life = 0.25f;
        Juice.Play(Sound.Tap, 1.8f + Random.Range(0f, 0.3f), 0.3f);
    }

    IEnumerator FadeBeam(Transform beam)
    {
        for (float k = 0; k < 1; k += Time.deltaTime / 0.2f)
        {
            beam.localScale = new Vector3(1, 1 - k * 0.8f, 1);
            yield return null;
        }
        Destroy(beam.gameObject);
    }

    // ---------- Elke frame ----------

    protected override void GameUpdate()
    {
        float dt = Time.deltaTime, progress = Elapsed / Duration;

        foreach (var s in shooters)
        {
            s.aim += s.input * CrosshairSpeed * dt;
            s.aim = Vector2.Max(AimMin, Vector2.Min(AimMax, s.aim));
        }
        DrawCrosshairs();

        // Nieuwe aliens/mensen: steeds sneller
        nextSpawn -= dt;
        if (nextSpawn <= 0)
        {
            if (targets.Count < MaxTargets) Spawn(progress);
            nextSpawn = (0.85f - 0.45f * progress) * Random.Range(0.8f, 1.2f);
        }

        foreach (var t in targets.ToList())
        {
            switch (t.state)
            {
                case State.Rising: t.up += dt / 0.22f; if (t.up >= 1) { t.up = 1; t.state = State.Up; } break;
                case State.Up: t.life -= dt; if (t.life <= 0) t.state = State.Sinking; break;
                case State.Sinking: t.up -= dt / 0.25f; if (t.up <= 0) Remove(t); break;
                case State.Hit: t.hitTime += dt; if (t.hitTime > 0.35f) { t.up -= dt / 0.15f; if (t.up <= 0) Remove(t); } break;
            }
            if (t.sr != null) t.sr.transform.position = CurrentCenter(t);
        }

        // UFO vliegt heen en weer door de lucht
        ufo.position = new Vector2(Mathf.PingPong(Time.time * 2.5f, 18f) - 9f, ufo.position.y + Mathf.Sin(Time.time * 3f) * 0.002f);
    }

    void Spawn(float progress)
    {
        float r = Random.value;
        int row = r < 0.3f ? 0 : r < 0.65f ? 1 : 2;
        var R = Rows[row];
        var free = Enumerable.Range(0, R.slots.Length).Where(k => !occupied.Contains(row + "-" + k)).ToList();
        if (free.Count == 0) return;
        int slot = free[Random.Range(0, free.Count)];

        bool human = Random.value < 0.2f;
        string type = human ? (Random.value < 0.5f ? "boer" : "oma")
                    : Random.value < 0.08f ? "bonus" : new[] { "roze", "cyaan", "paars" }[Random.Range(0, 3)];
        float xPx = R.slots[slot] + Random.Range(-18f, 18f), edgePx = R.edge(xPx), size = R.size / 100f;
        var t = new Target
        {
            row = row, slot = slot, human = human, type = type, state = State.Rising,
            life = human ? Random.Range(1.7f, 2.1f) : (2f - 0.9f * progress) * Random.Range(0.85f, 1.15f) * (type == "bonus" ? 0.6f : 1f),
            size = size,
            center = DesignPx(xPx, edgePx - R.size / 2f),   // helemaal boven: onderkant op de rand van de laag
            radius = size * (human ? 0.4f : 0.36f),
        };
        t.sr = Art.SpawnArt((human ? "mens_" : "alien_") + type, t.center, size, transform, R.order, human ? Hud.Orange : Hud.Green);
        occupied.Add(row + "-" + slot);
        targets.Add(t);
        t.sr.transform.position = CurrentCenter(t);
    }

    // Waar de alien nu is: van verstopt (onder de rand, achter de laag) naar helemaal boven
    static Vector2 CurrentCenter(Target t) => t.center + Vector2.down * (1 - t.up) * (t.size + 0.24f);

    void Remove(Target t)
    {
        if (t.sr != null) Destroy(t.sr.gameObject);
        occupied.Remove(t.row + "-" + t.slot);
        targets.Remove(t);
    }

    void AddScore(Shooter s, int points)
    {
        s.score += points;
        s.scoreText.text = s.score.ToString();
        Punchable.Punch(s.scoreText.transform, 0.4f);
    }

    void DrawCrosshairs()
    {
        var cam = Camera.main;
        foreach (var s in shooters)
        {
            s.cross.position = s.aim;
            s.tag.Rect.position = cam.WorldToScreenPoint(s.aim + new Vector2(0.62f, -0.42f));
        }
    }

    protected override float ScoreFor(PlayerInfo p) => shooters.Find(x => x.player == p).score;
}
