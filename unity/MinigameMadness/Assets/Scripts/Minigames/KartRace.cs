using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

// KART RACE op het "Slijmcircuit" (ontwerp: Kart Race Map, stijl 1B).
// 3 rondjes. Joystick = de kant op wijzen waar je heen wilt, BOOST = turbo.
// Gele pijlen = gratis boost, slijm = afremmen, stuitersterren = kaatsen je terug.
// Je kunt niet van de baan af (je botst tegen de rand). Confetti bij elke finish.
public class KartRace : Minigame
{
    public override string Title => "KART RACE";
    public override string Instructions => "Wijs met de joystick waar je heen wilt. BOOST = turbo!\nGele pijlen = boost, slijm = BLEH. 3 rondjes, eerste wint!";
    public override string Layout => "joystick";
    public override string ButtonLabel => "BOOST";
    public override float Duration => 75f;

    // Middenlijn van de baan, precies uit het ontwerp (SVG-pad in 1920x1080 pixels)
    const string TrackPath = "M420 930 C532 943 740 943 900 940 C1060 937 1250 935 1380 910 C1510 885 1619 848 1680 790 C1741 732 1755 635 1745 560 C1735 485 1678 390 1620 340 C1563 290 1466 255 1400 262 C1334 270 1284 381 1225 385 C1166 389 1109 321 1045 285 C981 249 921 191 840 170 C759 149 645 147 560 158 C475 169 383 192 330 236 C278 280 238 368 245 420 C253 472 309 527 375 548 C441 569 571 526 640 545 C709 564 790 622 790 660 C790 698 722 754 640 772 C558 790 368 755 300 770 C232 785 210 833 230 860 C250 887 308 917 420 930 Z";
    const float Step = 0.1f;          // afstand tussen punten op de middenlijn (units)
    const float TrackWidth = 1.16f;   // asfalt (116 px in het ontwerp)
    const float Wall = 0.55f;         // verder dan dit van de middenlijn = tegen de stoeprand: je botst terug

    const int Laps = 3;
    const float Accel = 24f, MaxSpeed = 6.5f, BoostSpeed = 11f, TurnSpeed = 460f; // graden/sec
    const float BoostTime = 0.7f, BoostCooldown = 2.5f;

    static readonly Color Asphalt = new Color32(58, 48, 88, 255);   // #3A3058
    static readonly Color Lane = new Color32(74, 63, 112, 128);     // #4A3F70, half doorzichtig

    // Posities uit het ontwerp (pixels)
    static readonly Vector2[] PadsPx = { new Vector2(1176, 932), new Vector2(1700, 441), new Vector2(702, 152) };
    static readonly Vector2[] SlimePx = { new Vector2(1207, 384), new Vector2(757, 609) };
    static readonly Vector2 FinishPx = new Vector2(567, 940);

    class Kart
    {
        public PlayerInfo player;
        public Rigidbody2D rb;
        public Vector2 input;
        public int lastIndex;    // dichtstbijzijnde punt op de middenlijn
        public float progress;   // aantal punten vooruit sinds de finish (Points.Count = 1 rondje)
        public int lap;          // voltooide rondjes
        public int place;        // 0 = nog niet gefinisht
        public float boostUntil, nextBoost, nextPad, slowUntil;
        public Transform visual;      // plaatje (kart + dier), wordt gespiegeld
        public SpriteRenderer animal;
        public ArcadePanel lapTag;
    }

    readonly Dictionary<int, Kart> karts = new Dictionary<int, Kart>();
    readonly List<Collider2D> kartColliders = new List<Collider2D>();
    readonly List<Vector2> points = new List<Vector2>(); // middenlijn, gelijke stapjes
    Vector2[] pads, slimes;
    int finishIndex, finished;

    // Ontwerp-pixels -> wereld-units (midden van het scherm = 0,0; 100 px = 1 unit; y omhoog)
    static Vector2 Px(float x, float y) => new Vector2((x - 960f) / 100f, (540f - y) / 100f);
    static Vector2 Px(Vector2 p) => Px(p.x, p.y);

