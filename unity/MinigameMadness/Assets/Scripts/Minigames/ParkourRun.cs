using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// PARKOUR RUN: iedereen rent vanzelf over zijn eigen baan (zelfde parcours voor iedereen).
// TIK = springen, nog een keer in de lucht = dubbele sprong. Spring over blokken en gaten.
// Botsen = even stil, in een gat vallen = terug. Hoe langer zonder fouten, hoe sneller.
// Wie na de tijd het verst is, wint.
public class ParkourRun : Minigame
{
    public override string Title => "PARKOUR RUN";
    public override string Instructions => "Je rent vanzelf! TIK = springen, nog een TIK = dubbele sprong.\nHoge muur? Dubbele sprong! Verste afstand wint.";
    public override string Layout => "button";
    public override string ButtonLabel => "SPRING";
    public override float Duration => 35f;

    const float PlayerX = -6f;                 // waar je poppetje op het scherm staat
    const float LaneHeight = 2.7f;             // 4 banen onder elkaar = 10.8 = schermhoogte
    const float Gravity = 45f, JumpV = 9.5f, DoubleJumpV = 7f; // enkele sprong ~1.0 hoog, dubbel ~1.5
    const float StartSpeed = 6.5f, EndSpeed = 12f;
    const float Size = 0.6f;                   // breedte/hoogte van een renner
    const float KnockBack = 4f;                // na een botsing/gat zoveel terug (vanaf het obstakel)
    const float RunUp = 3f;                    // minimale vrije aanloop vóór het volgende obstakel

    enum Kind { Block, Wall, Pit }

    class Obstacle
    {
        public Kind kind;
        public float x, w, h; // x = begin op het parcours
    }

    class Runner
    {
        public PlayerInfo player;
        public float dist, speed, y, vy, stunUntil;
        public float floor; // hoogte waar je nu op staat (0 = grond, of bovenop een blok)
        public int jumps;
        public bool falling;
        public float groundY;  // y van de grond van deze baan (wereld)
        public Transform body;
        public readonly List<Transform> views = new List<Transform>(); // zelfde volgorde als course
        public readonly List<Transform> stripes = new List<Transform>();
        public readonly List<Transform> skyline = new List<Transform>();
        public Text distText;
    }

    readonly List<Obstacle> course = new List<Obstacle>();
    readonly Dictionary<int, Runner> runners = new Dictionary<int, Runner>();

