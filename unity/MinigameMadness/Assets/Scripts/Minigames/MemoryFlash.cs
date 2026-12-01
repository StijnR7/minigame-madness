using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// MEMORY FLASH: onthoud de volgorde van de flitsende vlakken en tik hem na.
// Elke ronde komt er één bij. Fout of te langzaam = af. Langst overleven wint.
public class MemoryFlash : Minigame
{
    public override string Title => "MEMORY FLASH";
    public override string Instructions => "Onthoud de volgorde van de kleuren\nen tik hem na op je telefoon!";
    public override string Layout => "wait"; // eerst kijken; tijdens het natikken krijg je de knoppen
    public override float Duration => 120f;  // veiligheidsgrens
    protected override bool ShowTimer => false;

    const int StartLength = 3;
    // Zelfde 2x2 indeling als de knoppen op de telefoon: 0 linksboven, 1 rechtsboven, 2 linksonder, 3 rechtsonder
    static readonly Vector2[] panelPos = { new Vector2(-1.85f, 1.45f), new Vector2(1.85f, 1.45f), new Vector2(-1.85f, -2.25f), new Vector2(1.85f, -2.25f) };
    static readonly float[] pitch = { 1f, 1.25f, 1.5f, 2f }; // elke kleur een eigen toon

    readonly List<int> sequence = new List<int>();
    readonly SpriteRenderer[] panels = new SpriteRenderer[4];
    readonly Dictionary<int, int> progress = new Dictionary<int, int>(); // hoeveel goed ingetikt deze ronde
    readonly Dictionary<int, int> roundsSurvived = new Dictionary<int, int>();
    readonly Dictionary<int, float> totalTime = new Dictionary<int, float>();
    readonly Dictionary<int, Text> statusTexts = new Dictionary<int, Text>();
    readonly HashSet<int> alive = new HashSet<int>();
    readonly Dictionary<int, SpriteRenderer> animals = new Dictionary<int, SpriteRenderer>();
    readonly HashSet<int> done = new HashSet<int>();   // deze ronde klaar (goed of af)
    readonly HashSet<int> failed = new HashSet<int>(); // deze ronde af
    bool inputPhase;
    float inputStart;
    ArcadePanel infoPanel;
    void SetInfo(string text) => infoPanel.SetText(text);

