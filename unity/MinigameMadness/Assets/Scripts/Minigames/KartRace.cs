using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// KART RACE: 3 rondjes over een ovale baan. Joystick = de kant op wijzen waar je heen wilt.
// BOOST = turbo (even opladen), gele pijlen op de baan = gratis boost. Gras remt af.
// Afsnijden door het gras telt niet: je voortgang telt alleen op de baan.
public class KartRace : Minigame
{
    public override string Title => "KART RACE";
    public override string Instructions => "Wijs met de joystick waar je heen wilt. BOOST = turbo!\nGele pijlen = gratis boost. 3 rondjes, eerste wint!";
    public override string Layout => "joystick";
    public override string ButtonLabel => "BOOST";
    public override float Duration => 60f;

    // Baan = ellips (middenlijn) met deze halve assen, en zo breed (vanaf de middenlijn)
    const float A = 7.4f, B = 3.7f, HalfWidth = 1.25f;
    const int Laps = 3;
    const float Accel = 26f, MaxSpeed = 7.5f, BoostSpeed = 12f, TurnSpeed = 420f; // graden/sec
    const float BoostTime = 0.7f, BoostCooldown = 2.5f;
    static readonly float[] padAngles = { 0f, Mathf.PI }; // boost-pijlen rechts en links op de baan

    class Kart
    {
        public PlayerInfo player;
        public Rigidbody2D rb;
        public Vector2 input;
        public float progress;   // afgelegde hoek in radialen (2*PI = 1 rondje)
        public float lastAngle;
        public int lap;          // voltooide rondjes
        public int place;        // 0 = nog niet gefinisht
        public float boostUntil, nextBoost, nextPad;
        public bool offTrack;
        public Transform visual;      // plaatje (kart + dier), wordt gespiegeld
        public SpriteRenderer animal;
        public Text lapText;
    }

    readonly Dictionary<int, Kart> karts = new Dictionary<int, Kart>();
    int finished;

    // Punt op de middenlijn bij hoek a
    static Vector2 Center(float a) => new Vector2(Mathf.Cos(a) * A, Mathf.Sin(a) * B);
    // "Hoek" van een positie rond het midden van de ellips
    static float AngleOf(Vector2 p) => Mathf.Atan2(p.y / B, p.x / A);
    // Richting waarin je rijdt (tegen de klok in) bij hoek a
    static Vector2 Tangent(float a) => new Vector2(-Mathf.Sin(a) * A, Mathf.Cos(a) * B).normalized;

    protected override void Setup()
    {
        // Gras + baan (baan = heel veel grijze rondjes langs de middenlijn = mooie gladde band)
        Art.Spawn("Gras", Art.Square, new Color32(28, 70, 45, 255), Vector2.zero, new Vector2(20, 11), transform, -10);
        for (int i = 0; i < 90; i++)
        {
            float a = i * Mathf.PI * 2f / 90;
            Art.Spawn("Rand", Art.Circle, new Color32(230, 230, 240, 255), Center(a), Vector2.one * (HalfWidth * 2 + 0.25f), transform, -9);
        }
        for (int i = 0; i < 90; i++)
        {
            float a = i * Mathf.PI * 2f / 90;
            Art.Spawn("Asfalt", Art.Circle, new Color32(60, 60, 72, 255), Center(a), Vector2.one * HalfWidth * 2, transform, -8);
        }

        // Start/finish: geblokte streep onderaan (bij hoek -90 graden, x = 0)
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 2; j++)
                Art.Spawn("Finish", Art.Square, (i + j) % 2 == 0 ? Color.white : Color.black,
                    new Vector2(-0.2f + j * 0.4f, -B - HalfWidth + 0.2f + i * 0.42f), new Vector2(0.4f, 0.42f), transform, -7);

        // Boost-pijlen
        foreach (float a in padAngles)
        {
            var pad = Art.Spawn("Boost", Art.Square, new Color(1f, 0.85f, 0.1f, 0.9f), Center(a), new Vector2(1.1f, 0.7f), transform, -6);
            pad.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(Tangent(a).y, Tangent(a).x) * Mathf.Rad2Deg);
            Art.Spawn("Pijl", Art.Square, new Color(0.6f, 0.4f, 0f), new Vector2(0.15f, 0), new Vector2(0.3f, 0.5f), pad.transform, -5).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        var material = new PhysicsMaterial2D { bounciness = 0.5f, friction = 0f };
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            // Startgrid: net achter de finish, verdeeld over de breedte van de baan
            var pos = new Vector2(-0.9f - (i % 2) * 0.9f, -B - 0.75f + i * 0.5f);
            // Dier in een kart. Het plaatje is van opzij getekend; bij naar links rijden spiegelen we het (zie GameUpdate)
            var (body, animal) = Art.SpawnRider(p, "kart", pos, 1.1f, transform, 2);
            Avatar(p, animal);

