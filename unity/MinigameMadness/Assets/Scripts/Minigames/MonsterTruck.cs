using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// MONSTER TRUCK DEMOLITION (ontwerp: Monster Truck.dc.html). Free for all, 60 sec, bovenaanzicht.
// Joystick = rijden (wijzen waar je heen wilt), TOETER = korte turbo.
// Ram een ander met je VOORKANT: er vliegt een onderdeel van hem af (spiegels > deuren > wiel > dak > motorkap).
// Alles eraf = je bent nog maar een WIEL (klein, sneller). Word je als wiel geraakt: KAPOT, na 3 sec terug aan een parachute.
// Punten: +1 per afgeslagen onderdeel, +2 als je als wiel iemand raakt, +3 als je een wiel laat ontploffen.
// Tegen frustratie: 2 sec onkwetsbaar na een klap, gereedschapskist elke 15 sec, wie achter staat rijdt iets sneller.
// Beweging en botsingen doen we zelf (geen Unity-physics): zo kunnen we precies bepalen wie wie raakt.
public class MonsterTruck : Minigame
{
    public override string Title => "MONSTER TRUCK";
    public override string Instructions => "Ram anderen met je VOORKANT: er vliegen onderdelen af!\nAlles eraf = je bent een wiel. Wiel geraakt = KAPOT. TOETER = turbo!";
    public override string Layout => "joystick";
    public override string ButtonLabel => "TOETER";
    public override float Duration => 60f;

    // ---------- Instellingen ----------
    const float TruckSpeed = 4.2f, WheelSpeed = 5.5f, TurboFactor = 1.7f, TurboTime = 0.5f, TurboCooldown = 2f;
    const float TurnTruck = 240f, TurnWheel = 360f; // graden per seconde
    const float TruckRadius = 0.55f, WheelRadius = 0.38f;
    const float HitSpeed = 2f, HitFacing = 0.55f;    // minimum snelheid en "recht vooruit" om als klap te tellen
    // Na een botsing: allebei ver terugstuiteren en even geen gas, zodat je niet steeds dezelfde blijft rammen
    const float KnockAttacker = 6f, KnockVictim = 8.5f, KnockBump = 5f; // beginsnelheid van de terugstoot
    const float KnockDecay = 9f;                                         // hoe snel de terugstoot uitloopt
    const float StunAttacker = 0.35f, StunVictim = 0.5f;                 // zo lang even geen gas na een klap
    const float InvulnTime = 2f, RespawnTime = 3f, BoxEvery = 15f, CatchUpBonus = 1.12f;
    const int Parts = 5;
    static readonly string[] PartArt = { "spiegel", "deur", "wiel", "dak", "motorkap" };
    static readonly string[] PartName = { "SPIEGELS", "DEUR", "WIEL", "DAK", "MOTORKAP" };

    // Arena uit het ontwerp (pixels): 96,188 t/m 1824,900
    static readonly Vector2 ArenaMin = DesignPx(96, 900), ArenaMax = DesignPx(1824, 188);
    static readonly (Vector2 pos, float r, string art)[] Obstacles =
    {
        (DesignPx(390, 325), 0.8f, "autowrak_1"), (DesignPx(1530, 335), 0.8f, "autowrak_2"), (DesignPx(960, 815), 0.72f, "autowrak_3"),
    };
    static readonly Vector2[] Spawns = { DesignPx(420, 560), DesignPx(1500, 560), DesignPx(680, 320), DesignPx(1240, 780) };
    static readonly float[] SpawnAngles = { 0, 180, 17, 197 };
    static readonly Vector2[] Landings = { DesignPx(560, 720), DesignPx(1360, 720), DesignPx(700, 330), DesignPx(1220, 330), DesignPx(250, 560), DesignPx(1670, 560) };
    static readonly Vector2[] BoxSpots = { DesignPx(600, 540), DesignPx(1320, 540), DesignPx(960, 300), DesignPx(1660, 790), DesignPx(260, 790) };

