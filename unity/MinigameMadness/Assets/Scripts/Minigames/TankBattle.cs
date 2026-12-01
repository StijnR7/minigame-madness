using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// TANK BATTLE (ontwerp: Tank Battle.dc.html): tankjes in een arena met kratten en blokken.
// 2 spelers = 1v1, 3 spelers = ieder voor zich, 4 spelers = 2v2 (rood + blauw tegen groen + geel).
// Joystick = rijden (je schiet altijd naar voren), SCHIET = kogel (max 3 tegelijk, stuitert 2x),
// SCHILD = 1 sec een bubbel die kogels terugkaatst. Elke tank heeft 3 hartjes.
// Pas op: je kunt je teamgenoot (en jezelf) raken! Laatste team dat overblijft wint.
public class TankBattle : Minigame
{
    public override string Title => "TANK BATTLE";
    public override string Instructions => TeamsText(true) + "\nRijden met de joystick, SCHIET = kogel (stuitert!), SCHILD = kaatst terug. 3 hartjes.";
    public override string Layout => "joystick2";
    public override string ButtonLabel => "SCHILD|SCHIET";
    public override float Duration => 60f;

    const float TankRadius = 0.44f, BulletRadius = 0.12f;
    const float Speed = 3.6f, FastSpeed = 5.6f, TurnSpeed = 300f;
    const float BulletSpeed = 7.2f, ShootCooldown = 0.4f, ShieldTime = 1f, ShieldCooldown = 5f;
    const int MaxBullets = 3, Bounces = 2;

    // Arena uit het ontwerp (pixels): 160,180 t/m 1760,1040. Tegels 110x110.
    static readonly Vector2 ArenaMin = DesignPx(160, 1040), ArenaMax = DesignPx(1760, 180);
    static readonly (float x, float y, string art)[] Tiles =
    {
        (905, 240, "krat_top"), (905, 830, "krat_top"), (850, 555, "blok"), (960, 555, "blok"),
        (520, 330, "krat_top"), (520, 770, "krat_top"), (640, 555, "blok"),
        (1290, 330, "krat_top"), (1290, 770, "krat_top"), (1170, 555, "blok"),
    };
    static readonly Vector2[] Spawns = { DesignPx(290, 400), DesignPx(290, 820), DesignPx(1630, 400), DesignPx(1630, 820) };
    static readonly Vector2[] PowerSpots = { DesignPx(960, 460), DesignPx(960, 760), DesignPx(420, 610), DesignPx(1500, 610) };
    static readonly string[] PowerKinds = { "dubbel", "snel", "hart" };

    class Tank
    {
        public PlayerInfo player;
        public int team, hp = 3;
        public Rigidbody2D rb;
        public Transform body, shield, muzzle;
        public SpriteRenderer bodySr, animal;
        public Vector2 input;
        public float angle, nextShot, shieldUntil, nextShield, invulnUntil, flashUntil, dubbelUntil, snelUntil;
        public bool Dead => hp <= 0;
        public Image[] hearts;
    }

    class Bullet
    {
        public Tank owner;
        public Transform t;
        public Vector2 pos, vel;
        public int bounces;
        public float born;
    }

    readonly List<Tank> tanks = new List<Tank>();
    readonly List<Bullet> bullets = new List<Bullet>();
    readonly List<Rect> walls = new List<Rect>(); // blokken waar kogels tegen stuiteren
    readonly List<int> teamsOut = new List<int>(); // volgorde waarin teams af gingen
    Transform powerUp;
    string powerKind;
    float nextPowerUp = 6f, endAt = -1;

