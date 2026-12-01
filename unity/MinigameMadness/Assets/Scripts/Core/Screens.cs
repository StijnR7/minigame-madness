using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// De schermen tussen de minigames door: intro + aftellen, tussenstand en podium.
// Het zijn coroutines: GameManager wacht tot ze klaar zijn met 'yield return'.
// Stijl: arcade-chaos (scheve panelen, harde schaduwen, knallen, ruitjes).
public static class Screens
{
    static readonly Color Dim = new Color(0.07f, 0.04f, 0.14f, 0.72f); // donkerpaars waas over het speelveld

    // ---------- Intro: titel, uitleg, 3-2-1-GO ----------
    public static IEnumerator Intro(Minigame game, int number, int total)
    {
        var ui = Hud.Group("Intro");
        Hud.Fill(ui, Dim);
        Hud.TextPanel(ui, $"GAME {number} / {total}", 40, Hud.Ink, Hud.Pink, Hud.Center, new Vector2(0, 360), -2f);

        // Titel op een gele banner met een draaiende knal erachter
        Hud.Burst(ui, Hud.Center, new Vector2(0, 190), 360, Hud.Orange, 25f);
        var title = Hud.TextPanel(ui, game.Title, 120, Hud.Yellow, Hud.Ink, Hud.Center, new Vector2(0, 190));
        title.gameObject.AddComponent<Wobble>().baseAngle = -3f;
        Punchable.Punch(title.transform, 0.6f);

        // Uitleg op een wit paneel
        Hud.TextPanel(ui, game.Instructions, 40, Color.white, Hud.Ink, Hud.Center, new Vector2(0, -10), 1f);
        Juice.Play(Sound.Good);
        Juice.Shake(0.2f, 0.2f);
        yield return new WaitForSeconds(3.5f);

        // Aftellen in een rood ruitje
        var count = Hud.Diamond(ui, "", Hud.Center, new Vector2(0, -260), 260, Hud.Red);
        for (int i = 3; i >= 1; i--)
        {
            count.text = i.ToString();
            Punchable.Punch(count.transform.parent, 0.5f);
            Juice.Play(Sound.Count);
            Juice.Shake(0.1f, 0.1f);
            PartyServer.Instance.Vibrate(PartyServer.All, 50);
            yield return new WaitForSeconds(0.7f);
        }
        Object.Destroy(ui.gameObject);
        Popup.AtScreen("GO!", Vector2.zero, Hud.Yellow, 220);
        Juice.Play(Sound.Go);
        Juice.Shake(0.35f, 0.25f);
        PartyServer.Instance.Vibrate(PartyServer.All, 200);
    }

