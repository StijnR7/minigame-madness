using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// BALLON BLAZEN: tik om je ballon op te blazen. Groter = meer punten...
// maar iedere ronde heeft een GEHEIME grens. Ga je erover: KNAL, 0 punten.
// Stoppen = gewoon niet meer tikken. Durf jij het?
public class BalloonPump : Minigame
{
    public override string Title => "BALLON BLAZEN";
    public override string Instructions => "Tik = blazen. Grotere ballon = meer punten.\nMaar te groot = KNAL! en 0 punten.";
    public override string Layout => "button";
    public override float Duration => 60f; // veiligheidsgrens; 3 rondes
    protected override bool ShowTimer => false;

    const int Rounds = 3;
    const float RoundTime = 7f;

    class Balloon
    {
        public PlayerInfo player;
        public Transform t;
        public SpriteRenderer sr;
        public int taps;
        public bool popped;
        public Vector2 home;
        public SpriteRenderer animal;
    }

    readonly Dictionary<int, Balloon> balloons = new Dictionary<int, Balloon>();
    readonly Dictionary<int, int> total = new Dictionary<int, int>();
    readonly Dictionary<int, Text> totalTexts = new Dictionary<int, Text>();
    bool pumping;
    int limit; // geheime grens deze ronde (zelfde voor iedereen: eerlijk)
    Text info;
    ArcadePanel infoPanel;

    protected override void Setup()
    {
        // Grond onderin, gele info-balk bovenaan, "geheime grens"-label rechtsboven (ontwerp)
        Art.Spawn("Grond rand", Art.Square, Hud.Ink, new Vector2(0, -3.37f), new Vector2(30, 0.06f), transform, -4);
        Art.Spawn("Grond", Art.Square, new Color32(61, 42, 107, 255), new Vector2(0, -5.4f), new Vector2(30, 4f), transform, -5);
        infoPanel = Hud.TextPanel(ui, "BLAZEN!", 44, Hud.Yellow, Hud.Ink, Hud.Top, new Vector2(0, -80), -2f);
        info = infoPanel.label;
        Hud.TextPanel(ui, "GEHEIME GRENS", 22, Hud.Ink, Hud.Lilac, new Vector2(1, 1), new Vector2(-230, -80), 0f);
        Hud.Diamond(ui, "?", new Vector2(1, 1), new Vector2(-85, -80), 80, Hud.Pink, Hud.Ink);
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            float x = (i - (Players.Count - 1) / 2f) * 4.2f;
            var home = new Vector2(x, -0.5f);
            var sr = Art.Spawn(p.name, Art.Circle, p.Color, home, Vector2.one, transform, 1);
            Art.Spawn("Rand", Art.Circle, Hud.Ink, Vector2.zero, Vector2.one * 1.08f, sr.transform, 0);       // dikke rand
            Art.Spawn("Glim", Art.Circle, new Color(1, 1, 1, 0.55f), new Vector2(-0.22f, 0.2f), new Vector2(0.16f, 0.26f), sr.transform, 2);
            Art.Spawn("Touwtje", Art.Square, new Color(1, 1, 1, 0.4f), new Vector2(x, -2.5f), new Vector2(0.05f, 4f), transform, 0);
            // Dier onderaan het touwtje (houdt de ballon vast)
            var animal = Art.SpawnPlayer(p, new Vector2(x, -2.75f), 1.3f, transform, 2);
            Avatar(p, animal);
            balloons[p.id] = new Balloon { player = p, t = sr.transform, sr = sr, home = home, animal = animal };
            total[p.id] = 0;
            float sx = x * 100f;
            NameTag(p, new Vector2(x, -3.85f), 30);
            totalTexts[p.id] = Hud.Label(ui, "0", 52, Vector2.zero, Vector2.zero);
            totalTexts[p.id].rectTransform.position = Camera.main.WorldToScreenPoint(new Vector2(x, -4.65f));
        }
    }

    protected override void StartGame() => StartCoroutine(RoundLoop());

    IEnumerator RoundLoop()
    {
        for (int round = 1; round <= Rounds; round++)
        {
            // Nieuwe ronde: ballonnen leeg, nieuwe geheime grens
            limit = Random.Range(18, 45);
            foreach (var b in balloons.Values)
            {
                b.taps = 0;
                b.popped = false;
                b.sr.enabled = true;
                b.sr.color = b.player.Color;
            }
            infoPanel.SetText($"RONDE {round}/{Rounds}: BLAZEN!");
            Punchable.Punch(info.transform, 0.4f);
            Juice.Play(Sound.Go, 1f, 0.4f);
            pumping = true;

            for (float t = RoundTime; t > 0; t -= Time.deltaTime)
            {
                infoPanel.SetText($"RONDE {round}/{Rounds}: BLAZEN! {Mathf.CeilToInt(t)}");
                yield return null;
            }
            pumping = false;

            // Uitslag: niet geknapt = aantal taps als punten
            infoPanel.SetText($"De grens was {limit}!");
            Juice.Play(Sound.Good);
            foreach (var b in balloons.Values)
            {
                if (b.popped) continue;
                total[b.player.id] += b.taps;
                totalTexts[b.player.id].text = total[b.player.id].ToString();
                Punchable.Punch(totalTexts[b.player.id].transform, 0.4f);
                Popup.AtWorld("+" + b.taps, b.t.position + Vector3.up * 1.5f, Hud.Yellow, 70);
                Server.SendFeedback(b.player.id, "+" + b.taps + "! 🎈");
                Art.SetFace(b.animal, Face.Blij);
            }
            yield return new WaitForSeconds(2.5f);
        }
        EndGame();
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (!pumping || m.action != "tap" || !balloons.TryGetValue(p.id, out var b) || b.popped) return;
        b.taps++;
        Punchable.Punch(b.t, 0.1f);
        Juice.Play(Sound.Tap, 0.6f + b.taps * 0.03f, 0.2f); // toon stijgt: spanning!

        if (b.taps > limit)
        {
            b.popped = true;
            b.sr.enabled = false;
            Popup.AtWorld("KNAL!", b.t.position, b.player.Color, 110);
            Juice.Shake(0.4f, 0.25f);
            Juice.Play(Sound.Hit, 0.7f, 0.9f);
            Server.Vibrate(p.id, 600);
            Server.SendFeedback(p.id, "KNAL! 💥 0 punten");
        }
    }

    protected override void GameUpdate()
    {
        foreach (var b in balloons.Values)
        {
            // Grootte groeit met de taps; vlak voor de grens gaat hij trillen (hint!)
            float size = 0.8f + b.taps * 0.07f;
            var punch = b.t.GetComponent<Punchable>();
            if (punch != null) punch.SetBaseScale(new Vector3(size, size * 1.15f, 1));
            else b.t.localScale = new Vector3(size, size * 1.15f, 1);

            float danger = limit > 0 ? b.taps / (float)limit : 0;
            // Gezicht: geknapt = verdrietig, bijna te groot = geschrokken (alleen tijdens het blazen)
            if (pumping) Art.SetFace(b.animal, b.popped ? Face.Verdrietig : danger > 0.75f ? Face.Geschrokken : Face.Normaal);
            Vector2 wobble = danger > 0.75f && !b.popped ? Random.insideUnitCircle * (danger - 0.75f) * 0.6f : Vector2.zero;
            b.t.localPosition = b.home + Vector2.up * (size * 0.5f) + wobble;
        }
    }

    protected override float ScoreFor(PlayerInfo p) => total[p.id];
}