            var rb = body.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.linearDamping = 1.2f;
            rb.angularDamping = 5f;
            rb.sharedMaterial = material;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(1.0f, 0.55f);

            var k = new Kart { player = p, rb = rb, lastAngle = AngleOf(pos), visual = body.Find("Beeld"), animal = animal };
            // Rondjes-stand in het grasveld in het midden (de baan loopt bijna tot de rand van het scherm)
            k.lapText = Hud.Label(ui, "", 44, Hud.Center, new Vector2(0, 100 - i * 64), p.Color);
            karts[p.id] = k;
            UpdateLapText(k);
        }
    }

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
        k.rb.AddForce(k.rb.transform.right * 6f, ForceMode2D.Impulse);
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

            // Gras remt flink af
            rb.linearDamping = k.offTrack ? 5f : 1.2f;

            float max = Time.time < k.boostUntil ? BoostSpeed : MaxSpeed;
            if (k.offTrack) max *= 0.55f;
            if (rb.linearVelocity.magnitude > max) rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, rb.linearVelocity.normalized * max, 30f * dt);

            // Binnen het scherm blijven
            var pos = rb.position;
            if (Mathf.Abs(pos.x) > 9.4f || Mathf.Abs(pos.y) > 5.2f)
            {
                rb.position = new Vector2(Mathf.Clamp(pos.x, -9.4f, 9.4f), Mathf.Clamp(pos.y, -5.2f, 5.2f));
                rb.linearVelocity *= -0.3f;
            }
        }
    }

    protected override void GameUpdate()
    {
        foreach (var k in karts.Values)
        {
            Vector2 pos = k.rb.position;
            float angle = AngleOf(pos);

            // Rijd je naar links? Dan het plaatje spiegelen, anders staat de kart op z'n kop
            bool left = Mathf.Cos(k.rb.rotation * Mathf.Deg2Rad) < 0;
            k.visual.localScale = new Vector3(1, left ? -1 : 1, 1);
            k.offTrack = Vector2.Distance(pos, Center(angle)) > HalfWidth;

            // Voortgang alleen op de baan tellen (anders kun je door het gras afsnijden)
            float delta = Mathf.DeltaAngle(k.lastAngle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            k.lastAngle = angle;
            if (!k.offTrack && k.place == 0) k.progress += delta;

            // Boost-pijl geraakt?
            foreach (float a in padAngles)
                if (Time.time > k.nextPad && Vector2.Distance(pos, Center(a)) < 0.8f)
                {
                    k.nextPad = Time.time + 1f;
                    Boost(k, 0.9f, 0f);
                    Art.FlashFace(k.animal, Face.Blij, 0.8f);
                    Popup.AtWorld("BOOST!", pos + Vector2.up * 0.7f, Hud.Yellow, 44);
                }

            // Rondje voltooid?
            int lap = Mathf.FloorToInt(k.progress / (Mathf.PI * 2f));
            if (lap > k.lap && k.place == 0)
            {
                k.lap = lap;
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
        Popup.AtWorld(finished + "e!", k.rb.position + Vector2.up, Hud.Yellow, 100);
        Juice.Shake(0.35f, 0.25f);
        Juice.Play(finished == 1 ? Sound.Win : Sound.Good);
        Server.Vibrate(k.player.id, 500);
        Server.SendFeedback(k.player.id, $"FINISH! {finished}e plek! 🏁");
        if (finished == Players.Count) EndGame();
    }

    void UpdateLapText(Kart k)
    {
        k.lapText.text = k.place > 0 ? $"{k.player.name}: {k.place}e!" : $"{k.player.name}: ronde {Mathf.Min(k.lap + 1, Laps)}/{Laps}";
    }

    protected override float ScoreFor(PlayerInfo p)
    {
        var k = karts[p.id];
        return k.place > 0 ? 10000f - k.place : k.progress;
    }
}