    // ---------- Tussenstand ----------
    public static IEnumerator Scores(List<PlayerInfo> players, Dictionary<int, int> gained, bool isLast)
    {
        var server = PartyServer.Instance;
        var ui = Hud.Group("Scores");
        Hud.Fill(ui, Dim);
        var title = Hud.TextPanel(ui, isLast ? "EINDSTAND!" : "TUSSENSTAND", 90, Hud.Pink, Hud.Ink, Hud.Top, new Vector2(0, -120), -2f);
        Punchable.Punch(title.transform, 0.4f);

        var sorted = players.OrderByDescending(p => p.score).ToList();
        var totals = new List<(Text text, int from, int to)>();
        for (int i = 0; i < sorted.Count; i++)
        {
            var p = sorted[i];
            int gain = gained.TryGetValue(p.id, out int g) ? g : 0;
            int rank = 1 + players.Count(o => o.score > p.score);
            float y = 200 - i * 150;

            // Rij = scheef paneel in de spelerkleur, om en om iets gedraaid
            var row = Hud.Panel(ui, p.Color, Hud.Center, new Vector2(40, y), new Vector2(1000, 115), i % 2 == 0 ? -1f : 1f);
            Hud.Diamond(row.transform, rank.ToString(), new Vector2(0, 0.5f), new Vector2(-95, 0), 110, rank == 1 ? Hud.Yellow : Hud.Ink, rank == 1 ? Hud.Ink : Color.white);
            // Dier links in de rij: 1e blij, laatste verdrietig
            var animal = Art.PlayerImage(row.transform, p, new Vector2(0, 0.5f), new Vector2(85, 12), 135);
            Art.SetFace(animal, rank == 1 ? Face.Blij : rank == players.Count && players.Count > 1 ? Face.Verdrietig : Face.Normaal);
            var name = Hud.Label(row.transform, p.name, 56, new Vector2(0, 0.5f), new Vector2(175, 0), Hud.Ink, TextAnchor.MiddleLeft, false);
            name.gameObject.AddComponent<Skew>();
            if (gain > 0) Hud.TextPanel(row.transform, "+" + gain, 40, Hud.Ink, Hud.Yellow, new Vector2(1, 0.5f), new Vector2(-290, 0), 3f);
            var total = Hud.Label(row.transform, (p.score - gain).ToString(), 66, new Vector2(1, 0.5f), new Vector2(-40, 0), Color.white, TextAnchor.MiddleRight);
            total.gameObject.AddComponent<Skew>();
            totals.Add((total, p.score - gain, p.score));
            Punchable.Punch(row.transform, 0.15f);

            // Persoonlijke feedback op de telefoon
            server.SendFeedback(p.id, $"+{gain}!\nJe staat {rank}e!");
            server.Vibrate(p.id, rank == 1 ? 300 : 120);
        }
        Juice.Play(Sound.Good);

        // Scores laten optellen (tel-animatie)
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            foreach (var row in totals) row.text.text = Mathf.RoundToInt(Mathf.Lerp(row.from, row.to, t)).ToString();
            yield return null;
        }
        foreach (var row in totals)
        {
            row.text.text = row.to.ToString();
            Punchable.Punch(row.text.transform, 0.3f);
        }
        Juice.Play(Sound.Tap, 1.5f);
        yield return new WaitForSeconds(isLast ? 2f : 3f);
        Object.Destroy(ui.gameObject);
    }

    // ---------- Podium ----------
    public static IEnumerator Podium(List<PlayerInfo> players)
    {
        var server = PartyServer.Instance;
        var ui = Hud.Group("Podium");
        Hud.Fill(ui, new Color(Dim.r, Dim.g, Dim.b, 0.4f));
        var sorted = players.OrderByDescending(p => p.score).ToList();

        // Volgorde op het scherm: 2e links, 1e midden, 3e rechts, 4e helemaal rechts
        float[] xPos = { 0, -440, 440, 790 };
        float[] heights = { 400, 290, 210, 140 };

        // Van laatste naar eerste plek onthullen = spanning!
        for (int i = sorted.Count - 1; i >= 0; i--)
        {
            var p = sorted[i];
            int rank = 1 + players.Count(o => o.score > p.score);
            float h = heights[Mathf.Min(rank - 1, 3)];
            if (rank == 1) Hud.Burst(ui, Hud.Bottom, new Vector2(xPos[i], h + 200), 420, Hud.Orange, 30f);

            var block = Hud.Panel(ui, p.Color, Hud.Bottom, new Vector2(xPos[i], h / 2 + 50), new Vector2(300, h), 0, 10f);
            Hud.Diamond(block.transform, rank.ToString(), Hud.Center, new Vector2(0, 10), 140, rank == 1 ? Hud.Yellow : Color.white, Hud.Ink);
            var pts = Hud.Label(block.transform, p.score + " PT", 36, Hud.Bottom, new Vector2(0, 30), Hud.Ink, TextAnchor.MiddleCenter, false);
            pts.gameObject.AddComponent<Skew>();
            // Dier staat bovenop zijn blok (en stuitert), naam op een donker labeltje erboven
            var animal = Art.PlayerImage(block.transform, p, Hud.Top, new Vector2(0, 100), 200);
            Art.SetFace(animal, rank == 1 ? Face.Blij : rank == players.Count && players.Count > 1 ? Face.Verdrietig : Face.Normaal);
            animal.gameObject.AddComponent<Bob>().delay = i * 0.15f;
            Hud.TextPanel(block.transform, p.name, 40, Hud.Ink, Color.white, Hud.Top, new Vector2(0, 235), i % 2 == 0 ? -3f : 3f);

            Punchable.Punch(block.transform, 0.3f);
            Juice.Play(rank == 1 ? Sound.Win : Sound.Count);
            Juice.Shake(rank == 1 ? 0.4f : 0.15f, 0.25f);

            server.SendFeedback(p.id, rank == 1 ? "JIJ WINT! 🏆" : $"{rank}e plek!");
            server.Vibrate(p.id, rank == 1 ? 800 : 150);
            yield return new WaitForSeconds(rank == 2 ? 1.5f : 0.9f);
        }

        var winner = sorted.FirstOrDefault();
        if (winner != null)
        {
            var title = Hud.TextPanel(ui, winner.name.ToUpper() + " WINT!", 110, Hud.Yellow, Hud.Ink, Hud.Top, new Vector2(0, -120));
            title.gameObject.AddComponent<Wobble>().baseAngle = -3f;
            Punchable.Punch(title.transform, 0.6f);
            Confetti.Burst(ui, 120);
        }
        Hud.TextPanel(ui, "SPATIE = NOG EEN POTJE", 34, Color.white, Hud.Ink, Hud.Top, new Vector2(0, -250), 2f);

        if (AutoTest.Active) yield return new WaitForSeconds(4f);
        else yield return new WaitUntil(GameManager.StartPressed);
        Object.Destroy(ui.gameObject);
    }
}

// Simpele confetti: gekleurde UI-blokjes die naar beneden dwarrelen.
public class Confetti : MonoBehaviour
{
    Vector2 velocity;
    float spin;

    public static void Burst(Transform parent, int amount)
    {
        Color[] colors = { Hud.Red, Hud.Blue, Hud.Green, Hud.Yellow, Hud.Pink, Hud.Cyan, Hud.Orange };
        for (int i = 0; i < amount; i++)
        {
            var color = colors[Random.Range(0, colors.Length)];
            var img = Hud.Box(parent, color, Hud.Top, new Vector2(Random.Range(-950f, 950f), Random.Range(0f, 300f)),
                new Vector2(Random.Range(12f, 26f), Random.Range(20f, 40f)));
            var c = img.gameObject.AddComponent<Confetti>();
            c.velocity = new Vector2(Random.Range(-60f, 60f), Random.Range(-450f, -200f));
            c.spin = Random.Range(-400f, 400f);
        }
    }

    void Update()
    {
        var rt = (RectTransform)transform;
        rt.anchoredPosition += velocity * Time.deltaTime;
        rt.Rotate(0, 0, spin * Time.deltaTime);
        if (rt.anchoredPosition.y < -1200) rt.anchoredPosition += new Vector2(0, 1300); // opnieuw van boven
    }
}
