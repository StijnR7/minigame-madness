using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// QUICK DRAW: "Klaar... klaar... NU!" - wie het snelst tikt wint de ronde. Te vroeg = af.
// 3 rondes. Meeste rondes gewonnen wint; bij gelijkspel telt de totale reactietijd.
//
// Let op: de reactietijd wordt gemeten in Unity, dus de internetvertraging zit erin.
// Die is voor iedereen ongeveer gelijk, dus eerlijk genoeg voor een party game.
public class QuickDraw : Minigame
{
    public override string Title => "QUICK DRAW";
    public override string Instructions => "Wacht op NU! en tik dan zo snel mogelijk.\nTe vroeg = af!";
    public override string Layout => "button";
    public override float Duration => 60f; // veiligheidsgrens; het spel stopt zelf na 3 rondes
    protected override bool ShowTimer => false;

    const int Rounds = 3;
    const float Missed = 2000f; // ms-straf als je niet (of te vroeg) tikt

    enum Phase { Ready, Go, Done }
    Phase phase = Phase.Done;
    float goTime;

    readonly Dictionary<int, float> reaction = new Dictionary<int, float>(); // deze ronde: ms, of -1 = te vroeg
    readonly Dictionary<int, int> wins = new Dictionary<int, int>();
    readonly Dictionary<int, float> totalMs = new Dictionary<int, float>();
    readonly Dictionary<int, Text> resultTexts = new Dictionary<int, Text>();
    readonly Dictionary<int, Text> winsTexts = new Dictionary<int, Text>();
    readonly Dictionary<int, SpriteRenderer> animals = new Dictionary<int, SpriteRenderer>();
    Text bigText, roundText;
    SpriteRenderer flash;

    protected override void Setup()
    {
        flash = Art.Spawn("Flash", Art.Square, Color.clear, Vector2.zero, new Vector2(30, 20), transform, -5);
        bigText = Hud.Label(ui, "", 180, Hud.Center, new Vector2(0, 200));
        roundText = Hud.Label(ui, "", 44, Hud.Top, new Vector2(0, -60), new Color(1, 1, 1, 0.6f));

        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            wins[p.id] = 0;
            totalMs[p.id] = 0;
            float x = (i - (Players.Count - 1) / 2f) * 4.2f;
            animals[p.id] = Art.SpawnPlayer(p, new Vector2(x, -0.9f), 2.6f, transform, 1);
            Avatar(p, animals[p.id]);
            float sx = x * 100f; // 1 unit = 100 UI-pixels bij 1080p
            Hud.Label(ui, p.name, 48, Hud.Center, new Vector2(sx, -260), p.Color);
            resultTexts[p.id] = Hud.Label(ui, "", 56, Hud.Center, new Vector2(sx, -340));
            winsTexts[p.id] = Hud.Label(ui, "", 40, Hud.Center, new Vector2(sx, -410), Hud.Yellow);
        }
    }

    protected override void StartGame() => StartCoroutine(RoundLoop());

    IEnumerator RoundLoop()
    {
        for (int round = 1; round <= Rounds; round++)
        {
            roundText.text = $"RONDE {round} / {Rounds}";
            reaction.Clear();
            foreach (var t in resultTexts.Values) { t.text = ""; t.color = Color.white; }
            foreach (var a in animals.Values) Art.SetFace(a, Face.Normaal);

            // --- Klaar... ---
            phase = Phase.Ready;
            flash.color = Color.clear;
            bigText.color = Color.white;
            float wait = Random.Range(2f, 5f);
            for (float t = 0; t < wait; t += Time.deltaTime)
            {
                bigText.text = t % 1.2f < 0.6f ? "Klaar..." : "Klaar.";
                if (reaction.Count == Players.Count) break; // iedereen al te vroeg
                yield return null;
            }

            // --- NU! ---
            phase = Phase.Go;
            goTime = Time.time;
            bigText.text = "NU!";
            bigText.color = Hud.Yellow;
            flash.color = new Color(0.2f, 0.8f, 0.3f, 0.6f);
            Punchable.Punch(bigText.transform, 0.6f);
            Juice.Play(Sound.Go);
            Juice.Shake(0.3f, 0.15f);

            float until = Time.time + 2f;
            while (Time.time < until && reaction.Count < Players.Count) yield return null;

            // --- Ronde-uitslag ---
            phase = Phase.Done;
            flash.color = Color.clear;
            foreach (var p in Players)
            {
                if (!reaction.ContainsKey(p.id)) { reaction[p.id] = -1; resultTexts[p.id].text = "te laat"; }
                totalMs[p.id] += reaction[p.id] < 0 ? Missed : reaction[p.id];
            }
            var valid = reaction.Where(kv => kv.Value >= 0).OrderBy(kv => kv.Value).ToList();
            if (valid.Count > 0)
            {
                var winner = Players.First(p => p.id == valid[0].Key);
                wins[winner.id]++;
                Art.SetFace(animals[winner.id], Face.Blij);
                winsTexts[winner.id].text = new string('*', wins[winner.id]);
                bigText.text = winner.name + "!";
                bigText.color = winner.Color;
                Punchable.Punch(resultTexts[winner.id].transform, 0.5f);
                Juice.Play(Sound.Good);
                Server.Vibrate(winner.id, 300);
                Server.SendFeedback(winner.id, "Ronde gewonnen! ⚡");
            }
            else bigText.text = "Niemand...";
            yield return new WaitForSeconds(2.5f);
        }
        EndGame();
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (m.action != "tap" || reaction.ContainsKey(p.id)) return; // 1 tap per ronde

        if (phase == Phase.Ready)
        {
            reaction[p.id] = -1;
            resultTexts[p.id].text = "TE VROEG!";
            Art.SetFace(animals[p.id], Face.Geschrokken);
            resultTexts[p.id].color = new Color(1f, 0.3f, 0.3f);
            Juice.Play(Sound.Bad);
            Juice.Shake(0.15f, 0.15f);
            Server.Vibrate(p.id, 500);
            Server.SendFeedback(p.id, "Te vroeg! 😬");
        }
        else if (phase == Phase.Go)
        {
            float ms = (Time.time - goTime) * 1000f;
            reaction[p.id] = ms;
            resultTexts[p.id].text = Mathf.RoundToInt(ms) + " ms";
            resultTexts[p.id].color = Color.white;
            Punchable.Punch(resultTexts[p.id].transform, 0.3f);
            Juice.Play(Sound.Tap, 1.2f);
            Server.SendFeedback(p.id, Mathf.RoundToInt(ms) + " ms");
        }
    }

    // Rondes gewonnen telt het zwaarst, daarna snelste totaaltijd
    protected override float ScoreFor(PlayerInfo p) => wins[p.id] * 100000f - totalMs[p.id];
}
