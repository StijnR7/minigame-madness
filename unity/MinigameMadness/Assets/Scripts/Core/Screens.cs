using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// De schermen tussen de minigames door: intro + aftellen, tussenstand en podium.
// Het zijn coroutines: GameManager wacht tot ze klaar zijn met 'yield return'.
public static class Screens
{
    // ---------- Intro: titel, uitleg, 3-2-1-GO ----------
    public static IEnumerator Intro(Minigame game, int number, int total)
    {
        var ui = Hud.Group("Intro");
        Hud.Fill(ui, new Color(0, 0, 0, 0.75f));
        Hud.Label(ui, $"GAME {number} / {total}", 44, Hud.Center, new Vector2(0, 280), new Color(1, 1, 1, 0.6f));
        var title = Hud.Label(ui, game.Title, 150, Hud.Center, new Vector2(0, 150), Hud.Yellow);
        Hud.Label(ui, game.Instructions, 46, Hud.Center, new Vector2(0, 10));
        Punchable.Punch(title.transform, 0.6f);
        Juice.Play(Sound.Good);
        Juice.Shake(0.2f, 0.2f);
        yield return new WaitForSeconds(3.5f);

        var count = Hud.Label(ui, "", 220, Hud.Center, new Vector2(0, -230));
        for (int i = 3; i >= 1; i--)
        {
            count.text = i.ToString();
            Punchable.Punch(count.transform, 0.5f);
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
        Hud.Fill(ui, new Color(0, 0, 0, 0.85f));
        Hud.Label(ui, isLast ? "EINDSTAND" : "TUSSENSTAND", 100, Hud.Top, new Vector2(0, -120), Hud.Yellow);

        var sorted = players.OrderByDescending(p => p.score).ToList();
        var totals = new List<(Text text, int from, int to)>();
        for (int i = 0; i < sorted.Count; i++)
        {
            var p = sorted[i];
            int gain = gained.TryGetValue(p.id, out int g) ? g : 0;
            int rank = 1 + players.Count(o => o.score > p.score);
            float y = 200 - i * 140;

            var row = Hud.Box(ui, p.Color, Hud.Center, new Vector2(0, y), new Vector2(1100, 115));
            Hud.Label(row.transform, $"{rank}.  {p.name}", 56, new Vector2(0, 0.5f), new Vector2(40, 0), Color.black, TextAnchor.MiddleLeft);
            // Dier links naast de rij: 1e blij, laatste verdrietig
            var animal = Art.PlayerImage(row.transform, p, new Vector2(0, 0.5f), new Vector2(-75, 0), 130);
            Art.SetFace(animal, rank == 1 ? Face.Blij : rank == players.Count && players.Count > 1 ? Face.Verdrietig : Face.Normaal);
            Hud.Label(row.transform, gain > 0 ? "+" + gain : "", 50, new Vector2(1, 0.5f), new Vector2(-260, 0), Color.white, TextAnchor.MiddleRight);
            var total = Hud.Label(row.transform, (p.score - gain).ToString(), 64, new Vector2(1, 0.5f), new Vector2(-40, 0), Color.black, TextAnchor.MiddleRight);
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
        var sorted = players.OrderByDescending(p => p.score).ToList();

        // Volgorde op het scherm: 2e links, 1e midden, 3e rechts, 4e helemaal rechts
        float[] xPos = { 0, -420, 420, 760 };
        float[] heights = { 420, 300, 210, 130 };

        // Van laatste naar eerste plek onthullen = spanning!
        for (int i = sorted.Count - 1; i >= 0; i--)
        {
            var p = sorted[i];
            int rank = 1 + players.Count(o => o.score > p.score);
            float h = heights[Mathf.Min(rank - 1, 3)];
            var block = Hud.Box(ui, p.Color, Hud.Bottom, new Vector2(xPos[i], h / 2 + 60), new Vector2(320, h));
            Hud.Label(block.transform, rank.ToString(), 120, Hud.Center, Vector2.zero, Color.black);
            Hud.Label(block.transform, p.name, 54, Hud.Top, new Vector2(0, 215));
            // Dier staat bovenop zijn blok
            var animal = Art.PlayerImage(block.transform, p, Hud.Top, new Vector2(0, 95), 190);
            Art.SetFace(animal, rank == 1 ? Face.Blij : rank == players.Count && players.Count > 1 ? Face.Verdrietig : Face.Normaal);
            Hud.Label(block.transform, p.score + " pt", 40, Hud.Bottom, new Vector2(0, 30), Color.black);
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
            var title = Hud.Label(ui, winner.name.ToUpper() + " WINT!", 120, Hud.Top, new Vector2(0, -130), Hud.Yellow);
            Punchable.Punch(title.transform, 0.6f);
            Confetti.Burst(ui, 120);
        }
        Hud.Label(ui, "SPATIE = nog een potje", 36, Hud.Top, new Vector2(0, -260), new Color(1, 1, 1, 0.6f));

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
        for (int i = 0; i < amount; i++)
        {
            var color = PlayerInfo.ColorFor(Random.Range(1, 5));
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
