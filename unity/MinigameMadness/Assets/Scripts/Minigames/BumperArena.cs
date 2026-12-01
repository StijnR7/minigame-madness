using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// BUMPER ARENA: duw elkaar uit een krimpende arena. Laatste overlevende wint.
// Joystick = bewegen, DASH-knop (tap) = korte duw.
public class BumperArena : Minigame
{
    public override string Title => "BUMPER ARENA";
    public override string Instructions => "Stuur met de joystick, DASH om te duwen.\nBlijf in de arena!";
    public override string Layout => "joystick";
    public override float Duration => 45f;

    const float StartRadius = 4.8f, EndRadius = 1.6f;
    const float MoveForce = 9f, MaxSpeed = 12f; // MaxSpeed = harde grens, ook voor dash/botsingen
    const float DashImpulse = 9f, DashCooldown = 0.8f;

    float radius;
    Transform arena;
    readonly Dictionary<int, BumperBall> balls = new Dictionary<int, BumperBall>();
    readonly List<int> eliminated = new List<int>(); // volgorde waarin spelers eruit gingen

    protected override void Setup()
    {
        radius = StartRadius;
        // Arena = grote cirkel; rand iets lichter (de rand is puur visueel)
        // Donkere achtergrond met lichtere "zonnestralen" vanuit het midden (ontwerp)
        Art.Spawn("Donker", Art.Square, new Color32(18, 10, 36, 255), Vector2.zero, new Vector2(30, 20), transform, -50);
        for (int i = 0; i < 18; i++)
        {
            var ray = Art.Spawn("Straal", Art.Square, new Color32(27, 16, 51, 255), Vector2.zero, new Vector2(30, 1.4f), transform, -49);
            ray.transform.rotation = Quaternion.Euler(0, 0, i * 20f);
        }
        arena = Art.SpawnArt("arena", Vector2.zero, StartRadius * 2 + 0.4f, transform, -1, new Color32(40, 40, 58, 255)).transform;

        var material = new PhysicsMaterial2D { bounciness = 0.9f, friction = 0f };
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            float angle = i * Mathf.PI * 2f / Players.Count + Mathf.PI / 4f;
            var pos = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (StartRadius * 0.6f);
            // Dier in een bumper-ring (root = physics-object)
            var (sr, animal) = Art.SpawnRider(p, "bumper", pos, 1.15f, transform, 1);
            Avatar(p, animal);

            var rb = sr.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = 2f; // afremmen, anders glijd je eindeloos door
            rb.sharedMaterial = material;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = sr.gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.55f;

            var ball = sr.gameObject.AddComponent<BumperBall>();
            ball.animal = animal;
            ball.player = p;
            ball.rb = rb;
            ball.arena = this;
            balls[p.id] = ball;
        }
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (!balls.TryGetValue(p.id, out var ball) || !ball.alive) return;

        if (m.action == "move")
        {
            ball.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        }
        else if (m.action == "tap" && Time.time >= ball.nextDash)
        {
            ball.nextDash = Time.time + DashCooldown;
            // Dash in de richting van de joystick, of anders de richting waarin je al beweegt
            Vector2 dir = ball.input.sqrMagnitude > 0.01f ? ball.input.normalized
                        : ball.rb.linearVelocity.sqrMagnitude > 0.01f ? ball.rb.linearVelocity.normalized
                        : Random.insideUnitCircle.normalized;
            ball.rb.AddForce(dir * DashImpulse, ForceMode2D.Impulse);
            Punchable.Punch(ball.transform, 0.35f);
            Juice.Play(Sound.Tap, 0.7f, 0.4f);
        }
    }

    void FixedUpdate()
    {
        if (!IsRunning) return;
        foreach (var ball in balls.Values)
        {
            if (!ball.alive) continue;
            ball.rb.AddForce(ball.input * MoveForce);
            if (ball.rb.linearVelocity.magnitude > MaxSpeed)
                ball.rb.linearVelocity = ball.rb.linearVelocity.normalized * MaxSpeed;
        }
    }

    protected override void GameUpdate()
    {
        // Arena krimpt langzaam
        radius = Mathf.Lerp(StartRadius, EndRadius, Elapsed / Duration);
        arena.localScale = Vector3.one * (radius * 2f + 0.4f); // +0.4 = de roze rand valt net buiten de speelruimte

        foreach (var ball in balls.Values)
        {
            if (ball.alive && ball.transform.localPosition.magnitude > radius + 0.3f)
                Eliminate(ball);
        }

        int alive = balls.Values.Count(b => b.alive);
        // Met 1 speler (testen) speel je door tot je eruit valt of de tijd op is
        if (alive <= (Players.Count > 1 ? 1 : 0)) EndGame();
    }

    void Eliminate(BumperBall ball)
    {
        ball.alive = false;
        ball.rb.simulated = false;
        ball.falling = true;
        Art.SetFace(ball.animal, Face.Verdrietig);
        var punch = ball.GetComponent<Punchable>();
        if (punch != null) Destroy(punch); // anders vecht de punch-animatie met het krimpen
        eliminated.Add(ball.player.id);
        Popup.AtWorld("OUT!", ball.transform.position + Vector3.up, ball.player.Color, 80);
        Juice.Shake(0.45f, 0.3f);
        Juice.Play(Sound.Bad);
        Server.Vibrate(ball.player.id, 600);
        Server.SendFeedback(ball.player.id, "Eruit! 💀");
    }

    // Wordt aangeroepen door BumperBall bij een botsing
    public void OnBump(BumperBall a, BumperBall b, float speed)
    {
        if (speed < 3f) return;
        Juice.Shake(Mathf.Min(speed * 0.03f, 0.3f), 0.12f);
        Juice.Play(Sound.Hit, Random.Range(0.8f, 1.2f), Mathf.Min(speed * 0.08f, 0.7f));
        Art.FlashFace(a.animal, Face.Geschrokken, 0.5f);
        Art.FlashFace(b.animal, Face.Geschrokken, 0.5f);
        Server.Vibrate(a.player.id, 80);
        Server.Vibrate(b.player.id, 80);
    }

    protected override float ScoreFor(PlayerInfo p)
    {
        // Eerder eruit = slechter. Nog in leven = beste, en dichter bij het midden is beter.
        int index = eliminated.IndexOf(p.id);
        if (index >= 0) return index;
        return 1000f - balls[p.id].transform.localPosition.magnitude;
    }
}

// Zit op elk balletje: onthoudt input en meldt botsingen aan de arena.
public class BumperBall : MonoBehaviour
{
    public PlayerInfo player;
    public Rigidbody2D rb;
    public BumperArena arena;
    public Vector2 input;
    public SpriteRenderer animal;
    public float nextDash;
    public bool alive = true;
    public bool falling;

    void OnCollisionEnter2D(Collision2D collision)
    {
        var other = collision.gameObject.GetComponent<BumperBall>();
        // Alleen één van de twee meldt de botsing (die met het laagste id)
        if (other != null && player.id < other.player.id)
            arena.OnBump(this, other, collision.relativeVelocity.magnitude);
    }

    void Update()
    {
        // "Vallen": krimpen en draaien tot hij weg is
        if (!falling) return;
        transform.localScale = Vector3.MoveTowards(transform.localScale, Vector3.zero, Time.deltaTime * 2f);
        transform.Rotate(0, 0, 360f * Time.deltaTime);
    }
}
