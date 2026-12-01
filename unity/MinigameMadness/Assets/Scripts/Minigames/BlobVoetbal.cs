using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// BLOB VOETBAL (ontwerp: Blob Voetbal.dc.html): voetbal met de dieren in hun bumper-ring.
// 2 spelers = 1 tegen 1, 4 spelers = 2 tegen 2 (rood + blauw tegen groen + geel). Niet met 1 of 3 spelers.
// Joystick = rijden, SCHIET = dash (bal raken tijdens de dash = hard schot).
// Eerste team met 3 goals wint. Na 60 sec wint wie voorstaat; gelijk = golden goal.
public class BlobVoetbal : Minigame
{
    public override string Title => "BLOB VOETBAL";
    public override string Instructions => TeamsText() + "\nRijden met de joystick, SCHIET = dash + hard schot. Eerste met 3 goals wint!";
    public override string Layout => "joystick";
    public override string ButtonLabel => "SCHIET";
    public override float Duration => 60f;

    const int GoalsToWin = 3;
    const float MoveForce = 16f, MaxSpeed = 7f, DashImpulse = 8f, DashCooldown = 0.8f, KickPower = 11f;
    // Veld uit het ontwerp (pixels): links 156, boven 176, 1608 x 868. Doelen 300 hoog.
    static readonly Vector2 FieldMin = DesignPx(156, 1044), FieldMax = DesignPx(1764, 176);
    static readonly float GoalTop = DesignPx(0, 460).y, GoalBottom = DesignPx(0, 760).y;
    static float MidY => (FieldMin.y + FieldMax.y) / 2f;

    class Blob
    {
        public PlayerInfo player;
        public int team;
        public Rigidbody2D rb;
        public SpriteRenderer animal;
        public Vector2 input, home;
        public float nextDash, dashUntil;
    }

    readonly List<Blob> blobs = new List<Blob>();
    readonly int[] goals = new int[2];
    Rigidbody2D ball;
    ArcadePanel scoreLeft, scoreRight;
    bool frozen, goldenGoal;

    protected override void Setup()
    {
        DrawField();
        BuildWalls();

        // Stuiterpaaltjes op de middenlijn
        foreach (var p in new[] { DesignPx(960, 370), DesignPx(960, 850) })
        {
            Art.Spawn("Paal rand", Art.Circle, Hud.Ink, p, Vector2.one * 0.5f, transform, 3);
            Art.Spawn("Paal", Art.Circle, Hud.Cyan, p, Vector2.one * 0.36f, transform, 4).gameObject.AddComponent<Pulse>().amount = 0.08f;
            var col = new GameObject("Paal collider").AddComponent<CircleCollider2D>();
            col.transform.SetParent(transform, false);
            col.transform.localPosition = p;
            col.radius = 0.25f;
            col.sharedMaterial = new PhysicsMaterial2D { bounciness = 1.2f, friction = 0 };
        }

        // Bal
        var ballSr = Art.SpawnArt("bal", new Vector2(0, MidY), 0.7f, transform, 6, Color.white);
        ball = ballSr.gameObject.AddComponent<Rigidbody2D>();
        ball.gravityScale = 0;
        ball.mass = 0.4f;
        ball.linearDamping = 0.7f;
        ball.angularDamping = 0.5f;
        ball.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var bc = ballSr.gameObject.AddComponent<CircleCollider2D>();
        bc.radius = 0.5f;
        bc.sharedMaterial = new PhysicsMaterial2D { bounciness = 0.8f, friction = 0.2f };

        // Spelers in hun bumper-ring
        var mat = new PhysicsMaterial2D { bounciness = 0.6f, friction = 0 };
        foreach (var p in Players)
        {
            var b = new Blob { player = p, team = TeamOf(p) };
            var (root, animal) = Art.SpawnRider(p, "bumper", Vector2.zero, 1.0f, transform, 5);
            b.animal = animal;
            Avatar(p, animal);
            b.rb = root.gameObject.AddComponent<Rigidbody2D>();
            b.rb.gravityScale = 0;
            b.rb.linearDamping = 2.2f;
            b.rb.freezeRotation = true;
            b.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = root.gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            col.sharedMaterial = mat;
            root.gameObject.AddComponent<CollisionRelay>().onHit = (self, c) => OnBump(b, c);
            blobs.Add(b);
        }
        // Beginplekken: team 0 links, team 1 rechts
        foreach (var team in blobs.GroupBy(b => b.team))
        {
            var list = team.ToList();
            for (int i = 0; i < list.Count; i++)
            {
                float side = team.Key == 0 ? -1 : 1;
                float y = list.Count == 1 ? MidY : MidY + (i == 0 ? 1.6f : -1.6f);
                float x = side * (list.Count == 1 ? 3.5f : (i == 0 ? 2.5f : 5f));
                list[i].home = new Vector2(x, y);
            }
        }
        ResetPositions();

        // Score bovenaan: [teamkleur  0]  -  [0  teamkleur]
        scoreLeft = Hud.TextPanel(ui, "0", 70, Hud.Red, Color.white, Hud.Top, new Vector2(-130, -80), -2f, true);
        scoreRight = Hud.TextPanel(ui, "0", 70, Hud.Green, Color.white, Hud.Top, new Vector2(130, -80), 2f, true);
        Hud.Diamond(ui, "VS", Hud.Top, new Vector2(0, -80), 90, Hud.Yellow, Hud.Ink);
    }