    protected override void Setup()
    {
        BuildTrack();
        DrawTrack();

        pads = System.Array.ConvertAll(PadsPx, Px);
        slimes = System.Array.ConvertAll(SlimePx, Px);
        foreach (var p in pads) DrawPad(p, Tangent(Nearest(p)));
        DrawSlime(slimes[0], Hud.Pink, 0.75f);
        DrawSlime(slimes[1], Hud.Green, 0.7f);
        Star(Px(330, 858), 0.36f, Hud.Cyan, 120f);
        Star(Px(598, 660), 0.3f, Hud.Orange, -150f);

        // Start/finish
        finishIndex = Nearest(Px(FinishPx));
        var fin = Art.SpawnArt("finish", Px(FinishPx), 0.36f, transform, -3, Color.white);
        fin.transform.rotation = Quaternion.Euler(0, 0, -2f);
        Hud.TextPanel(ui, "START / FINISH", 26, Hud.Yellow, Hud.Ink, Hud.Center, new Vector2(-440, -300), -3f);

        var material = new PhysicsMaterial2D { bounciness = 0.5f, friction = 0f };
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            // Startgrid: achter de finish, schuin achter elkaar over de breedte van de baan
            var pos = Px(530 - i * 40, 930) + new Vector2(0, 0.33f - i * 0.22f);
            // Dier in een kart. Het plaatje is van opzij getekend; bij naar links rijden spiegelen we het (zie GameUpdate)
            var (body, animal) = Art.SpawnRider(p, "kart", pos, 0.95f, transform, 2);
            Avatar(p, animal);

            var rb = body.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.linearDamping = 1.2f;
            rb.angularDamping = 5f;
            rb.sharedMaterial = material;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var box = body.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.86f, 0.48f);
            kartColliders.Add(box);