    protected override void Setup()
    {
        DrawArena();

        // Tanks
        int n = Players.Count;
        int[] spawnFor = n == 2 ? new[] { 0, 3 } : n == 3 ? new[] { 0, 2, 1 } : new[] { 0, 1, 2, 3 };
        for (int i = 0; i < n; i++)
        {
            var p = Players[i];
            var t = new Tank { player = p, team = TeamOf(p, true) };
            var pos = Spawns[spawnFor[i] % Spawns.Length];
            t.angle = pos.x < 0 ? 0 : 180;

            var root = new GameObject(p.name).transform;
            root.SetParent(transform, false);
            root.localPosition = pos;
            t.rb = root.gameObject.AddComponent<Rigidbody2D>();
            t.rb.gravityScale = 0;
            t.rb.freezeRotation = true;
            t.rb.linearDamping = 6f;
            t.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            root.gameObject.AddComponent<CircleCollider2D>().radius = TankRadius;

            // Romp (draait), dier in het luik (draait niet), schild en mondingsvuur
            t.body = new GameObject("Romp").transform;
            t.body.SetParent(root, false);
            t.bodySr = Art.SpawnArt("tank_" + Art.ColorName(p.id), Vector2.zero, 1.2f, t.body, 3, p.Color);
            t.muzzle = Art.SpawnArt("muzzle", new Vector2(0.75f, 0), 0.36f, t.body, 4, Hud.Yellow).transform;
            t.muzzle.gameObject.SetActive(false);
            t.animal = Art.SpawnPlayer(p, new Vector2(0, 0.08f), 0.68f, root, 5);
            Avatar(p, t.animal);
            t.shield = Art.SpawnArt("schild", Vector2.zero, 1.8f, root, 6, new Color(0.3f, 0.9f, 1f, 0.5f)).transform;
            t.shield.gameObject.SetActive(false);
            tanks.Add(t);
        }

        // Hartjes per speler bovenaan
        for (int i = 0; i < tanks.Count; i++)
        {
            var t = tanks[i];
            float x = (i - (tanks.Count - 1) / 2f) * 400f;
            var panel = Hud.Panel(ui, t.player.Color, Hud.Top, new Vector2(x, -135), new Vector2(340, 70), i % 2 == 0 ? -2f : 2f); // onder de timer
            Hud.Label(panel.transform, t.player.name, 30, new Vector2(0, 0.5f), new Vector2(20, 0), Hud.Ink, TextAnchor.MiddleLeft, false).gameObject.AddComponent<Skew>();
            t.hearts = new Image[3];
            for (int h = 0; h < 3; h++)
            {
                t.hearts[h] = Hud.Box(panel.transform, Color.white, new Vector2(1, 0.5f), new Vector2(-150 + h * 50, 0), new Vector2(46, 46), Art.Load("hartje"));
                t.hearts[h].preserveAspect = true;
            }
        }
    }

    void DrawArena()
    {
        Vector2 center = (ArenaMin + ArenaMax) / 2, size = ArenaMax - ArenaMin;
        // Oranje rand (zoals de waarschuwingsrand in het ontwerp) met donkere omlijning en harde schaduw
        Art.Spawn("Schaduw", Art.Square, Hud.Ink, center + new Vector2(0.1f, -0.1f), size + Vector2.one * 0.6f, transform, -12);
        Art.Spawn("Rand buiten", Art.Square, Hud.Ink, center, size + Vector2.one * 0.6f, transform, -11);
        Art.Spawn("Oranje", Art.Square, Hud.Orange, center, size + Vector2.one * 0.48f, transform, -10);
        Art.Spawn("Rand", Art.Square, Hud.Ink, center, size + Vector2.one * 0.12f, transform, -9);

        // Geblokte vloer (tegels van 1.1)
        for (float x = ArenaMin.x; x < ArenaMax.x - 0.01f; x += 1.1f)
            for (float y = ArenaMin.y; y < ArenaMax.y - 0.01f; y += 1.1f)
            {
                bool even = (Mathf.RoundToInt((x - ArenaMin.x) / 1.1f) + Mathf.RoundToInt((y - ArenaMin.y) / 1.1f)) % 2 == 0;
                float w = Mathf.Min(1.1f, ArenaMax.x - x), h = Mathf.Min(1.1f, ArenaMax.y - y);
                Art.Spawn("Vloer", Art.Square, even ? new Color32(51, 36, 92, 255) : new Color32(46, 32, 84, 255), new Vector2(x + w / 2, y + h / 2), new Vector2(w, h), transform, -8);
            }
        Art.Spawn("Middenlijn", Art.Square, new Color(1, 1, 1, 0.15f), new Vector2(0, center.y), new Vector2(0.06f, size.y), transform, -7);

        // Muren rondom (voor de tanks)
        var edge = new GameObject("Arena-rand").AddComponent<EdgeCollider2D>();
        edge.transform.SetParent(transform, false);
        edge.points = new[] { ArenaMin, new Vector2(ArenaMax.x, ArenaMin.y), ArenaMax, new Vector2(ArenaMin.x, ArenaMax.y), ArenaMin };

        // Kratten en blokken
        foreach (var tile in Tiles)
        {
            var c = DesignPx(tile.x + 55, tile.y + 55);
            Art.Spawn("Schaduw", Art.Square, new Color(0.12f, 0.08f, 0.2f, 0.6f), c + new Vector2(0.08f, -0.1f), Vector2.one * 1.1f, transform, -6);
            var sr = Art.SpawnArt(tile.art, c, 1.1f, transform, -5, Hud.Orange);
            sr.gameObject.AddComponent<BoxCollider2D>().size = Vector2.one; // sprite is 1x1 lokaal
            walls.Add(new Rect(c - Vector2.one * 0.55f, Vector2.one * 1.1f));
        }
    }