    protected override void Setup()
    {
        // Parcours maken: begint makkelijk, wordt drukker
        float x = 14f;
        while (x < 600f)
        {
            float r = Random.value;
            var o = r < 0.45f ? new Obstacle { kind = Kind.Block, w = 0.8f, h = 0.75f }
                  : r < 0.7f ? new Obstacle { kind = Kind.Wall, w = 0.6f, h = 1.25f }
                  : new Obstacle { kind = Kind.Pit, w = Random.Range(1.6f, 2.6f) };
            o.x = x;
            course.Add(o);
            x += o.w + Random.Range(4.5f, 9f) + x * 0.004f; // verder op het parcours iets meer ruimte (je gaat sneller)
        }

        var bg = GameBootstrap.Background;
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            float laneTop = 5.4f - LaneHeight * i;
            float ground = laneTop - LaneHeight + 0.45f;
            var run = new Runner { player = p, groundY = ground, speed = StartSpeed };

            // "Daken-sprint" (ontwerp): lucht in jouw kleur, skyline die langzamer meeschuift, dak met gekleurde rand
            Art.Spawn("Lucht", Art.Square, Hud.Sky(p.id), new Vector2(0, laneTop - LaneHeight / 2), new Vector2(24, LaneHeight), transform, -12);
            Art.Spawn("Scheiding", Art.Square, Hud.Ink, new Vector2(0, laneTop - LaneHeight + 0.03f), new Vector2(24, 0.06f), transform, -3);
            for (int b = 0; b < 12; b++)
            {
                float bw = Random.Range(0.9f, 1.9f), bh = Random.Range(0.5f, 1.5f);
                var building = Art.Spawn("Gebouw", Art.Square, b % 3 == 0 ? Hud.SkyMid(p.id) : Color.Lerp(Hud.Sky(p.id), Hud.SkyMid(p.id), 0.6f),
                    new Vector2(-10.5f + b * 1.75f, ground + bh / 2), new Vector2(bw, bh), transform, -11);
                run.skyline.Add(building.transform);
            }
            Art.Spawn("Dak", Art.Square, new Color32(61, 42, 107, 255), new Vector2(0, ground - 0.22f), new Vector2(24, 0.45f), transform, -8);
            Art.Spawn("Dakrand", Art.Square, Hud.Ink, new Vector2(0, ground - 0.02f), new Vector2(24, 0.18f), transform, -8);
            Art.Spawn("Dakrand", Art.Square, p.Color, new Vector2(0, ground - 0.03f), new Vector2(24, 0.1f), transform, -7);
            for (int s = 0; s < 8; s++) // streepjes op de grond = gevoel van snelheid
                run.stripes.Add(Art.Spawn("Streep", Art.Square, new Color(1, 1, 1, 0.12f), Vector2.zero, new Vector2(0.6f, 0.08f), transform, -7).transform);

            // Obstakels (allemaal aanmaken; alleen wat in beeld is staat aan)
            foreach (var o in course)
            {
                var sr = MakeObstacle(o);
                sr.gameObject.SetActive(false);
                run.views.Add(sr.transform);
            }

            // Dier iets groter dan de botsing-maat (Size), dan voelt het eerlijk
            var animal = Art.SpawnPlayer(p, new Vector2(PlayerX, ground + Size / 2), Size * 1.3f, transform, 5);
            run.body = animal.transform;
            Avatar(p, animal);

            run.distText = Hud.Label(ui, "", 40, new Vector2(1, 0.5f), Vector2.zero, p.Color, TextAnchor.MiddleRight);
            run.distText.rectTransform.position = Camera.main.WorldToScreenPoint(new Vector2(7.1f, laneTop - 0.45f)); // links van de timer
            var tag = NameTag(p, new Vector2(-8.4f, laneTop - 0.45f), 26);
            runners[p.id] = run;
            Draw(run);
        }
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (m.action != "tap" || !runners.TryGetValue(p.id, out var r) || r.falling) return;
        bool grounded = r.y <= r.floor + 0.001f;
        if (grounded) { r.vy = JumpV; r.jumps = 1; Juice.Play(Sound.Tap, 1.2f, 0.25f); }
        else if (r.jumps < 2)
        {
            r.vy = DoubleJumpV;
            r.jumps = 2;
            Juice.Play(Sound.Tap, 1.6f, 0.3f);
            Punchable.Punch(r.body, 0.3f);
        }
    }

    protected override void GameUpdate()
    {
        float dt = Time.deltaTime;
        float targetSpeed = Mathf.Lerp(StartSpeed, EndSpeed, Elapsed / Duration);

        foreach (var r in runners.Values)
        {
            bool stunned = Time.time < r.stunUntil;
            r.speed = stunned || r.falling ? 0f : Mathf.MoveTowards(r.speed, targetSpeed, 12f * dt);
            r.dist += r.speed * dt;

            // Wat staat er onder/voor je? Op een blok kun je staan, tegen de zijkant bots je.
            float floor = 0f;
            Obstacle wall = null;
            foreach (var o in course)
            {
                if (o.kind == Kind.Pit || o.x + o.w < r.dist - 1f) continue;
                if (o.x > r.dist + 1f) break;
                bool overlapX = r.dist + Size / 2 > o.x && r.dist - Size / 2 < o.x + o.w;
                if (!overlapX) continue;
                if (r.y >= o.h - 0.1f) floor = Mathf.Max(floor, o.h); // je bent erboven: erop landen
                else wall = o;                                         // je komt er van opzij tegenaan
            }
            r.floor = floor;

            if (wall != null && !r.falling)
            {
                r.dist = SafeSpot(wall.x - KnockBack); // een flink stuk terug, met aanloop
                r.vy = Mathf.Min(r.vy, 0);
                Hit(r, "BONK!", 0.45f);
            }

            // Springen/vallen
            r.vy -= Gravity * dt;
            r.y += r.vy * dt;
            var pit = floor > 0 ? null : ObstacleUnder(r.dist, Kind.Pit);
            if (r.y <= floor && !r.falling)
            {
                if (pit != null && r.y < -0.05f) r.falling = true; // geen grond onder je voeten: vallen!
                else if (pit == null)
                {
                    if (r.jumps > 0) Punchable.Punch(r.body, 0.15f); // landen
                    r.y = floor; r.vy = 0; r.jumps = 0;
                }
            }

            // In een gat gevallen: terug naar vlak voor het gat
            if (r.falling && r.y < -1.6f)
            {
                var hole = ObstacleUnder(r.dist, Kind.Pit, 1f);
                r.dist = SafeSpot((hole != null ? hole.x : r.dist) - KnockBack);
                r.y = 0; r.vy = 0; r.jumps = 0;
                r.falling = false;
                Hit(r, "GAT!", 0.7f);
            }

            Draw(r);
            r.distText.text = Mathf.FloorToInt(r.dist) + " m";
        }
    }

    // Zoek een veilige plek om terug te zetten, op of vóór 'wanted'.
    // Veilig = je staat niet op/in een obstakel, en vóór je is minstens RunUp vrije ruimte,
    // zodat je weer vaart kunt maken en kunt springen (niet vlak voor een muur).
    float SafeSpot(float wanted)
    {
        float d = wanted;
        for (int tries = 0; tries < 20; tries++)
        {
            Obstacle blocker = null;
            foreach (var o in course)
            {
                bool inTheWay = o.x < d + RunUp && o.x + o.w > d - Size / 2 - 0.3f;
                if (inTheWay) { blocker = o; break; }
            }
            if (blocker == null) break;
            d = blocker.x - RunUp; // vóór dit obstakel, met aanloop
        }
        return Mathf.Max(d, 0f);
    }

    protected override bool ShowTitleTag => false; // de banen vullen het hele scherm

    // Krat (licht hout met X), hek (oranje + rode balk erop) of gat (met roze slijm). Kinderen schalen mee met de ouder.
    SpriteRenderer MakeObstacle(Obstacle o)
    {
        if (o.kind == Kind.Pit)
        {
            var pit = Art.Spawn("Gat", Art.Square, new Color32(18, 10, 36, 255), Vector2.zero, new Vector2(o.w, 0.47f), transform, -6);
            Art.Spawn("Slijm", Art.Circle, Hud.Ink, new Vector2(0, -0.32f), new Vector2(1.08f, 0.62f), pit.transform, -5);
            Art.Spawn("Slijm", Art.Circle, Hud.Pink, new Vector2(0, -0.34f), new Vector2(1.0f, 0.54f), pit.transform, -4);
            return pit;
        }
        var box = Art.Spawn(o.kind.ToString(), Art.Square, Hud.Ink, Vector2.zero, new Vector2(o.w, o.h), transform, -5);
        Vector2 inner = new Vector2(1 - 0.12f / o.w, 1 - 0.12f / o.h);
        if (o.kind == Kind.Block)
        {
            Art.Spawn("Hout", Art.Square, new Color32(255, 207, 107, 255), Vector2.zero, inner, box.transform, -4);
            foreach (float a in new[] { 45f, -45f })
                Art.Spawn("Kruis", Art.Square, new Color32(194, 122, 30, 255), Vector2.zero, new Vector2(1.15f, 0.14f), box.transform, -3).transform.localRotation = Quaternion.Euler(0, 0, a);
        }
        else
        {
            Art.Spawn("Hek", Art.Square, Hud.Orange, Vector2.zero, inner, box.transform, -4);
            for (int i = 0; i < 3; i++) // donkere waarschuwingsstrepen
                Art.Spawn("Streep", Art.Square, Hud.Ink, new Vector2(0, -0.3f + i * 0.3f), new Vector2(inner.x, 0.09f), box.transform, -3);
            Art.Spawn("Balk rand", Art.Square, Hud.Ink, new Vector2(0, 0.5f), new Vector2(1.5f, 0.17f), box.transform, -3);
            Art.Spawn("Balk", Art.Square, Hud.Red, new Vector2(0, 0.5f), new Vector2(1.4f, 0.1f), box.transform, -2);
        }
        return box;
    }

    Obstacle ObstacleUnder(float dist, Kind kind, float margin = 0f)
    {
        foreach (var o in course)
        {
            if (o.kind != kind) continue;
            // Je valt pas als je middelste deel boven het gat is (een beetje vergevingsgezind)
            if (dist > o.x + 0.15f - margin && dist < o.x + o.w - 0.15f + margin) return o;
            if (o.x > dist + 2f) break;
        }
        return null;
    }

    void Hit(Runner r, string text, float stun)
    {
        r.stunUntil = Time.time + stun;
        Art.FlashFace(r.body, Face.Geschrokken, stun + 0.2f);
        r.speed = 0;
        Popup.AtWorld(text, r.body.position + Vector3.up * 0.8f, r.player.Color, 50);
        Juice.Shake(0.15f, 0.12f);
        Juice.Play(Sound.Bad, 1.2f, 0.3f);
        Server.Vibrate(r.player.id, 200);
    }

    void Draw(Runner r)
    {
        // Poppetje: draait rond bij een dubbele sprong, zakt weg in een gat
        float bodyY = r.groundY + Size * 0.62f + r.y;
        r.body.position = new Vector3(PlayerX, bodyY, 0);
        r.body.rotation = r.jumps == 2 ? Quaternion.Euler(0, 0, -r.vy * 25f) : Quaternion.identity;
        var sr = r.body.GetComponent<SpriteRenderer>();
        bool blink = Time.time < r.stunUntil && Time.time % 0.15f < 0.075f; // knipperen als je geraakt bent
        sr.color = new Color(1, 1, 1, blink ? 0.35f : 1f);

        // Obstakels schuiven langs (alleen tekenen wat in beeld is)
        for (int i = 0; i < course.Count; i++)
        {
            var o = course[i];
            float sx = PlayerX + (o.x - r.dist) + o.w / 2;
            bool visible = sx > -11f && sx < 11f;
            var v = r.views[i];
            if (v.gameObject.activeSelf != visible) v.gameObject.SetActive(visible);
            if (!visible) continue;
            float y = o.kind == Kind.Pit ? r.groundY - 0.22f : r.groundY + o.h / 2;
            v.position = new Vector3(sx, y, 0);
        }

        // Streepjes op de grond
        for (int s = 0; s < r.stripes.Count; s++)
        {
            float sx = ((s * 2.6f - r.dist) % 20.8f + 20.8f) % 20.8f - 10.4f;
            r.stripes[s].position = new Vector3(sx, r.groundY - 0.3f, 0);
        }

        // Skyline schuift langzamer mee (diepte-effect)
        for (int b = 0; b < r.skyline.Count; b++)
        {
            var t = r.skyline[b];
            float sx = ((b * 1.75f - r.dist * 0.35f) % 21f + 21f) % 21f - 10.5f;
            t.position = new Vector3(sx, t.position.y, 0);
        }
    }

    protected override float ScoreFor(PlayerInfo p) => runners[p.id].dist;
}
