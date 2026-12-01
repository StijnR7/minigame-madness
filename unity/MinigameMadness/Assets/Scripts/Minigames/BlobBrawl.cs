using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// BLOB BRAWL: vechten op platforms. Joystick = lopen (omlaag = snel vallen), A = springen (2x), B = slaan.
// Elke klap geeft schade (%). Hoe meer schade, hoe verder je wegvliegt.
// Van het scherm geslagen = leven kwijt. 3 levens, laatste die over is wint.
// Joystick omhoog/omlaag tijdens het slaan = klap naar boven/beneden.
public class BlobBrawl : Minigame
{
    public override string Title => "BLOB BRAWL";
    public override string Instructions => "Lopen met de joystick, SPRING (2x) en SLA!\nMeer schade = verder wegvliegen. Sla ze van het scherm! 3 levens.";
    public override string Layout => "joystick2";
    public override string ButtonLabel => "SPRING|SLA";
    public override float Duration => 75f;

    const int Lives = 3;
    const float MoveSpeed = 7f, Accel = 60f, AirAccel = 35f, JumpV = 13f;
    const float PunchCooldown = 0.32f, PunchReach = 0.75f, PunchRadius = 0.65f;
    const float Gravity = 3.2f;
    static readonly Vector2 Spawn = new Vector2(0, 4f);

    class Fighter
    {
        public PlayerInfo player;
        public Rigidbody2D rb;
        public SpriteRenderer sr;
        public Transform fist;
        public Vector2 input;
        public int lives = Lives, jumpsLeft, facing = 1;
        public float damage, stunUntil, nextPunch, invulnUntil, fistUntil;
        public bool Out => lives <= 0;
        public ArcadePanel hud;
    }

    readonly Dictionary<int, Fighter> fighters = new Dictionary<int, Fighter>();
    readonly List<Collider2D> platforms = new List<Collider2D>();
    readonly List<int> eliminated = new List<int>();