            int idx = Nearest(pos);
            var k = new Kart { player = p, rb = rb, lastIndex = idx, visual = body.Find("Beeld"), animal = animal };
            k.progress = Wrap(idx - finishIndex); // net achter de finish = een klein beetje negatief
            // Stand rechts in het midden (zoals in het ontwerp)
            k.lapTag = Hud.TextPanel(ui, "", 32, p.Color, Hud.Ink, Hud.Center, new Vector2(330, 40 - i * 72), i % 2 == 0 ? -1f : 1f);
            karts[p.id] = k;
            UpdateLapText(k);
        }
        // Karts rijden door elkaar heen (geen botsingen tussen spelers), wel tegen sterren en randen
        foreach (var a in kartColliders)
            foreach (var b in kartColliders)
                if (a != b) Physics2D.IgnoreCollision(a, b);
    }

    // ---------- Baan ----------

    // SVG-pad (M + kubische C-bochten) omzetten naar punten op gelijke afstand
    void BuildTrack()
    {
        var nums = new List<float>();
        foreach (Match m in Regex.Matches(TrackPath, @"-?\d+(\.\d+)?"))
            nums.Add(float.Parse(m.Value, CultureInfo.InvariantCulture));

        var raw = new List<Vector2> { Px(nums[0], nums[1]) };
        for (int i = 2; i + 5 < nums.Count; i += 6)
        {
            Vector2 p0 = raw[raw.Count - 1];
            Vector2 c1 = Px(nums[i], nums[i + 1]), c2 = Px(nums[i + 2], nums[i + 3]), p3 = Px(nums[i + 4], nums[i + 5]);
            for (int s = 1; s <= 24; s++)
            {
                float t = s / 24f, u = 1 - t;
                raw.Add(u * u * u * p0 + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * p3);
            }
        }

        // Opnieuw verdelen in stapjes van precies 'Step', zodat "punten" = afstand
        points.Add(raw[0]);
        float carry = 0;
        for (int i = 1; i < raw.Count; i++)
        {
            Vector2 a = raw[i - 1], b = raw[i];
            float len = Vector2.Distance(a, b), d = Step - carry;
            while (d <= len)
            {
                points.Add(Vector2.Lerp(a, b, d / len));
                d += Step;
            }
            carry = len - (d - Step);
        }
    }

    void DrawTrack()
    {
        // Lagen van onder naar boven: harde schaduw, donkere rand, stoeprand rood/wit, asfalt, middenstrook
        for (int i = 0; i < points.Count; i += 2)
        {
            var p = points[i];
            Art.Spawn("Schaduw", Art.Circle, Hud.Ink, p + new Vector2(0.14f, -0.14f), Vector2.one * 1.52f, transform, -9);
            Art.Spawn("Rand", Art.Circle, Hud.Ink, p, Vector2.one * 1.52f, transform, -8);
            bool red = (i / 6) % 2 == 0; // blokjes van 0.6 unit
            Art.Spawn("Stoeprand", Art.Circle, red ? Hud.Red : Color.white, p, Vector2.one * 1.38f, transform, -7);
        }
        for (int i = 0; i < points.Count; i += 2)
            Art.Spawn("Asfalt", Art.Circle, Asphalt, points[i], Vector2.one * TrackWidth, transform, -6);
        for (int i = 0; i < points.Count; i += 2)
            Art.Spawn("Strook", Art.Circle, Lane, points[i], Vector2.one * 0.8f, transform, -5);
        // Gele stippellijn in het midden
        for (int i = 0; i < points.Count; i += 5)
            Art.Spawn("Streep", Art.Circle, new Color(1f, 0.8f, 0f, 0.8f), points[i], Vector2.one * 0.08f, transform, -4);
    }

    void DrawPad(Vector2 pos, Vector2 dir)
    {
        var pad = new GameObject("Boost").transform;
        pad.SetParent(transform, false);
        pad.localPosition = pos;
        pad.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        Art.Spawn("Schaduw", Art.Square, Hud.Ink, new Vector2(0.06f, -0.06f), new Vector2(1.18f, 0.72f), pad, -3);
        Art.Spawn("Rand", Art.Square, Hud.Ink, Vector2.zero, new Vector2(1.18f, 0.72f), pad, -3);
        Art.Spawn("Geel", Art.Square, Hud.Yellow, Vector2.zero, new Vector2(1.1f, 0.64f), pad, -2);
        for (int j = 0; j < 3; j++) // ">>>" van gedraaide vierkantjes
            Art.Spawn("Pijl", Art.Square, Hud.Ink, new Vector2(-0.3f + j * 0.3f, 0), Vector2.one * 0.22f, pad, -1).transform.localRotation = Quaternion.Euler(0, 0, 45);
        pad.gameObject.AddComponent<Pulse>().amount = 0.08f;
    }

    void DrawSlime(Vector2 pos, Color color, float size)
    {
        var blob = new GameObject("Slijm").transform;
        blob.SetParent(transform, false);
        blob.localPosition = pos;
        Art.Spawn("Rand", Art.Circle, Hud.Ink, new Vector2(-0.2f, -0.05f), new Vector2(size * 0.75f, size * 0.62f), blob, -1);
        Art.Spawn("Rand", Art.Circle, Hud.Ink, new Vector2(0.18f, 0.05f), new Vector2(size * 0.82f, size * 0.7f), blob, -1);
        Art.Spawn("Slijm", Art.Circle, color, new Vector2(-0.2f, -0.05f), new Vector2(size * 0.66f, size * 0.53f), blob, 0);
        Art.Spawn("Slijm", Art.Circle, color, new Vector2(0.18f, 0.05f), new Vector2(size * 0.73f, size * 0.61f), blob, 0);
        Art.Spawn("Glim", Art.Circle, new Color(1, 1, 1, 0.7f), new Vector2(0.22f, 0.15f), new Vector2(0.16f, 0.09f), blob, 1);
        blob.gameObject.AddComponent<Pulse>().amount = 0.06f;
    }

    // Stuiterster: draait rond en heeft een harde, stuiterende collider
    void Star(Vector2 pos, float radius, Color color, float spin)
    {
        var star = new GameObject("Stuiterster").transform;
        star.SetParent(transform, false);
        star.localPosition = pos;
        float s = radius * 2;
        foreach (float a in new[] { 0f, 45f })
            Art.Spawn("Rand", Art.Square, Hud.Ink, Vector2.zero, Vector2.one * (s + 0.08f), star, 1).transform.localRotation = Quaternion.Euler(0, 0, a);
        foreach (float a in new[] { 0f, 45f })
            Art.Spawn("Ster", Art.Square, color, Vector2.zero, Vector2.one * s, star, 2).transform.localRotation = Quaternion.Euler(0, 0, a);
        Art.Spawn("Midden", Art.Circle, Hud.Ink, Vector2.zero, Vector2.one * s * 0.5f, star, 3);
        Art.Spawn("Midden", Art.Circle, Color.white, Vector2.zero, Vector2.one * s * 0.4f, star, 4);
        star.gameObject.AddComponent<Spin>().speed = spin;
        var col = new GameObject("Collider").AddComponent<CircleCollider2D>(); // los kind: draait niet mee, maakt niet uit
        col.transform.SetParent(transform, false);
        col.transform.localPosition = pos;
        col.radius = radius * 1.1f;
        col.sharedMaterial = new PhysicsMaterial2D { bounciness = 1.3f, friction = 0f };
    }

    int Nearest(Vector2 p)
    {
        int best = 0; float bestD = float.MaxValue;
        for (int i = 0; i < points.Count; i++)
        {
            float d = (points[i] - p).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    Vector2 Tangent(int i) => (points[(i + 3) % points.Count] - points[(i - 3 + points.Count) % points.Count]).normalized;

    // Verschil in punten, rondgerekend (zodat over de finish heen geen sprong van een heel rondje ontstaat)
    float Wrap(int delta)
    {
        int n = points.Count;
        if (delta > n / 2) delta -= n;
        if (delta < -n / 2) delta += n;
        return delta;
    }

    // ---------- Spelen ----------

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (!karts.TryGetValue(p.id, out var k) || k.place > 0) return;
        if (m.action == "move") k.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        else if (m.action == "tap" && Time.time >= k.nextBoost) Boost(k, BoostTime, BoostCooldown);
    }

    void Boost(Kart k, float time, float cooldown)
    {
        k.boostUntil = Time.time + time;
        k.nextBoost = Mathf.Max(k.nextBoost, Time.time + cooldown);
        k.rb.AddForce(k.rb.transform.right * 5f, ForceMode2D.Impulse);
        Punchable.Punch(k.rb.transform, 0.35f);
        Juice.Play(Sound.Go, 1.4f, 0.3f);
        Juice.Shake(0.08f, 0.1f);
        Server.Vibrate(k.player.id, 60);
    }

    void FixedUpdate()
    {
        if (!IsRunning) return;
        float dt = Time.fixedDeltaTime;
        foreach (var k in karts.Values)
        {
            var rb = k.rb;
            Vector2 forward = rb.transform.right;

            // Draaien richting de joystick, en gas geven naar hoe ver je hem duwt
            if (k.input.sqrMagnitude > 0.04f && k.place == 0)
            {
                float target = Mathf.Atan2(k.input.y, k.input.x) * Mathf.Rad2Deg;
                rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, target, TurnSpeed * dt));
                rb.AddForce(forward * Accel * k.input.magnitude);
            }

            // Grip: een auto glijdt niet zomaar zijwaarts (een beetje wel = driften!)
            Vector2 right = new Vector2(-forward.y, forward.x);
            Vector2 v = rb.linearVelocity;
            rb.linearVelocity = forward * Vector2.Dot(v, forward) + right * Vector2.Dot(v, right) * 0.88f;

            float max = Time.time < k.boostUntil ? BoostSpeed : MaxSpeed;
            if (Time.time < k.slowUntil) max *= 0.45f; // slijm!
            if (rb.linearVelocity.magnitude > max) rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, rb.linearVelocity.normalized * max, 30f * dt);

            // Je kunt niet van de baan af: kom je tegen de rand, dan zet hij je terug en kaats je eraf
            var pos = rb.position;
            Vector2 center = points[Nearest(pos)];
            Vector2 outward = pos - center;
            if (outward.magnitude > Wall)
            {
                outward.Normalize();
                rb.position = center + outward * Wall;
                float into = Vector2.Dot(rb.linearVelocity, outward);
                if (into > 0)
                {
                    rb.linearVelocity -= outward * into * 1.6f; // botsen = terugkaatsen
                    if (into > 3f) { Juice.Shake(0.08f, 0.08f); Juice.Play(Sound.Hit, 1.2f, 0.3f); }
                }
            }
        }
    }

    protected override void GameUpdate()
    {
        foreach (var k in karts.Values)
        {
            Vector2 pos = k.rb.position;

            // Rijd je naar links? Dan het plaatje spiegelen, anders staat de kart op z'n kop
            bool left = Mathf.Cos(k.rb.rotation * Mathf.Deg2Rad) < 0;
            k.visual.localScale = new Vector3(1, left ? -1 : 1, 1);

            int idx = Nearest(pos);

            // Voortgang langs de baan (geen grote sprongen tellen)
            float delta = Wrap(idx - k.lastIndex);
            k.lastIndex = idx;
            if (k.place == 0 && Mathf.Abs(delta) < 15) k.progress += delta;

            // Boost-pijl?
            foreach (var p in pads)
                if (Time.time > k.nextPad && Vector2.Distance(pos, p) < 0.6f)
                {
                    k.nextPad = Time.time + 1f;
                    Boost(k, 0.9f, 0f);
                    Art.FlashFace(k.animal, Face.Blij, 0.8f);
                    Popup.AtWorld("BOOST!", pos + Vector2.up * 0.7f, Hud.Yellow, 44);
                }

            // Slijm?
            foreach (var s in slimes)
                if (Time.time > k.slowUntil + 0.3f && Vector2.Distance(pos, s) < 0.55f)
                {
                    k.slowUntil = Time.time + 0.7f;
                    Art.FlashFace(k.animal, Face.Geschrokken, 0.9f);
                    Popup.AtWorld("BLEH!", pos + Vector2.up * 0.7f, Hud.Pink, 44);
                    Juice.Play(Sound.Bad, 1.3f, 0.3f);
                    Server.Vibrate(k.player.id, 200);
                }

            // Rondje voltooid?
            int lap = Mathf.FloorToInt(k.progress / points.Count);
            if (lap > k.lap && k.place == 0)
            {
                k.lap = lap;
                WorldConfetti.Burst(points[finishIndex], transform, k.lap >= Laps ? 60 : 30); // confetti bij de finish!
                if (k.lap >= Laps) Finish(k);
                else
                {
                    string text = k.lap == Laps - 1 ? "LAATSTE RONDE!" : $"RONDE {k.lap + 1}/{Laps}";
                    Popup.AtWorld(text, pos + Vector2.up, k.player.Color, 50);
                    Juice.Play(Sound.Good, 1f, 0.4f);
                    Server.SendFeedback(k.player.id, text);
                    Server.Vibrate(k.player.id, 150);
                }
                UpdateLapText(k);
            }
        }
    }

    void Finish(Kart k)
    {
        finished++;
        k.place = finished;
        Art.SetFace(k.animal, Face.Blij);
        k.input = Vector2.zero;
        // Meteen stilstaan op de finish
        k.rb.linearVelocity = Vector2.zero;
        k.rb.angularVelocity = 0;
        k.rb.constraints = RigidbodyConstraints2D.FreezeAll;
        Popup.AtWorld(finished + "e!", k.rb.position + Vector2.up, Hud.Yellow, 100);
        Juice.Shake(0.35f, 0.25f);
        Juice.Play(finished == 1 ? Sound.Win : Sound.Good);
        Server.Vibrate(k.player.id, 500);
        Server.SendFeedback(k.player.id, $"FINISH! {finished}e plek! 🏁");
        if (finished == Players.Count) EndGame();
    }

    void UpdateLapText(Kart k)
    {
        k.lapTag.SetText(k.place > 0 ? $"{k.player.name}  {k.place}e!" : $"{k.player.name}  R{Mathf.Min(k.lap + 1, Laps)}/{Laps}");
    }

    protected override float ScoreFor(PlayerInfo p)
    {
        var k = karts[p.id];
        return k.place > 0 ? 100000f - k.place : k.progress;
    }
}