    enum Mode { Truck, Wheel, Dead }

    class Truck
    {
        public PlayerInfo player;
        public Mode mode = Mode.Truck;
        public int parts, score;          // parts = hoeveel onderdelen eraf (0..5)
        public Vector2 pos, vel, input;
        public Vector2 kick;      // terugstoot na een botsing (loopt vanzelf uit)
        public float stunUntil;   // tot dan geen gas (momentum weg)
        public float angle, invulnUntil, turboUntil, nextTurbo, respawnAt, nextTrack, nextSmoke;
        public Transform root, body;
        public SpriteRenderer bodySr, wheelSr, animal, flame;
        public Image[] meter;
        public Text scoreText;
        public Image catchUpIcon;
        public float Radius => mode == Mode.Wheel ? WheelRadius : TruckRadius;
        public bool Active => mode != Mode.Dead;
    }

    readonly List<Truck> trucks = new List<Truck>();
    readonly List<Transform> debris = new List<Transform>(); // onderdelen en sporen op de grond
    ArcadePanel commentator;
    float commentUntil, nextBox = 12f;
    Transform box, cross;

    // ---------- Opbouw ----------

    protected override void Setup()
    {
        Vector2 center = (ArenaMin + ArenaMax) / 2, size = ArenaMax - ArenaMin;
        // Moddervloer met harde schaduw, banden rondom
        Art.Spawn("Schaduw", Art.Square, Hud.Ink, center + new Vector2(0.14f, -0.14f), size, transform, -20);
        var floor = Art.Load("modder_vloer");
        if (floor != null) Art.Spawn("Modder", floor, Color.white, center, new Vector2(size.x, size.y / floor.bounds.size.y), transform, -19);
        else Art.Spawn("Modder", Art.Square, new Color32(123, 79, 53, 255), center, size, transform, -19);
        for (float x = ArenaMin.x - 0.28f; x <= ArenaMax.x + 0.3f; x += 0.56f)
        {
            Art.SpawnArt("band_rand", new Vector2(x, ArenaMax.y + 0.28f), 0.56f, transform, -5, Hud.Ink);
            Art.SpawnArt("band_rand", new Vector2(x, ArenaMin.y - 0.28f), 0.56f, transform, -5, Hud.Ink);
        }
        for (float y = ArenaMin.y; y <= ArenaMax.y; y += 0.56f)
        {
            Art.SpawnArt("band_rand", new Vector2(ArenaMin.x - 0.28f, y), 0.56f, transform, -5, Hud.Ink);
            Art.SpawnArt("band_rand", new Vector2(ArenaMax.x + 0.28f, y), 0.56f, transform, -5, Hud.Ink);
        }
        Art.SpawnArt("helling", DesignPx(960, 544), 2.2f, transform, -15, Hud.Disabled);
        foreach (var o in Obstacles) Art.SpawnArt(o.art, o.pos, 2.0f, transform, 4, Hud.Disabled);

        // Trucks
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            var t = new Truck { player = p, pos = Spawns[i % Spawns.Length], angle = SpawnAngles[i % SpawnAngles.Length] };
            t.root = new GameObject(p.name).transform;
            t.root.SetParent(transform, false);
            t.body = new GameObject("Romp").transform;
            t.body.SetParent(t.root, false);
            t.flame = Art.SpawnArt("toetervlam", new Vector2(-1.15f, 0), 1.0f, t.body, 5, Hud.Orange);
            t.flame.enabled = false;
            t.bodySr = Art.SpawnArt(TruckArt(t), Vector2.zero, 1.6f, t.body, 6, p.Color);
            t.wheelSr = Art.SpawnArt("truck_" + Art.ColorName(p.id) + "_wiel", Vector2.zero, 0.84f, t.root, 6, p.Color);
            t.wheelSr.enabled = false;
            t.animal = Art.SpawnPlayer(p, new Vector2(0, 0.04f), 0.72f, t.root, 8);
            Avatar(p, t.animal);
            trucks.Add(t);
            MakeScorePanel(t, i);
        }