    void DrawField()
    {
        // Teamkleur-panelen achter het veld (links team 0, rechts team 1), met harde schaduw
        Art.Spawn("Schaduw", Art.Square, Hud.Ink, (DesignPx(136, 156) + DesignPx(1784, 1064)) / 2 + new Vector2(0.1f, -0.1f), new Vector2(16.48f, 9.08f), transform, -12);
        Art.Spawn("Team links", Art.Square, Hud.Red, (DesignPx(136, 156) + DesignPx(960, 1064)) / 2, new Vector2(8.24f, 9.08f), transform, -11);
        Art.Spawn("Team rechts", Art.Square, Hud.Green, (DesignPx(960, 156) + DesignPx(1784, 1064)) / 2, new Vector2(8.24f, 9.08f), transform, -11);

        // Grasveld met verticale strepen
        Vector2 size = FieldMax - FieldMin, center = (FieldMin + FieldMax) / 2;
        Art.Spawn("Rand", Art.Square, Hud.Ink, center, size + Vector2.one * 0.12f, transform, -10);
        for (int i = 0; i < 16; i++)
            Art.Spawn("Gras", Art.Square, i % 2 == 0 ? new Color32(47, 191, 111, 255) : new Color32(41, 173, 100, 255),
                new Vector2(FieldMin.x + (i + 0.5f) * size.x / 16f, center.y), new Vector2(size.x / 16f, size.y), transform, -9);

        // Witte lijnen: middenlijn, middencirkel, strafschopgebieden
        var line = new Color(1, 1, 1, 0.85f);
        Art.Spawn("Middenlijn", Art.Square, line, new Vector2(0, center.y), new Vector2(0.06f, size.y), transform, -8);
        Art.Spawn("Cirkel", Art.Circle, line, new Vector2(0, center.y), Vector2.one * 2.2f, transform, -8);
        Art.Spawn("Cirkel binnen", Art.Circle, new Color32(44, 182, 105, 255), new Vector2(0, center.y), Vector2.one * 2.08f, transform, -8).sortingOrder = -7;
        foreach (int side in new[] { -1, 1 })
        {
            Box(side, 2.2f, 4.16f, line);
            Box(side, 0.9f, 2.2f, line);
        }
    }

    // Rechthoekje (alleen de lijnen) tegen de achterlijn aan
    void Box(int side, float depth, float height, Color c)
    {
        float edge = side < 0 ? FieldMin.x : FieldMax.x;
        float inner = edge - side * depth;
        float y = MidY;
        Art.Spawn("Lijn", Art.Square, c, new Vector2(inner, y), new Vector2(0.06f, height), transform, -6);
        Art.Spawn("Lijn", Art.Square, c, new Vector2((edge + inner) / 2, y + height / 2), new Vector2(depth, 0.06f), transform, -6);
        Art.Spawn("Lijn", Art.Square, c, new Vector2((edge + inner) / 2, y - height / 2), new Vector2(depth, 0.06f), transform, -6);
    }

    void BuildWalls()
    {
        var mat = new PhysicsMaterial2D { bounciness = 0.7f, friction = 0 };
        float l = FieldMin.x, r = FieldMax.x, t = FieldMax.y, b = FieldMin.y, depth = 1.0f;
        // Boven- en onderkant met openingen voor de doelen, plus de doelen zelf (bakjes achter de lijn)
        Edge(mat, new Vector2(l, GoalTop), new Vector2(l, t), new Vector2(r, t), new Vector2(r, GoalTop));
        Edge(mat, new Vector2(r, GoalBottom), new Vector2(r, b), new Vector2(l, b), new Vector2(l, GoalBottom));
        Edge(mat, new Vector2(l, GoalTop), new Vector2(l - depth, GoalTop), new Vector2(l - depth, GoalBottom), new Vector2(l, GoalBottom));
        Edge(mat, new Vector2(r, GoalTop), new Vector2(r + depth, GoalTop), new Vector2(r + depth, GoalBottom), new Vector2(r, GoalBottom));

        // Doel-plaatjes uit de art
        var left = Art.SpawnArt("doel_roodblauw", new Vector2(l - 0.5f, (GoalTop + GoalBottom) / 2), 1.04f, transform, 7, Hud.Red);
        var right = Art.SpawnArt("doel_groengeel", new Vector2(r + 0.5f, (GoalTop + GoalBottom) / 2), 1.04f, transform, 7, Hud.Green);
        right.flipX = true;
    }