    // ---------- Input ----------

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        var t = tanks.Find(x => x.player == p);
        if (t == null || t.Dead) return;
        if (m.action == "move") t.input = Vector2.ClampMagnitude(new Vector2(m.x, m.y), 1f);
        else if (m.action == "tap" && m.value == 1) Shoot(t);
        else if (m.action == "tap" && m.value == 0 && Time.time >= t.nextShield)
        {
            t.shieldUntil = Time.time + ShieldTime;
            t.nextShield = Time.time + ShieldCooldown;
            Juice.Play(Sound.Good, 1.6f, 0.3f);
        }
    }

    void Shoot(Tank t)
    {
        if (Time.time < t.nextShot || bullets.Count(b => b.owner == t) >= MaxBullets) return;
        t.nextShot = Time.time + ShootCooldown;
        bool dubbel = Time.time < t.dubbelUntil;
        foreach (float spread in dubbel ? new[] { -8f, 8f } : new[] { 0f })
        {
            float a = (t.angle + spread) * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var b = new Bullet { owner = t, pos = t.rb.position + dir * 0.75f, vel = dir * BulletSpeed, born = Time.time };
            b.t = Art.SpawnArt("kogel_" + Art.ColorName(t.player.id), b.pos, BulletRadius * 2.6f, transform, 8, t.player.Color).transform;
            bullets.Add(b);
        }
        // Terugslag + mondingsvuur
        t.flashUntil = Time.time + 0.08f;
        float ra = t.angle * Mathf.Deg2Rad;
        t.rb.AddForce(-new Vector2(Mathf.Cos(ra), Mathf.Sin(ra)) * 1.5f, ForceMode2D.Impulse);
        Punchable.Punch(t.body, 0.15f);
        Juice.Play(Sound.Tap, 0.6f, 0.4f);
    }

    // ---------- Bewegen ----------

    void FixedUpdate()
    {
        if (!IsRunning) return;
        foreach (var t in tanks)
        {
            if (t.Dead) { t.rb.linearVelocity = Vector2.zero; continue; }
            if (t.input.sqrMagnitude > 0.04f)
            {
                float target = Mathf.Atan2(t.input.y, t.input.x) * Mathf.Rad2Deg;
                t.angle = Mathf.MoveTowardsAngle(t.angle, target, TurnSpeed * Time.fixedDeltaTime);
                float a = t.angle * Mathf.Deg2Rad;
                float speed = (Time.time < t.snelUntil ? FastSpeed : Speed) * t.input.magnitude;
                t.rb.linearVelocity = Vector2.MoveTowards(t.rb.linearVelocity, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, 30f * Time.fixedDeltaTime);
            }
        }
    }

    protected override void GameUpdate()
    {
        foreach (var t in tanks)
        {
            t.body.rotation = Quaternion.Euler(0, 0, t.angle);
            t.muzzle.gameObject.SetActive(Time.time < t.flashUntil);
            t.shield.gameObject.SetActive(Time.time < t.shieldUntil && !t.Dead);
            if (!t.Dead) t.bodySr.enabled = Time.time > t.invulnUntil || Time.time % 0.16f < 0.08f; // knipperen na een treffer
        }

        UpdateBullets();
        UpdatePowerUp();

        // Einde: nog maar 1 team over (even wachten zodat je de explosie ziet)
        if (endAt < 0 && tanks.Where(t => !t.Dead).Select(t => t.team).Distinct().Count() <= (Players.Count > 1 ? 1 : 0))
            endAt = Time.time + 1.5f;
        if (endAt > 0 && Time.time > endAt) EndGame();
    }

    void UpdateBullets()
    {
        float dt = Time.deltaTime;
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            var b = bullets[i];
            // In 2 stapjes bewegen (x en y apart), zodat we weten tegen welke kant hij stuitert
            bool bounced = false;
            var next = b.pos + new Vector2(b.vel.x * dt, 0);
            if (HitsWall(next)) { b.vel.x = -b.vel.x; bounced = true; } else b.pos = next;
            next = b.pos + new Vector2(0, b.vel.y * dt);
            if (HitsWall(next)) { b.vel.y = -b.vel.y; bounced = true; } else b.pos = next;
            if (bounced)
            {
                b.bounces++;
                if (b.bounces > Bounces) { RemoveBullet(i); continue; }
                Popup.AtWorld("KETS!", b.pos, Color.white, 30);
                Juice.Play(Sound.Tap, 1.8f, 0.15f);
            }
            b.t.position = b.pos;

            // Raak?
            foreach (var t in tanks)
            {
                if (t.Dead || (t == b.owner && Time.time - b.born < 0.2f)) continue;
                if (Vector2.Distance(t.rb.position, b.pos) > TankRadius + BulletRadius) continue;
                if (Time.time < t.shieldUntil)
                {
                    // Schild: kogel kaatst terug en is nu "van" de schilddrager
                    b.vel = (b.pos - t.rb.position).normalized * BulletSpeed;
                    b.owner = t;
                    b.born = Time.time;
                    Juice.Play(Sound.Hit, 1.6f, 0.3f);
                    break;
                }
                if (Time.time > t.invulnUntil) Hit(t, b.owner);
                RemoveBullet(i);
                break;
            }
        }
    }

    bool HitsWall(Vector2 p)
    {
        if (p.x - BulletRadius < ArenaMin.x || p.x + BulletRadius > ArenaMax.x || p.y - BulletRadius < ArenaMin.y || p.y + BulletRadius > ArenaMax.y) return true;
        foreach (var w in walls)
            if (p.x + BulletRadius > w.xMin && p.x - BulletRadius < w.xMax && p.y + BulletRadius > w.yMin && p.y - BulletRadius < w.yMax) return true;
        return false;
    }

    void RemoveBullet(int i)
    {
        Destroy(bullets[i].t.gameObject);
        bullets.RemoveAt(i);
    }

    void Hit(Tank t, Tank shooter)
    {
        t.hp--;
        t.invulnUntil = Time.time + 0.6f;
        UpdateHearts(t);
        bool oeps = shooter != null && shooter.team == t.team; // eigen team (of jezelf) geraakt
        Popup.AtWorld(oeps ? "OEPS!" : "RAAK!", t.rb.position + Vector2.up * 0.8f, oeps ? Hud.Pink : Hud.Yellow, 54);
        Art.FlashFace(t.animal, Face.Geschrokken, 0.8f);
        Juice.Shake(0.25f, 0.15f);
        Juice.Play(Sound.Hit, 1f, 0.7f);
        Server.Vibrate(t.player.id, 250);
        if (t.Dead) Explode(t);
    }

    void Explode(Tank t)
    {
        var boom = Art.SpawnArt("explosie", t.rb.position, 2.2f, transform, 10, Hud.Orange);
        boom.gameObject.AddComponent<Fade>().life = 0.6f;
        Art.SpawnArt("rook", t.rb.position + new Vector2(0.2f, 0.3f), 1.1f, transform, 9, Color.gray).gameObject.AddComponent<Bob>().period = 1.6f;
        var wrak = Art.Load("tank_wrak");
        if (wrak != null) t.bodySr.sprite = wrak;
        t.bodySr.enabled = true;
        t.rb.simulated = false;
        Art.SetFace(t.animal, Face.Verdrietig);
        Popup.AtWorld("BOEM!", t.rb.position + Vector2.up, Hud.Orange, 110);
        Juice.Shake(0.6f, 0.4f);
        Juice.Play(Sound.Bad);
        Server.Vibrate(t.player.id, 700);
        Server.SendFeedback(t.player.id, "Kapot! 💥");
        if (!teamsOut.Contains(t.team) && tanks.Where(x => x.team == t.team).All(x => x.Dead)) teamsOut.Add(t.team);
    }

    void UpdateHearts(Tank t)
    {
        var vol = Art.Load("hartje"); var leeg = Art.Load("hartje_leeg");
        for (int h = 0; h < 3; h++) t.hearts[h].sprite = h < t.hp ? vol : leeg;
        Punchable.Punch(t.hearts[Mathf.Clamp(t.hp, 0, 2)].transform, 0.4f);
    }

    // ---------- Power-ups ----------

    void UpdatePowerUp()
    {
        if (powerUp == null && Elapsed > nextPowerUp)
        {
            powerKind = PowerKinds[Random.Range(0, PowerKinds.Length)];
            powerUp = Art.SpawnArt("powerup_" + powerKind, PowerSpots[Random.Range(0, PowerSpots.Length)], 0.84f, transform, 7, Hud.Yellow).transform;
            powerUp.gameObject.AddComponent<Bob>().period = 0.7f;
            Punchable.Punch(powerUp, 0.5f);
        }
        if (powerUp == null) return;
        foreach (var t in tanks)
        {
            if (t.Dead || Vector2.Distance(t.rb.position, powerUp.position) > 0.75f) continue;
            if (powerKind == "dubbel") t.dubbelUntil = Time.time + 8f;
            if (powerKind == "snel") t.snelUntil = Time.time + 6f;
            if (powerKind == "hart" && t.hp < 3) { t.hp++; UpdateHearts(t); }
            Popup.AtWorld(powerKind == "dubbel" ? "DUBBEL!" : powerKind == "snel" ? "TURBO!" : "+1 HART!", powerUp.position + Vector3.up * 0.6f, Hud.Cyan, 50);
            Art.FlashFace(t.animal, Face.Blij, 0.8f);
            Juice.Play(Sound.Good);
            Destroy(powerUp.gameObject);
            powerUp = null;
            nextPowerUp = Elapsed + 10f;
            break;
        }
    }

    // Beter = team nog in leven, daarna meer hartjes in je team, daarna later af
    protected override float ScoreFor(PlayerInfo p)
    {
        var t = tanks.Find(x => x.player == p);
        var team = tanks.Where(x => x.team == t.team).ToList();
        bool alive = team.Any(x => !x.Dead);
        int outIndex = teamsOut.IndexOf(t.team);
        return (alive ? 1000 : outIndex * 10) + team.Sum(x => Mathf.Max(0, x.hp));
    }
}

// Groter worden en vervagen, daarna weg (voor explosies)
public class Fade : MonoBehaviour
{
    public float life = 0.6f;
    float age;
    SpriteRenderer sr;
    Vector3 baseScale;
    void Awake() { sr = GetComponent<SpriteRenderer>(); baseScale = transform.localScale; }
    void Update()
    {
        age += Time.deltaTime;
        float k = age / life;
        transform.localScale = baseScale * (0.6f + k * 0.8f);
        if (sr != null) sr.color = new Color(1, 1, 1, 1 - k);
        if (age > life) Destroy(gameObject);
    }
}
