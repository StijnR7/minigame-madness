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
    Text bigText;
    ArcadePanel nuPanel, roundTag;
    SpriteRenderer flash;

    protected override void Setup()
    {
        // Bij NU! wordt het hele scherm groen; onderin een "grond"-strook waar de dieren op staan
        flash = Art.Spawn("Flash", Art.Square, Color.clear, Vector2.zero, new Vector2(30, 20), transform, -20);
        Art.Spawn("Grond rand", Art.Square, Hud.Ink, new Vector2(0, -2.37f), new Vector2(30, 0.06f), transform, -4);
        Art.Spawn("Grond", Art.Square, new Color32(61, 42, 107, 255), new Vector2(0, -4.9f), new Vector2(30, 5f), transform, -5);
        bigText = Hud.Label(ui, "", 190, Hud.Center, new Vector2(0, 260));
        nuPanel = Hud.TextPanel(ui, "NU!", 230, Hud.Yellow, Hud.Ink, Hud.Center, new Vector2(0, 260), -2f, false, 60f);
        nuPanel.gameObject.SetActive(false);
        roundTag = Hud.TextPanel(ui, "RONDE 1 / 3", 32, Hud.Ink, Hud.Lilac, new Vector2(1, 1), new Vector2(-170, -75), -2f);

        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            wins[p.id] = 0;
            totalMs[p.id] = 0;
            float x = (i - (Players.Count - 1) / 2f) * 4.2f;
            animals[p.id] = Art.SpawnPlayer(p, new Vector2(x, -1.25f), 2.3f, transform, 1);
            Avatar(p, animals[p.id]);
            NameTag(p, new Vector2(x, -2.85f), 36);
            resultTexts[p.id] = Hud.Label(ui, "", 52, Vector2.zero, Vector2.zero);
            resultTexts[p.id].rectTransform.position = Camera.main.WorldToScreenPoint(new Vector2(x, -3.65f));
            winsTexts[p.id] = Hud.Label(ui, "", 1, Vector2.zero, Vector2.zero); // anker voor de win-ruitjes
            winsTexts[p.id].rectTransform.position = Camera.main.WorldToScreenPoint(new Vector2(x, -4.4f));
        }
    }

    protected override void StartGame() => StartCoroutine(RoundLoop());

    IEnumerator RoundLoop()
    {
        for (int round = 1; round <= Rounds; round++)
        {
            roundTag.SetText($"<color=#C9B8F0>RONDE</color> <color=#FFFFFF>{round}</color> <color=#C9B8F0>/ {Rounds}</color>");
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
            bigText.text = "";
            nuPanel.gameObject.SetActive(true);
            flash.color = Hud.Green;
            Punchable.Punch(nuPanel.transform, 0.6f);
            Juice.Play(Sound.Go);
            Juice.Shake(0.3f, 0.15f);

            float until = Time.time + 2f;
            while (Time.time < until && reaction.Count < Players.Count) yield return null;

            // --- Ronde-uitslag ---
            phase = Phase.Done;
            flash.color = Color.clear;
            nuPanel.gameObject.SetActive(false);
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
                // Geel ruitje per gewonnen ronde
                var d = Hud.Box(winsTexts[winner.id].transform, Hud.Yellow, Hud.Center, new Vector2((wins[winner.id] - 2) * 36, 0), new Vector2(26, 26));
                d.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                d.gameObject.AddComponent<Outline>().effectColor = Hud.Ink;
                Punchable.Punch(d.transform, 0.6f);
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