        commentator = Hud.TextPanel(ui, "WELKOM BIJ MONSTER TRUCK DEMOLITION!", 30, Hud.Ink, Hud.Yellow, Hud.Top, new Vector2(0, -80), -1f);
        Draw();
    }

    void MakeScorePanel(Truck t, int i)
    {
        float x = (i - (Players.Count - 1) / 2f) * 420f;
        var panel = Hud.Panel(ui, t.player.Color, Hud.Bottom, new Vector2(x, 62), new Vector2(380, 88), i % 2 == 0 ? -2f : 2f);
        Hud.Label(panel.transform, t.player.name, 30, new Vector2(0, 0.5f), new Vector2(18, 14), Hud.Ink, TextAnchor.MiddleLeft, false).gameObject.AddComponent<Skew>();
        t.scoreText = Hud.Label(panel.transform, "0", 48, new Vector2(1, 0.5f), new Vector2(-20, 0), Color.white, TextAnchor.MiddleRight);
        t.meter = new Image[Parts];
        for (int m = 0; m < Parts; m++)
            t.meter[m] = Hud.Box(panel.transform, Hud.Ink, new Vector2(0, 0.5f), new Vector2(30 + m * 34, -22), new Vector2(26, 16));
        t.catchUpIcon = Hud.Box(panel.transform, Color.white, new Vector2(1, 1), new Vector2(-10, 10), new Vector2(54, 54), Art.Load("icoon_inhaal"));
        t.catchUpIcon.enabled = false;
        UpdatePanel(t);
    }

    string TruckArt(Truck t) => "truck_" + Art.ColorName(t.player.id) + "_" + Mathf.Clamp(t.parts, 0, 5);

    // ---------- Input ----------

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        var t = trucks.Find(x => x.player == p);
        if (t == null) return;
        if (m.action == "move") t.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        else if (m.action == "tap" && t.Active && Time.time >= t.nextTurbo)
        {
            t.turboUntil = Time.time + TurboTime;
            t.nextTurbo = Time.time + TurboCooldown;
            // Elk dier toetert anders (andere toonhoogte)
            Juice.Play(Sound.Go, 0.7f + p.skin * 0.12f, 0.45f);
            Punchable.Punch(t.root, 0.2f);
        }
    }

    // ---------- Elke frame ----------

    protected override void GameUpdate()
    {
        float dt = Time.deltaTime;
        int lowest = trucks.Count > 1 ? trucks.Min(x => x.score) : -1;

        foreach (var t in trucks)
        {
            if (t.mode == Mode.Dead) { if (Time.time >= t.respawnAt) Respawn(t); continue; }

            // Draaien naar de joystick en gas geven
            if (t.input.sqrMagnitude > 0.04f)
            {
                float target = Mathf.Atan2(t.input.y, t.input.x) * Mathf.Rad2Deg;
                t.angle = Mathf.MoveTowardsAngle(t.angle, target, (t.mode == Mode.Wheel ? TurnWheel : TurnTruck) * dt);
            }
            float a = t.angle * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float speed = (t.mode == Mode.Wheel ? WheelSpeed : TruckSpeed) * t.input.magnitude;
            if (Time.time < t.turboUntil) speed *= TurboFactor;
            if (t.score == lowest && trucks.Any(x => x.score > lowest)) speed *= CatchUpBonus; // inhaal-bonus
            if (t.mode == Mode.Truck && t.parts >= 3) speed *= 0.9f; // zonder wiel rij je wat slechter
            if (Time.time < t.stunUntil) speed = 0; // net gebotst: even geen gas
            t.vel = Vector2.MoveTowards(t.vel, forward * speed, 14f * dt);
            t.pos += (t.vel + t.kick) * dt;
            t.kick = Vector2.MoveTowards(t.kick, Vector2.zero, KnockDecay * dt);

            KeepInArena(t);
            Bandensporen(t);
            t.flame.enabled = Time.time < t.turboUntil;
            t.catchUpIcon.enabled = t.score == lowest && trucks.Any(x => x.score > lowest);

            // Kapotte motor rookt
            if (t.mode == Mode.Truck && t.parts >= 4 && Time.time > t.nextSmoke)
            {
                t.nextSmoke = Time.time + 0.5f;
                var smoke = Art.SpawnArt("rookwolk", t.pos + new Vector2(0, 0.3f), 0.6f, transform, 12, Color.gray);
                smoke.gameObject.AddComponent<Fade>().life = 1.2f;
            }
        }

        // Botsingen tussen trucks
        for (int i = 0; i < trucks.Count; i++)
            for (int j = i + 1; j < trucks.Count; j++)
                Collide(trucks[i], trucks[j]);

        UpdateBox();
        if (Time.time > commentUntil && commentUntil > 0) { commentator.SetText("RAMMEN MAAR!"); commentUntil = 0; }
        Draw();
    }

    void KeepInArena(Truck t)
    {
        float r = t.Radius;
        // Tegen de banden: terugkaatsen (ook de terugstoot, zodat je niet tegen de rand blijft plakken)
        if (t.pos.x < ArenaMin.x + r) { t.pos.x = ArenaMin.x + r; t.vel.x = Mathf.Abs(t.vel.x) * 0.6f; t.kick.x = Mathf.Abs(t.kick.x); Boing(t); }
        if (t.pos.x > ArenaMax.x - r) { t.pos.x = ArenaMax.x - r; t.vel.x = -Mathf.Abs(t.vel.x) * 0.6f; t.kick.x = -Mathf.Abs(t.kick.x); Boing(t); }
        if (t.pos.y < ArenaMin.y + r) { t.pos.y = ArenaMin.y + r; t.vel.y = Mathf.Abs(t.vel.y) * 0.6f; t.kick.y = Mathf.Abs(t.kick.y); Boing(t); }
        if (t.pos.y > ArenaMax.y - r) { t.pos.y = ArenaMax.y - r; t.vel.y = -Mathf.Abs(t.vel.y) * 0.6f; t.kick.y = -Mathf.Abs(t.kick.y); Boing(t); }
        foreach (var o in Obstacles)
        {
            Vector2 d = t.pos - o.pos;
            float min = o.r + r * 0.8f;
            if (d.magnitude < min && d.sqrMagnitude > 0.0001f)
            {
                t.pos = o.pos + d.normalized * min;
                float into = Vector2.Dot(t.vel, -d.normalized);
                if (into > 0) t.vel += d.normalized * into * 1.5f;
                float kickInto = Vector2.Dot(t.kick, -d.normalized);
                if (kickInto > 0) t.kick += d.normalized * kickInto * 2f;
                if (into > 3f) Boing(t);
            }
        }
    }

    float nextBoing;
    void Boing(Truck t)
    {
        if (t.vel.magnitude < 2.5f || Time.time < nextBoing) return;
        nextBoing = Time.time + 0.3f;
        Popup.AtWorld("BOING!", t.pos + Vector2.up * 0.7f, Hud.Cyan, 40);
        Juice.Play(Sound.Tap, 0.5f, 0.3f);
    }

    void Bandensporen(Truck t)
    {
        if (t.vel.magnitude < 1f || Time.time < t.nextTrack) return;
        t.nextTrack = Time.time + 0.12f;
        var spoor = Art.SpawnArt("bandenspoor", t.pos, t.mode == Mode.Wheel ? 0.3f : 0.55f, transform, -14, new Color(0, 0, 0, 0.3f));
        spoor.transform.rotation = Quaternion.Euler(0, 0, t.angle);
        spoor.color = new Color(1, 1, 1, 0.6f);
        spoor.gameObject.AddComponent<Fade>().life = 2.5f;
    }

    // ---------- Botsen ----------

    void Collide(Truck a, Truck b)
    {
        if (!a.Active || !b.Active) return;
        Vector2 d = b.pos - a.pos;
        float dist = d.magnitude, min = a.Radius + b.Radius;
        if (dist >= min || dist < 0.0001f) return;

        Vector2 n = d / dist;
        // Uit elkaar duwen
        float push = (min - dist) / 2;
        a.pos -= n * push;
        b.pos += n * push;

        // Wie raakt wie? Je moet er met je voorkant op af rijden, met genoeg snelheid.
        bool aHits = Facing(a, n) > HitFacing && a.vel.magnitude > HitSpeed && Time.time > b.invulnUntil;
        bool bHits = Facing(b, -n) > HitFacing && b.vel.magnitude > HitSpeed && Time.time > a.invulnUntil;
        if (aHits && bHits) { if (a.vel.magnitude >= b.vel.magnitude) bHits = false; else aHits = false; }

        float relSpeed = (a.vel - b.vel).magnitude;
        // Momentum weg en ver uit elkaar stuiteren. Wie geraakt wordt vliegt verder weg en heeft langer geen gas,
        // zodat hij kan wegkomen; de rammer stuitert ook terug en moet opnieuw aanloop nemen.
        a.vel = Vector2.zero;
        b.vel = Vector2.zero;
        float knockA = bHits ? KnockVictim : aHits ? KnockAttacker : KnockBump;
        float knockB = aHits ? KnockVictim : bHits ? KnockAttacker : KnockBump;
        a.kick = -n * knockA;
        b.kick = n * knockB;
        a.stunUntil = Time.time + (bHits ? StunVictim : StunAttacker);
        b.stunUntil = Time.time + (aHits ? StunVictim : StunAttacker);

        if (aHits) Hit(a, b, relSpeed, (a.pos + b.pos) / 2);
        else if (bHits) Hit(b, a, relSpeed, (a.pos + b.pos) / 2);
    }

    float Facing(Truck t, Vector2 dirToOther)
    {
        float r = t.angle * Mathf.Deg2Rad;
        return Vector2.Dot(new Vector2(Mathf.Cos(r), Mathf.Sin(r)), dirToOther);
    }

    void Hit(Truck attacker, Truck victim, float relSpeed, Vector2 where)
    {
        victim.invulnUntil = Time.time + InvulnTime;
        string[] bams = { "BAM!", "KRAK!", "BOEM!" };
        Popup.AtWorld(bams[Random.Range(0, bams.Length)], where + Vector2.up * 0.5f, Hud.Yellow, 64);
        Effect("vonken", where, 0.9f);
        Effect("modderspat", where + Random.insideUnitCircle * 0.3f, 1.0f);
        Juice.Shake(Mathf.Min(0.15f + relSpeed * 0.03f, 0.5f), 0.2f);
        Juice.Play(Sound.Hit, Random.Range(0.8f, 1.1f), 0.8f);
        Server.Vibrate(attacker.player.id, 60);
        Server.Vibrate(victim.player.id, 200);
        if (relSpeed > 6f) StartCoroutine(SlowMo());

        if (victim.mode == Mode.Wheel)
        {
            AddScore(attacker, 3, "+3");
            Explode(victim);
            Comment($"{attacker.player.name.ToUpper()} BLAAST {victim.player.name.ToUpper()} OPZIJ!");
            Server.SendFeedback(attacker.player.id, "KAPOT GEMAAKT! +3 💥");
            return;
        }

        int points = attacker.mode == Mode.Wheel ? 2 : 1;
        AddScore(attacker, points, "+" + points);
        Server.SendFeedback(attacker.player.id, $"BAM! +{points}");
        Art.FlashFace(attacker.animal, Face.Blij, 0.7f);
        Art.FlashFace(victim.animal, Face.Geschrokken, 0.9f);

        // Onderdeel vliegt eraf
        int part = victim.parts;
        LoseFlyingPart(victim, part, (victim.pos - attacker.pos).normalized);
        victim.parts++;
        Server.SendFeedback(victim.player.id, $"AU! {PartName[part]} kwijt");
        if (victim.parts >= Parts)
        {
            victim.mode = Mode.Wheel;
            Popup.AtWorld("NOG MAAR EEN WIEL!", victim.pos + Vector2.up * 0.9f, Hud.Pink, 44);
            Comment("OEI, " + victim.player.name.ToUpper() + " IS NOG MAAR EEN WIEL!");
            Server.SendFeedback(victim.player.id, "NOG MAAR EEN WIEL! 😱");
            Server.Vibrate(victim.player.id, 400);
        }
        UpdatePanel(victim);
    }

    void LoseFlyingPart(Truck t, int part, Vector2 away)
    {
        string name = "onderdeel_" + PartArt[part];
        if (part == 1 || part == 3 || part == 4) name += "_" + Art.ColorName(t.player.id); // deur, dak, motorkap in spelerkleur
        var sr = Art.SpawnArt(name, t.pos, 0.6f, transform, 3, t.player.Color);
        StartCoroutine(FlyAway(sr.transform, away + Random.insideUnitCircle * 0.6f));
    }

    IEnumerator FlyAway(Transform part, Vector2 dir)
    {
        // Vliegt weg met een boogje, draait, en blijft dan op de grond liggen
        Vector2 start = part.position;
        Vector2 end = start + dir.normalized * Random.Range(1.5f, 2.8f);
        end = Vector2.Max(ArenaMin + Vector2.one * 0.4f, Vector2.Min(ArenaMax - Vector2.one * 0.4f, end));
        float spin = Random.Range(-720f, 720f);
        for (float k = 0; k < 1; k += Time.deltaTime / 0.6f)
        {
            part.position = Vector2.Lerp(start, end, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
            part.localScale = Vector3.one * 0.6f * (1 + Mathf.Sin(k * Mathf.PI) * 0.5f);
            part.Rotate(0, 0, spin * Time.deltaTime);
            yield return null;
        }
        part.position = end;
        part.localScale = Vector3.one * 0.6f;
        part.GetComponent<SpriteRenderer>().sortingOrder = -13; // op de grond, onder de trucks
        debris.Add(part);
        if (debris.Count > 40) { Destroy(debris[0].gameObject); debris.RemoveAt(0); }
    }

    // ---------- Kapot en terugkomen ----------

    void Explode(Truck t)
    {
        t.mode = Mode.Dead;
        t.respawnAt = Time.time + RespawnTime;
        t.vel = Vector2.zero;
        t.kick = Vector2.zero;
        Effect("explosie", t.pos, 2.4f);
        var wrak = Art.SpawnArt("truck_" + Art.ColorName(t.player.id) + "_wrak", t.pos, 1.6f, transform, 2, Hud.Disabled);
        wrak.transform.rotation = Quaternion.Euler(0, 0, t.angle);
        wrak.gameObject.AddComponent<Fade>().life = 3f;
        Popup.AtWorld("KAPOT!", t.pos + Vector2.up, Hud.Orange, 110);
        Juice.Shake(0.6f, 0.4f);
        Juice.Play(Sound.Bad);
        Server.Vibrate(t.player.id, 800);
        Server.SendFeedback(t.player.id, "KAPOT! 💥 Terug over 3...");
        t.bodySr.enabled = false;
        t.wheelSr.enabled = false;
        Art.SetFace(t.animal, Face.Geschrokken);
        StartCoroutine(FlyingAnimal(t));
        UpdatePanel(t);
    }

    // Dier vliegt door de lucht, landt met sterretjes; dan een parachute met nieuwe truck
    IEnumerator FlyingAnimal(Truck t)
    {
        Vector2 start = t.pos, land = Landings[Random.Range(0, Landings.Length)];
        for (float k = 0; k < 1; k += Time.deltaTime / 0.9f)
        {
            t.root.position = Vector2.Lerp(start, start + new Vector2(Random.value > 0.5f ? 1.5f : -1.5f, 0), k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
            t.animal.transform.Rotate(0, 0, 900 * Time.deltaTime);
            yield return null;
        }
        t.animal.transform.localRotation = Quaternion.identity;
        var stars = Art.SpawnArt("sterretjes", (Vector2)t.root.position + new Vector2(0, 0.55f), 0.9f, transform, 15, Hud.Yellow);
        stars.gameObject.AddComponent<Spin>().speed = 120f;
        yield return new WaitForSeconds(0.6f);
        Destroy(stars.gameObject);

        // Parachute met een nieuwe truck, aftellen erboven
        t.pos = land;
        t.root.gameObject.SetActive(false);
        var chute = new GameObject("Parachute").transform;
        chute.SetParent(transform, false);
        Art.SpawnArt("parachute", new Vector2(0, 1.0f), 1.6f, chute, 14, Color.white);
        Art.SpawnArt(TruckArtFor(t, 0), new Vector2(0, -0.2f), 1.3f, chute, 13, t.player.Color);
        Art.SpawnArt("landingskruis", Vector2.zero, 1.0f, transform, -12, Hud.Yellow).gameObject.AddComponent<Fade>().life = 1.6f;
        var count = Hud.Label(ui, "3", 60, Vector2.zero, Vector2.zero, Color.white);
        float duration = Mathf.Max(0.5f, t.respawnAt - Time.time);
        for (float k = 0; k < 1; k += Time.deltaTime / duration)
        {
            chute.position = land + Vector2.up * (1 - k) * 5f;
            chute.rotation = Quaternion.Euler(0, 0, Mathf.Sin(k * 12) * 8);
            count.text = Mathf.CeilToInt((1 - k) * 3).ToString();
            count.rectTransform.position = Camera.main.WorldToScreenPoint((Vector2)chute.position + Vector2.up * 2.1f);
            yield return null;
        }
        Destroy(count.gameObject);
        Destroy(chute.gameObject);
        Juice.Play(Sound.Tap, 0.8f, 0.4f); // plop
    }

    string TruckArtFor(Truck t, int parts) => "truck_" + Art.ColorName(t.player.id) + "_" + parts;

    void Respawn(Truck t)
    {
        t.mode = Mode.Truck;
        t.parts = 0;
        t.vel = Vector2.zero;
        t.kick = Vector2.zero;
        t.invulnUntil = Time.time + InvulnTime;
        t.root.gameObject.SetActive(true);
        t.root.position = t.pos;
        Art.SetFace(t.animal, Face.Normaal);
        Server.SendFeedback(t.player.id, "Nieuwe truck! 🚚");
        Server.Vibrate(t.player.id, 120);
        UpdatePanel(t);
    }

    // ---------- Gereedschapskist ----------

    void UpdateBox()
    {
        if (box == null && cross == null && Elapsed > nextBox)
            StartCoroutine(DropBox(BoxSpots[Random.Range(0, BoxSpots.Length)]));
        if (box == null) return;
        foreach (var t in trucks)
        {
            if (!t.Active || t.parts == 0 || Vector2.Distance(t.pos, box.position) > 0.75f) continue;
            // 1 onderdeel terug (een wiel wordt weer een truck met 4 onderdelen eraf)
            if (t.mode == Mode.Wheel) t.mode = Mode.Truck;
            t.parts = Mathf.Max(0, Mathf.Min(t.parts, Parts) - 1);
            Popup.AtWorld("GEREPAREERD!", t.pos + Vector2.up, Hud.Green, 56);
            Art.FlashFace(t.animal, Face.Blij, 1f);
            Juice.Play(Sound.Good);
            Server.SendFeedback(t.player.id, "GEREPAREERD! 🔧");
            Server.Vibrate(t.player.id, 80);
            Comment(t.player.name.ToUpper() + " PAKT HET GEREEDSCHAP!");
            UpdatePanel(t);
            Destroy(box.gameObject);
            box = null;
            nextBox = Elapsed + BoxEvery;
            break;
        }
    }

    IEnumerator DropBox(Vector2 spot)
    {
        cross = Art.SpawnArt("landingskruis", spot, 1.2f, transform, -12, Hud.Yellow).transform;
        cross.gameObject.AddComponent<Pulse>().amount = 0.12f;
        Comment("GEREEDSCHAP ONDERWEG!");
        yield return new WaitForSeconds(1.5f);
        var b = Art.SpawnArt("gereedschapskist", spot, 0.92f, transform, 10, Hud.Orange).transform;
        for (float k = 0; k < 1; k += Time.deltaTime / 0.35f)
        {
            b.localScale = Vector3.one * 0.92f * Mathf.Lerp(2.5f, 1f, k);
            yield return null;
        }
        b.localScale = Vector3.one * 0.92f;
        Punchable.Punch(b, 0.4f);
        Juice.Play(Sound.Hit, 1.4f, 0.4f);
        Destroy(cross.gameObject);
        cross = null;
        box = b;
    }

    // ---------- Hulp ----------

    void AddScore(Truck t, int points, string text)
    {
        t.score += points;
        Popup.AtWorld(text, t.pos + Vector2.up * 0.9f, t.player.Color, 60);
        Juice.Play(Sound.Good, 1f + points * 0.1f, 0.35f);
        UpdatePanel(t);
    }

    void UpdatePanel(Truck t)
    {
        t.scoreText.text = t.score.ToString();
        Punchable.Punch(t.scoreText.transform, 0.3f);
        // Meter: wit = onderdeel nog heel, donker = eraf
        int left = t.mode == Mode.Dead ? 0 : Parts - t.parts;
        for (int m = 0; m < Parts; m++) t.meter[m].color = m < left ? Color.white : Hud.Ink;
    }

    void Comment(string text)
    {
        commentator.SetText(text);
        Punchable.Punch(commentator.transform, 0.2f);
        commentUntil = Time.time + 2.5f;
    }

    void Effect(string art, Vector2 pos, float size)
    {
        var sr = Art.SpawnArt(art, pos, size, transform, 16, Hud.Orange);
        sr.gameObject.AddComponent<Fade>().life = 0.5f;
    }

    // Halve seconde slow-motion bij een harde klap
    IEnumerator SlowMo()
    {
        Time.timeScale = 0.3f;
        yield return new WaitForSecondsRealtime(0.35f);
        Time.timeScale = 1f;
    }

    void Draw()
    {
        foreach (var t in trucks)
        {
            if (t.mode == Mode.Dead) continue;
            t.root.position = t.pos;
            t.body.rotation = Quaternion.Euler(0, 0, t.angle);
            bool wheel = t.mode == Mode.Wheel;
            t.wheelSr.enabled = wheel;
            t.bodySr.enabled = !wheel;
            if (!wheel)
            {
                var s = Art.Load(TruckArt(t));
                if (s != null && t.bodySr.sprite != s) t.bodySr.sprite = s;
            }
            // Knipperen als je onkwetsbaar bent
            bool blink = Time.time < t.invulnUntil && Time.time % 0.2f < 0.1f;
            float alpha = blink ? 0.35f : 1f;
            t.bodySr.color = t.wheelSr.color = t.animal.color = new Color(1, 1, 1, alpha);
        }
    }

    protected override void OnDestroy()
    {
        Time.timeScale = 1f; // slow-motion nooit laten hangen
        base.OnDestroy();
    }

    protected override float ScoreFor(PlayerInfo p) => trucks.Find(x => x.player == p).score;
}