    protected override void Setup()
    {
        // Donker bord met 4 grote vlakken (ontwerp), iets scheef
        var board = Art.Spawn("Bord", Art.Square, Hud.Ink, new Vector2(0, -0.4f), new Vector2(8f, 8f), transform, -3).transform;
        board.rotation = Quaternion.Euler(0, 0, -1f);
        for (int i = 0; i < 4; i++)
        {
            Art.Spawn("Rand", Art.Square, new Color32(61, 42, 107, 255), panelPos[i], new Vector2(3.5f, 3.5f), transform, -2);
            Art.Spawn("Rand", Art.Square, Hud.Ink, panelPos[i], new Vector2(3.42f, 3.42f), transform, -1);
            panels[i] = Art.Spawn("Vlak" + i, Art.Square, Dim(i), panelPos[i], new Vector2(3.28f, 3.28f), transform);
        }
        infoPanel = Hud.TextPanel(ui, "KIJK GOED!", 48, Hud.Yellow, Hud.Ink, Hud.Top, new Vector2(0, -80), -2f);

        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            alive.Add(p.id);
            roundsSurvived[p.id] = 0;
            totalTime[p.id] = 0;
            // Spelers links en rechts van het speelveld
            var pos = new Vector2(i % 2 == 0 ? -7.4f : 7.4f, i < 2 ? 1.7f : -2.3f);
            animals[p.id] = Art.SpawnPlayer(p, pos, 1.7f, transform, 1);
            Avatar(p, animals[p.id]);
            NameTag(p, pos + Vector2.down * 1.1f, 34);
            statusTexts[p.id] = Hud.Label(ui, "", 40, Vector2.zero, Vector2.zero);
            statusTexts[p.id].rectTransform.position = Camera.main.WorldToScreenPoint(pos + Vector2.down * 1.75f);
        }
    }

    static Color Bright(int i) => PlayerInfo.ColorFor(i + 1);
    static readonly Color32[] dim = { new Color32(74, 31, 53, 255), new Color32(28, 42, 85, 255), new Color32(22, 61, 46, 255), new Color32(74, 58, 18, 255) };
    static Color Dim(int i) => dim[i];

    protected override void StartGame() => StartCoroutine(Rounds());

    IEnumerator Rounds()
    {
        for (int i = 0; i < StartLength - 1; i++) sequence.Add(Random.Range(0, 4));

        while (true)
        {
            sequence.Add(Random.Range(0, 4));

            // --- Laten zien ---
            SetInfo("KIJK GOED! (" + sequence.Count + ")");
            Server.SetLayoutAll("wait");
            foreach (var p in Players)
            {
                bool inGame = alive.Contains(p.id);
                statusTexts[p.id].text = inGame ? "" : "AF";
                statusTexts[p.id].color = inGame ? Color.white : new Color(1f, 0.3f, 0.3f);
            }
            yield return new WaitForSeconds(0.8f);
            float speed = Mathf.Max(0.25f, 0.55f - sequence.Count * 0.02f); // steeds iets sneller
            foreach (int c in sequence)
            {
                panels[c].color = Bright(c);
                Punchable.Punch(panels[c].transform, 0.15f);
                Juice.Play(Sound.Count, pitch[c], 0.4f);
                yield return new WaitForSeconds(speed);
                panels[c].color = Dim(c);
                yield return new WaitForSeconds(0.12f);
            }

            // --- Natikken ---
            SetInfo("JOUW BEURT!");
            Punchable.Punch(infoPanel.transform, 0.4f);
            Juice.Play(Sound.Go, 1f, 0.4f);
            progress.Clear();
            done.Clear();
            failed.Clear();
            foreach (int id in alive)
            {
                progress[id] = 0;
                Server.SetLayout(id, "buttons4");
                Server.SendFeedback(id, "Tik de volgorde! (" + sequence.Count + ")");
            }
            inputStart = Time.time;
            inputPhase = true;
            float limit = 2f + sequence.Count * 0.9f;
            while (Time.time < inputStart + limit && done.Count < alive.Count) yield return null;
            inputPhase = false;

            // Wie niet klaar is, is te laat
            foreach (int id in alive.ToList())
                if (!done.Contains(id)) Out(id, "TE LAAT");
            alive.ExceptWith(failed);

            int needed = Players.Count > 1 ? 1 : 0;
            if (alive.Count <= needed || sequence.Count >= 15)
            {
                SetInfo(alive.Count == 1 ? Players.First(p => alive.Contains(p.id)).name + " WINT!" : "");
                yield return new WaitForSeconds(1f);
                EndGame();
                yield break;
            }
            yield return new WaitForSeconds(1.2f);
        }
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (!inputPhase || m.action != "choice" || !alive.Contains(p.id) || done.Contains(p.id)) return;

        int step = progress[p.id];
        if (m.value != sequence[step])
        {
            Out(p.id, "FOUT");
            return;
        }

        progress[p.id] = step + 1;
        Juice.Play(Sound.Tap, pitch[m.value], 0.25f);
        statusTexts[p.id].text = new string('*', progress[p.id]);
        if (progress[p.id] == sequence.Count)
        {
            done.Add(p.id);
            roundsSurvived[p.id]++;
            totalTime[p.id] += Time.time - inputStart;
            statusTexts[p.id].text = "GOED!";
            Art.FlashFace(animals[p.id], Face.Blij, 1f);
            statusTexts[p.id].color = Hud.Yellow;
            Punchable.Punch(statusTexts[p.id].transform, 0.4f);
            Juice.Play(Sound.Good, 1f, 0.35f);
            Server.SetLayout(p.id, "wait");
            Server.Vibrate(p.id, 60);
        }
    }

    void Out(int id, string reason)
    {
        Art.SetFace(animals[id], Face.Verdrietig);
        done.Add(id);
        failed.Add(id);
        statusTexts[id].text = reason;
        statusTexts[id].color = new Color(1f, 0.3f, 0.3f);
        Juice.Play(Sound.Bad, 1f, 0.4f);
        Juice.Shake(0.2f, 0.15f);
        Server.SetLayout(id, "wait");
        Server.Vibrate(id, 500);
        Server.SendFeedback(id, reason == "FOUT" ? "Fout! Je bent af 😵" : "Te laat! Je bent af ⏰");
    }

    // Meer rondes overleefd = beter; bij gelijkspel was je sneller
    protected override float ScoreFor(PlayerInfo p) => roundsSurvived[p.id] * 1000f - totalTime[p.id];
}