    protected override void Setup()
    {
        // Platforms: grote vloer + 3 zwevende (daar spring je van onderen doorheen)
        Platform(new Vector2(0, -3.2f), new Vector2(12f, 0.7f), false);
        Platform(new Vector2(-4.2f, 0f), new Vector2(3.4f, 0.3f), true);
        Platform(new Vector2(4.2f, 0f), new Vector2(3.4f, 0.3f), true);
        Platform(new Vector2(0, 2.4f), new Vector2(3.2f, 0.3f), true);

        var colliders = new List<Collider2D>();
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            var pos = new Vector2(-4.5f + i * 3f, -2f);
            var sr = Art.SpawnPlayer(p, pos, 1.15f, transform, 3);
            Avatar(p, sr);
            var fist = Art.Spawn("Vuist", Art.Circle, Color.Lerp(p.Color, Color.white, 0.5f), Vector2.zero, Vector2.one * 0.5f, transform, 6).transform;
            fist.gameObject.SetActive(false);

            var rb = sr.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = Gravity;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = sr.gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            colliders.Add(col);

            var f = new Fighter { player = p, rb = rb, sr = sr, fist = fist, facing = pos.x < 0 ? 1 : -1 };
            float x = (i - (Players.Count - 1) / 2f) * 440f;
            f.hud = Hud.TextPanel(ui, p.name, 34, p.Color, Hud.Ink, Hud.Bottom, new Vector2(x, 50), i % 2 == 0 ? -2f : 2f);
            fighters[p.id] = f;
            UpdateHud(f);
        }
        // Spelers lopen door elkaar heen (zoals in vechtgames); alleen klappen raken
        foreach (var a in colliders)
            foreach (var b in colliders)
                if (a != b) Physics2D.IgnoreCollision(a, b);
    }

    void Platform(Vector2 pos, Vector2 size, bool oneWay)
    {
        // Vloer = donkerpaars met cyaan bovenrand; zwevende platforms roze (bovenste geel). Allemaal met rand + schaduw.
        Color fill = !oneWay ? new Color32(61, 42, 107, 255) : pos.y > 2f ? Hud.Yellow : Hud.Pink;
        Art.Spawn("Schaduw", Art.Square, Hud.Ink, pos + new Vector2(0.1f, -0.1f), size + Vector2.one * 0.12f, transform, -1);
        Art.Spawn("Rand", Art.Square, Hud.Ink, pos, size + Vector2.one * 0.12f, transform, 0);
        var sr = Art.Spawn("Platform", Art.Square, fill, pos, size, transform, 1);
        if (!oneWay)
        {
            Art.Spawn("Rand boven", Art.Square, Hud.Ink, pos + new Vector2(0, size.y / 2 - 0.2f), new Vector2(size.x, 0.06f), transform, 2);
            Art.Spawn("Cyaan", Art.Square, Hud.Cyan, pos + new Vector2(0, size.y / 2 - 0.09f), new Vector2(size.x, 0.18f), transform, 2);
        }
        var box = sr.gameObject.AddComponent<BoxCollider2D>();
        if (oneWay)
        {
            box.usedByEffector = true;
            var effector = sr.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
        }
        platforms.Add(box);
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (!fighters.TryGetValue(p.id, out var f) || f.Out) return;
        if (m.action == "move")
        {
            f.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
            if (Mathf.Abs(f.input.x) > 0.25f) f.facing = f.input.x > 0 ? 1 : -1;
        }
        else if (m.action == "tap" && m.value == 0) Jump(f);
        else if (m.action == "tap" && m.value == 1) Punch(f);
    }

    bool Grounded(Fighter f) => f.rb.linearVelocity.y <= 0.1f && platforms.Any(c => f.rb.IsTouching(c));

    void Jump(Fighter f)
    {
        if (Grounded(f)) f.jumpsLeft = 2;
        if (f.jumpsLeft <= 0) return;
        f.jumpsLeft--;
        f.rb.linearVelocity = new Vector2(f.rb.linearVelocity.x, JumpV);
        Punchable.Punch(f.sr.transform, 0.25f);
        Juice.Play(Sound.Tap, f.jumpsLeft == 1 ? 1.1f : 1.5f, 0.25f);
    }

    void Punch(Fighter f)
    {
        if (Time.time < f.nextPunch || Time.time < f.stunUntil) return;
        f.nextPunch = Time.time + PunchCooldown;

        // Richting: joystick duidelijk omhoog/omlaag = uppercut/naar beneden, anders vooruit
        Vector2 dir = Mathf.Abs(f.input.y) > 0.6f && Mathf.Abs(f.input.x) < 0.5f
            ? new Vector2(0, Mathf.Sign(f.input.y)) : new Vector2(f.facing, 0);
        Vector2 hitPoint = f.rb.position + dir * PunchReach;
        f.fist.position = hitPoint;
        f.fist.gameObject.SetActive(true);
        f.fistUntil = Time.time + 0.12f;
        Juice.Play(Sound.Tap, 0.6f, 0.25f);

        foreach (var t in fighters.Values)
        {
            if (t == f || t.Out || Time.time < t.invulnUntil) continue;
            if (Vector2.Distance(t.rb.position, hitPoint) > PunchRadius + 0.45f) continue;

            // RAAK! Schade erbij, en wegvliegen op basis van de schade
            t.damage += Random.Range(9f, 14f);
            float power = 5f + t.damage * 0.11f;
            Vector2 knock = (dir + Vector2.up * (dir.y == 0 ? 0.45f : 0f)).normalized * power;
            t.rb.linearVelocity = knock;
            t.stunUntil = Time.time + 0.15f + t.damage * 0.003f;
            UpdateHud(t);

            bool smash = t.damage > 90f;
            Popup.AtWorld(smash ? "SMASH!" : Mathf.RoundToInt(t.damage) + "%", t.rb.position + Vector2.up * 0.8f,
                smash ? Hud.Yellow : Color.white, smash ? 80 : 50);
            Juice.Shake(Mathf.Min(0.08f + t.damage * 0.003f, 0.5f), 0.12f);
            Juice.Play(Sound.Hit, Random.Range(0.8f, 1.2f), 0.7f);
            Punchable.Punch(t.sr.transform, 0.4f);
            Art.FlashFace(t.sr, Face.Geschrokken, 0.5f);
            Server.Vibrate(t.player.id, smash ? 300 : 120);
            Server.Vibrate(f.player.id, 40);
        }
    }

    void FixedUpdate()
    {
        if (!IsRunning) return;
        foreach (var f in fighters.Values)
        {
            if (f.Out || Time.time < f.stunUntil) continue; // tijdens een klap heb je even geen controle
            var v = f.rb.linearVelocity;
            bool grounded = Grounded(f);
            v.x = Mathf.MoveTowards(v.x, f.input.x * MoveSpeed, (grounded ? Accel : AirAccel) * Time.fixedDeltaTime);
            if (f.input.y < -0.6f && !grounded) v.y = Mathf.Min(v.y, -14f); // snel naar beneden
            f.rb.linearVelocity = v;
            if (grounded) f.jumpsLeft = 2;
        }
    }

    protected override void GameUpdate()
    {
        foreach (var f in fighters.Values)
        {
            if (f.Out) continue;
            if (f.fist.gameObject.activeSelf && Time.time > f.fistUntil) f.fist.gameObject.SetActive(false);

            // Kijkrichting (spiegelen) en knipperen als je net bent teruggekomen
            f.sr.flipX = f.facing < 0;
            f.sr.enabled = Time.time > f.invulnUntil || Time.time % 0.2f < 0.1f;

            // Van het scherm af = leven kwijt
            var pos = f.rb.position;
            if (pos.y < -7f || pos.y > 9f || Mathf.Abs(pos.x) > 11.5f) KO(f, pos);
        }

        int alive = fighters.Values.Count(f => !f.Out);
        if (alive <= (Players.Count > 1 ? 1 : 0)) EndGame();
    }

    void KO(Fighter f, Vector2 pos)
    {
        f.lives--;
        Art.FlashFace(f.sr, Face.Verdrietig, 1.5f);
        // Popup aan de rand van het scherm, waar je eraf vloog
        var edge = new Vector2(Mathf.Clamp(pos.x, -8.5f, 8.5f), Mathf.Clamp(pos.y, -4.5f, 4.5f));
        Popup.AtWorld("KO!", edge, f.player.Color, 110);
        Juice.Shake(0.55f, 0.35f);
        Juice.Play(Sound.Hit, 0.5f, 1f);
        Juice.Play(Sound.Bad);
        Server.Vibrate(f.player.id, 700);

        if (f.Out)
        {
            eliminated.Add(f.player.id);
            f.rb.simulated = false;
            f.sr.gameObject.SetActive(false);
            f.fist.gameObject.SetActive(false);
            Server.SendFeedback(f.player.id, "Je bent AF! 💀");
        }
        else
        {
            // Terug bovenin, schade weer 0, even onkwetsbaar
            f.rb.position = Spawn;
            f.rb.linearVelocity = Vector2.zero;
            f.damage = 0;
            f.invulnUntil = Time.time + 1.5f;
            f.stunUntil = 0;
            Server.SendFeedback(f.player.id, $"KO! Nog {f.lives} {(f.lives == 1 ? "leven" : "levens")}");
        }
        UpdateHud(f);
    }

    void UpdateHud(Fighter f)
    {
        f.hud.SetText(f.Out ? $"{f.player.name}  AF" : $"{f.player.name}  {Mathf.RoundToInt(f.damage)}%  {new string('*', f.lives)}");
    }

    protected override float ScoreFor(PlayerInfo p)
    {
        var f = fighters[p.id];
        int i = eliminated.IndexOf(p.id);
        if (i >= 0) return i;                     // eerder af = slechter
        return 1000f + f.lives * 100f - f.damage; // nog in leven: meer levens, minder schade = beter
    }
}
