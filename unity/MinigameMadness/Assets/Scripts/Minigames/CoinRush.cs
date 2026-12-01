using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// MUNTEN JACHT: verzamel zoveel mogelijk munten. Gouden munt = 5.
// DASH tegen iemand aan en hij verliest 2 munten (die je dan kunt pakken!).
public class CoinRush : Minigame
{
    public override string Title => "MUNTEN JACHT";
    public override string Instructions => "Pak zoveel mogelijk munten!\nDASH tegen anderen: dan verliezen ze munten.";
    public override string Layout => "joystick";
    public override float Duration => 30f;

    const float HalfW = 8.5f, HalfH = 4.3f;        // speelveld
    const float MoveForce = 30f, MaxSpeed = 9f;
    const float DashImpulse = 7f, DashCooldown = 0.7f;
    const int MaxCoins = 8;

    class Runner
    {
        public PlayerInfo player;
        public Rigidbody2D rb;
        public Vector2 input;
        public float nextDash, dashUntil;
        public int coins;
        public SpriteRenderer animal;
    }

    class Coin
    {
        public Transform t;
        public int value;
    }

    readonly Dictionary<int, Runner> runners = new Dictionary<int, Runner>();
    readonly Dictionary<Collider2D, Runner> byCollider = new Dictionary<Collider2D, Runner>();
    readonly List<Coin> coins = new List<Coin>();
    readonly Dictionary<int, UnityEngine.UI.Text> scoreTexts = new Dictionary<int, UnityEngine.UI.Text>();
    float nextSpawn;