// Confetti-knal in de wereld: gekleurde snippers die omhoog spatten en weer vallen.
public class WorldConfetti : MonoBehaviour
{
    Vector2 velocity;
    float spin, life;

    public static void Burst(Vector2 pos, Transform parent, int amount)
    {
        Color[] colors = { Hud.Red, Hud.Blue, Hud.Green, Hud.Yellow, Hud.Pink, Hud.Cyan, Hud.Orange, Color.white };
        for (int i = 0; i < amount; i++)
        {
            var sr = Art.Spawn("Confetti", Art.Square, colors[Random.Range(0, colors.Length)], pos,
                new Vector2(Random.Range(0.08f, 0.16f), Random.Range(0.14f, 0.26f)), parent, 20);
            var c = sr.gameObject.AddComponent<WorldConfetti>();
            c.velocity = new Vector2(Random.Range(-4f, 4f), Random.Range(3f, 8f));
            c.spin = Random.Range(-720f, 720f);
            c.life = Random.Range(1f, 1.6f);
        }
    }

    void Update()
    {
        velocity += Vector2.down * 12f * Time.deltaTime; // zwaartekracht
        transform.localPosition += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0, 0, spin * Time.deltaTime);
        life -= Time.deltaTime;
        if (life <= 0) Destroy(gameObject);
    }
}