    void Edge(PhysicsMaterial2D mat, params Vector2[] pts)
    {
        var e = new GameObject("Muur").AddComponent<EdgeCollider2D>();
        e.transform.SetParent(transform, false);
        e.points = pts;
        e.sharedMaterial = mat;
    }

    void ResetPositions()
    {
        foreach (var b in blobs)
        {
            b.rb.position = b.home;
            b.rb.linearVelocity = Vector2.zero;
            b.input = Vector2.zero;
        }
        ball.position = new Vector2(0, MidY);
        ball.linearVelocity = Vector2.zero;
        ball.angularVelocity = 0;
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        var b = blobs.Find(x => x.player == p);
        if (b == null || frozen) return;
        if (m.action == "move") b.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        else if (m.action == "tap" && Time.time >= b.nextDash)
        {
            b.nextDash = Time.time + DashCooldown;
            b.dashUntil = Time.time + 0.3f;
            Vector2 dir = b.input.sqrMagnitude > 0.01f ? b.input.normalized
                        : ((Vector2)ball.position - b.rb.position).normalized; // geen richting? Dan naar de bal
            b.rb.AddForce(dir * DashImpulse, ForceMode2D.Impulse);
            Punchable.Punch(b.rb.transform, 0.3f);
            Juice.Play(Sound.Tap, 0.7f, 0.35f);
        }
    }

    void OnBump(Blob b, Collision2D c)
    {
        if (c.rigidbody == ball && Time.time < b.dashUntil)
        {
            // Hard schot: bal weg in de richting van speler -> bal
            Vector2 dir = ((Vector2)ball.position - b.rb.position).normalized;
            ball.linearVelocity = dir * KickPower;
            b.dashUntil = 0;
            Popup.AtWorld("BAM!", ball.position + Vector2.up * 0.6f, Hud.Yellow, 50);
            Juice.Shake(0.2f, 0.12f);
            Juice.Play(Sound.Hit, 1.2f, 0.6f);
            Server.Vibrate(b.player.id, 80);
        }
        else if (c.rigidbody == ball) Juice.Play(Sound.Tap, 1.4f, 0.15f);
    }

    void FixedUpdate()
    {
        if (!IsRunning || frozen) return;
        foreach (var b in blobs)
        {
            b.rb.AddForce(b.input * MoveForce);
            if (b.rb.linearVelocity.magnitude > MaxSpeed * 1.6f) b.rb.linearVelocity = b.rb.linearVelocity.normalized * MaxSpeed * 1.6f;
        }
    }

    protected override void GameUpdate()
    {
        // Bal draait mee met hoe hard hij rolt
        ball.transform.Rotate(0, 0, -ball.linearVelocity.x * 120f * Time.deltaTime);
        if (frozen) return;

        // Goal? Bal helemaal over de achterlijn (in het doel-bakje)
        if (ball.position.x < FieldMin.x - 0.3f) StartCoroutine(Goal(1));
        else if (ball.position.x > FieldMax.x + 0.3f) StartCoroutine(Goal(0));
    }

    IEnumerator Goal(int team)
    {
        frozen = true;
        goals[team]++;
        scoreLeft.SetText(goals[0].ToString());
        scoreRight.SetText(goals[1].ToString());
        Punchable.Punch((team == 0 ? scoreLeft : scoreRight).transform, 0.5f);

        var goalPos = new Vector2(team == 0 ? FieldMax.x + 0.5f : FieldMin.x - 0.5f, (GoalTop + GoalBottom) / 2);
        Popup.AtScreen(goldenGoal ? "GOLDEN GOAL!" : "GOAL!", Vector2.zero, team == 0 ? Hud.Red : Hud.Green, 180);
        WorldConfetti.Burst(goalPos, transform, 50);
        Juice.Shake(0.5f, 0.35f);
        Juice.Play(Sound.Win);
        foreach (var b in blobs)
        {
            Art.FlashFace(b.animal, b.team == team ? Face.Blij : Face.Verdrietig, 2f);
            Server.Vibrate(b.player.id, b.team == team ? 400 : 150);
            Server.SendFeedback(b.player.id, b.team == team ? "GOAL! ⚽" : "Tegengoal...");
            b.rb.linearVelocity = Vector2.zero;
        }
        ball.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(2f);
        if (goals[team] >= GoalsToWin || goldenGoal) { EndGame(); yield break; }
        ResetPositions();
        frozen = false;
    }

    // Tijd op: wie voorstaat wint, bij gelijkspel golden goal (volgende goal wint)
    protected override void OnTimeUp()
    {
        if (goals[0] != goals[1]) { EndGame(); return; }
        if (goldenGoal) return;
        goldenGoal = true;
        Popup.AtScreen("GOLDEN GOAL!", new Vector2(0, 200), Hud.Yellow, 120);
        Juice.Play(Sound.Go);
    }

    protected override float ScoreFor(PlayerInfo p)
    {
        var b = blobs.Find(x => x.player == p);
        return goals[b.team] - goals[1 - b.team]; // beide teamgenoten dezelfde score = dezelfde plek
    }
}