    protected override void Setup()
    {
        // Veld: geblokte vloer met een dikke gele rand en harde schaduw (ontwerp)
        var size = new Vector2(HalfW * 2, HalfH * 2);
        Art.Spawn("Schaduw", Art.Square, Hud.Ink, new Vector2(0.14f, -0.14f), size + Vector2.one * 0.6f, transform, -6);
        Art.Spawn("Rand", Art.Square, Hud.Ink, Vector2.zero, size + Vector2.one * 0.6f, transform, -5);
        Art.Spawn("Geel", Art.Square, Hud.Yellow, Vector2.zero, size + Vector2.one * 0.44f, transform, -4);
        Art.Spawn("Rand", Art.Square, Hud.Ink, Vector2.zero, size + Vector2.one * 0.16f, transform, -3);
        for (float x = -HalfW; x < HalfW - 0.01f; x += 1.2f)
            for (float y = -HalfH; y < HalfH - 0.01f; y += 1.2f)
            {
                float w = Mathf.Min(1.2f, HalfW - x), h = Mathf.Min(1.2f, HalfH - y);
                bool even = (Mathf.RoundToInt((x + HalfW) / 1.2f) + Mathf.RoundToInt((y + HalfH) / 1.2f)) % 2 == 0;
                Art.Spawn("Vloer", Art.Square, even ? new Color32(51, 36, 92, 255) : new Color32(46, 32, 84, 255), new Vector2(x + w / 2, y + h / 2), new Vector2(w, h), transform, -2);
            }
        // Muren (onzichtbare colliders rondom)
        var walls = new GameObject("Muren");
        walls.transform.SetParent(transform, false);
        var edge = walls.AddComponent<EdgeCollider2D>();
        edge.points = new[] { new Vector2(-HalfW, -HalfH), new Vector2(HalfW, -HalfH), new Vector2(HalfW, HalfH), new Vector2(-HalfW, HalfH), new Vector2(-HalfW, -HalfH) };

        var material = new PhysicsMaterial2D { bounciness = 0.6f, friction = 0f };
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            var pos = new Vector2(i % 2 == 0 ? -6f : 6f, i < 2 ? 2.5f : -2.5f);
            var sr = Art.SpawnPlayer(p, pos, 1.15f, transform, 2);
            Avatar(p, sr);
            var rb = sr.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.linearDamping = 4f;
            rb.sharedMaterial = material;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = sr.gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            sr.gameObject.AddComponent<CollisionRelay>().onHit = OnBump;

            var r = new Runner { player = p, rb = rb, animal = sr };
            runners[p.id] = r;
            byCollider[col] = r;

            float x = (i - (Players.Count - 1) / 2f) * 420f;
            scoreTexts[p.id] = Hud.TextPanel(ui, p.name + ": 00", 34, p.Color, Hud.Ink, Hud.Bottom, new Vector2(x, 50), i % 2 == 0 ? -2f : 2f).label;
        }
        for (int i = 0; i < 5; i++) SpawnCoin(RandomSpot(), Random.value < 0.1f ? 5 : 1);
    }

    static Vector2 RandomSpot() => new Vector2(Random.Range(-HalfW + 0.8f, HalfW - 0.8f), Random.Range(-HalfH + 0.8f, HalfH - 0.8f));

    void SpawnCoin(Vector2 pos, int value)
    {
        // Zilver = 1, goud = 5 (groter, met gloed). Donkere rand + schaduwkant, zoals het ontwerp.
        bool gold = value > 1;
        float d = gold ? 0.95f : 0.6f;
        var coin = new GameObject("Munt").transform;
        coin.SetParent(transform, false);
        coin.localPosition = pos;
        if (gold) Art.Spawn("Gloed", Art.Circle, new Color(1f, 0.8f, 0f, 0.35f), Vector2.zero, Vector2.one * d * 1.7f, coin, 0);
        Art.Spawn("Rand", Art.Circle, Hud.Ink, Vector2.zero, Vector2.one * d, coin, 1);
        Art.Spawn("Schaduw", Art.Circle, gold ? new Color32(229, 154, 0, 255) : new Color32(168, 156, 196, 255), Vector2.zero, Vector2.one * d * 0.8f, coin, 2);
        Art.Spawn("Munt", Art.Circle, gold ? Hud.Yellow : new Color32(230, 225, 242, 255), new Vector2(-0.04f, 0.04f) * d, Vector2.one * d * 0.66f, coin, 3);
        Punchable.Punch(coin, 0.5f);
        coins.Add(new Coin { t = coin, value = value });
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (!runners.TryGetValue(p.id, out var r)) return;
        if (m.action == "move") r.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        else if (m.action == "tap" && Time.time >= r.nextDash)
        {
            r.nextDash = Time.time + DashCooldown;
            r.dashUntil = Time.time + 0.35f; // zo lang telt een botsing als "aanval"
            Vector2 dir = r.input.sqrMagnitude > 0.01f ? r.input.normalized : r.rb.linearVelocity.normalized;
            r.rb.AddForce(dir * DashImpulse, ForceMode2D.Impulse);
            Punchable.Punch(r.rb.transform, 0.35f);
            Juice.Play(Sound.Tap, 0.7f, 0.35f);
        }
    }

    void FixedUpdate()
    {
        if (!IsRunning) return;
        foreach (var r in runners.Values)
        {
            r.rb.AddForce(r.input * MoveForce);
            if (r.rb.linearVelocity.magnitude > MaxSpeed * 1.6f)
                r.rb.linearVelocity = r.rb.linearVelocity.normalized * MaxSpeed * 1.6f;
        }
    }

    protected override void GameUpdate()
    {
        // Munten oppakken
        foreach (var r in runners.Values)
        {
            Vector2 pos = r.rb.position;
            foreach (var c in coins.Where(c => Vector2.Distance(c.t.position, pos) < 0.75f).ToList())
            {
                coins.Remove(c);
                Destroy(c.t.gameObject);
                r.coins += c.value;
                UpdateScore(r);
                Popup.AtWorld("+" + c.value, c.t.position, c.value > 1 ? Hud.Yellow : Color.white, c.value > 1 ? 70 : 44);
                Juice.Play(c.value > 1 ? Sound.Good : Sound.Tap, 1.3f + Random.Range(0f, 0.3f), 0.35f);
                if (c.value > 1) { Juice.Shake(0.15f, 0.1f); Server.Vibrate(r.player.id, 120); Art.FlashFace(r.animal, Face.Blij, 0.6f); }
                else Server.Vibrate(r.player.id, 20);
            }
        }

        // Nieuwe munten bijmaken
        if (Time.time > nextSpawn && coins.Count < MaxCoins)
        {
            nextSpawn = Time.time + 0.6f;
            SpawnCoin(RandomSpot(), Random.value < 0.12f ? 5 : 1);
        }
    }

    // Botsing: wie aan het dashen is, laat de ander munten verliezen
    void OnBump(Collider2D self, Collision2D collision)
    {
        if (!IsRunning || !byCollider.TryGetValue(self, out var attacker)) return;
        if (!byCollider.TryGetValue(collision.collider, out var victim)) return;
        if (Time.time > attacker.dashUntil || victim.coins == 0) return;

        attacker.dashUntil = 0; // één keer per dash
        int lost = Mathf.Min(2, victim.coins);
        victim.coins -= lost;
        UpdateScore(victim);
        for (int i = 0; i < lost; i++)
        {
            Vector2 spot = victim.rb.position + Random.insideUnitCircle.normalized * 1.4f;
            spot.x = Mathf.Clamp(spot.x, -HalfW + 0.5f, HalfW - 0.5f);
            spot.y = Mathf.Clamp(spot.y, -HalfH + 0.5f, HalfH - 0.5f);
            SpawnCoin(spot, 1);
        }
        Popup.AtWorld("-" + lost, victim.rb.position + Vector2.up, new Color(1f, 0.3f, 0.3f), 60);
        Art.FlashFace(victim.animal, Face.Geschrokken, 0.7f);
        Art.FlashFace(attacker.animal, Face.Blij, 0.7f);
        Juice.Shake(0.25f, 0.15f);
        Juice.Play(Sound.Hit, 1f, 0.6f);
        Server.Vibrate(victim.player.id, 250);
        Server.SendFeedback(victim.player.id, "Geraakt! -" + lost);
    }

    void UpdateScore(Runner r) => scoreTexts[r.player.id].text = r.player.name + ": " + r.coins;

    protected override float ScoreFor(PlayerInfo p) => runners[p.id].coins;
}

// Klein hulpje: geeft botsingen van een object door aan een ander script.
public class CollisionRelay : MonoBehaviour
{
    public System.Action<Collider2D, Collision2D> onHit;
    Collider2D own;

    void Awake() => own = GetComponent<Collider2D>();
    void OnCollisionEnter2D(Collision2D collision) => onHit?.Invoke(own != null ? own : GetComponent<Collider2D>(), collision);
}
