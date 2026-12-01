using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// KLEUR CHAOS: er staat een kleur-WOORD in een andere kleur. Druk op de kleur van de LETTERS!
// (Je hersens willen het woord lezen; dat maakt het lastig.)
// Snelste goede antwoord: +3, tweede +2, rest +1. Fout = -1.
public class ColorChaos : Minigame
{
    public override string Title => "KLEUR CHAOS";
    public override string Instructions => "Druk op de KLEUR van de letters,\nniet op wat er staat!";
    public override string Layout => "buttons4";
    public override float Duration => 35f;

    // Index = waarde van de knop op de telefoon (0 rood, 1 blauw, 2 groen, 3 geel)
    static readonly string[] words = { "ROOD", "BLAUW", "GROEN", "GEEL" };
    static Color ButtonColor(int i) => PlayerInfo.ColorFor(i + 1); // zelfde kleuren als de knoppen

    readonly Dictionary<int, int> score = new Dictionary<int, int>();
    readonly Dictionary<int, Text> scoreTexts = new Dictionary<int, Text>();
    readonly Dictionary<int, Transform> tiles = new Dictionary<int, Transform>();
    readonly HashSet<int> answered = new HashSet<int>();
    readonly Dictionary<int, Image> animals = new Dictionary<int, Image>();
    Text word;
    Image barFill;
    int inkColor = -1; // -1 = er staat niks (tussen rondes)
    int correctCount;

    protected override void Setup()
    {
        // Instructie-balk, crème kaart met het woord, tijdbalk eronder en de 4 kleuren als legenda (ontwerp)
        Hud.TextPanel(ui, "Druk op de <color=#FFCC00>KLEUR</color> van de letters!", 34, Hud.Ink, Color.white, Hud.Top, new Vector2(0, -195));
        var card = Hud.Panel(ui, new Color32(255, 246, 224, 255), Hud.Center, new Vector2(0, 70), new Vector2(1000, 380), -2f, 16f, false);
        word = Hud.Label(card.transform, "", 220, Hud.Center, Vector2.zero);
        var bar = Hud.Box(card.transform, Hud.Ink, Hud.Bottom, new Vector2(0, -40), new Vector2(1016, 26));
        barFill = Hud.Box(bar.transform, Hud.Yellow, new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(1008, 18));
        barFill.rectTransform.pivot = new Vector2(0, 0.5f);
        for (int c = 0; c < 4; c++)
        {
            var sq = Hud.Panel(ui, ButtonColor(c), Hud.Center, new Vector2(-123 + c * 82, -235), new Vector2(64, 64), 0, 6f, false);
            sq.border.rectTransform.offsetMin = Vector2.one * -5; sq.border.rectTransform.offsetMax = Vector2.one * 5;
        }
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            score[p.id] = 0;
            float x = (i - (Players.Count - 1) / 2f) * 420f;
            var tile = Hud.Panel(ui, p.Color, Hud.Bottom, new Vector2(x, 170), new Vector2(370, 170), i % 2 == 0 ? -2f : 2f);
            Hud.Label(tile.transform, p.name, 44, Hud.Center, new Vector2(60, 40), Hud.Ink, TextAnchor.MiddleCenter, false).gameObject.AddComponent<Skew>();
            scoreTexts[p.id] = Hud.Label(tile.transform, "0", 72, Hud.Center, new Vector2(60, -25), Color.white);
            animals[p.id] = Art.PlayerImage(tile.transform, p, new Vector2(0, 0.5f), new Vector2(85, 15), 160);
            Avatar(p, animals[p.id]);
            tiles[p.id] = tile.transform;
        }
    }

    protected override void StartGame() => StartCoroutine(Rounds());

    IEnumerator Rounds()
    {
        while (IsRunning)
        {
            // Nieuw woord, en de inktkleur is (bijna altijd) NIET de kleur van het woord
            int wordIndex = Random.Range(0, 4);
            inkColor = Random.value < 0.2f ? wordIndex : (wordIndex + Random.Range(1, 4)) % 4;
            word.text = words[wordIndex];
            word.color = ButtonColor(inkColor);
            Punchable.Punch(word.transform, 0.4f);
            Juice.Play(Sound.Count, 1.2f, 0.3f);
            answered.Clear();
            correctCount = 0;

            float until = Time.time + 2.5f;
            while (IsRunning && Time.time < until && answered.Count < Players.Count)
            {
                barFill.rectTransform.sizeDelta = new Vector2(1008f * (until - Time.time) / 2.5f, 18); // tijdbalk loopt leeg
                yield return null;
            }

            inkColor = -1;
            word.text = "";
            yield return new WaitForSeconds(0.5f);
        }
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (m.action != "choice" || inkColor < 0 || answered.Contains(p.id)) return;
        answered.Add(p.id);

        if (m.value == inkColor)
        {
            int points = Mathf.Max(1, 3 - correctCount);
            correctCount++;
            score[p.id] += points;
            Art.FlashFace(animals[p.id], Face.Blij, 0.6f);
            Popup.AtScreen("+" + points, PopupPos(p), Hud.Yellow, 70);
            Juice.Play(Sound.Good, 1f + correctCount * 0.1f, 0.35f);
            Server.Vibrate(p.id, 40);
        }
        else
        {
            score[p.id] -= 1;
            Art.FlashFace(animals[p.id], Face.Geschrokken, 0.6f);
            Popup.AtScreen("FOUT", PopupPos(p), new Color(1f, 0.3f, 0.3f), 60);
            Juice.Play(Sound.Bad, 1f, 0.3f);
            Juice.Shake(0.1f, 0.1f);
            Server.Vibrate(p.id, 300);
            Server.SendFeedback(p.id, "Fout! -1");
        }
        scoreTexts[p.id].text = score[p.id].ToString();
        Punchable.Punch(tiles[p.id], 0.15f);
    }

    // Positie (vanaf het midden van het scherm) net boven de tegel van een speler
    Vector2 PopupPos(PlayerInfo p) => new Vector2(((RectTransform)tiles[p.id]).anchoredPosition.x, -200);

    protected override float ScoreFor(PlayerInfo p) => score[p.id];
}
