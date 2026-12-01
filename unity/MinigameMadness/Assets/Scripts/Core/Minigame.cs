using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Basisklasse voor elke minigame.
//
// Nieuwe minigame maken:
//   1. Maak een klasse die erft van Minigame (zie TapRace.cs als voorbeeld).
//   2. Vul Title, Instructions, Layout en eventueel Duration in.
//   3. Setup(): bouw je speelveld (wordt getoond tijdens het aftellen).
//   4. OnInput(): reageer op de telefoons.
//   5. ScoreFor(): hoe goed deed een speler het? (hoger = beter). Punten worden automatisch verdeeld.
//   6. Roep EndGame() aan als het spel eerder klaar is (anders stopt het als de tijd op is).
//   7. Zet je klasse in de playlist in GameManager.cs.
//
// Zet alles wat je spawnt onder 'transform' (parent) en alle UI onder 'ui',
// dan wordt het automatisch opgeruimd als de minigame klaar is.
public abstract class Minigame : MonoBehaviour
{
    public abstract string Title { get; }
    public abstract string Instructions { get; }
    public abstract string Layout { get; } // controller-layout: "button", "joystick", "joystick2", "buttons4", "gyro"
    // Tekst op de knop(pen) van de telefoon, bijv. "SPRING". Bij "joystick2": "SPRING|SLA" (knop A|knop B).
    public virtual string ButtonLabel => "";
    public virtual float Duration => 30f;  // seconden
    protected virtual bool ShowTimer => true;
    protected virtual bool ShowTitleTag => true; // rood naam-label linksboven

    // Punten per plek: 1e, 2e, 3e, 4e
    public static readonly int[] RankPoints = { 100, 60, 30, 10 };

    public bool IsRunning { get; private set; }
    public bool IsFinished { get; private set; }
    public Dictionary<int, int> Points { get; } = new Dictionary<int, int>(); // id -> verdiende punten

    protected List<PlayerInfo> Players;
    protected float TimeLeft;
    protected float Elapsed => Duration - TimeLeft;
    protected RectTransform ui;
    protected PartyServer Server => PartyServer.Instance;

    Text timerText;
    readonly Dictionary<int, Component> avatars = new Dictionary<int, Component>();

    /// <summary>
    /// Meld het dier van een speler aan (SpriteRenderer of Image van Art.SpawnPlayer/SpawnRider).
    /// Aan het eind kijkt de winnaar dan blij en de laatste verdrietig.
    /// </summary>
    protected void Avatar(PlayerInfo p, Component animal) => avatars[p.id] = animal;

    // --- Wordt aangeroepen door GameManager ---

    public void Prepare(List<PlayerInfo> players)
    {
        Players = players;
        ui = Hud.Group(Title + " UI");
        TimeLeft = Duration;
        Setup();
        // Naam van de game als rood label linksboven (zoals in alle ontwerpen)
        if (ShowTitleTag)
        {
            var tag = Hud.TextPanel(ui, Title, 44, Hud.Red, Color.white, new Vector2(0, 1), Vector2.zero, -2f, true, 22f);
            tag.Rect.anchoredPosition = new Vector2(48 + tag.Rect.sizeDelta.x / 2, -72);
        }
    }

    public void Begin()
    {
        if (ShowTimer) // tijd in een donker scheef labeltje bovenaan
            timerText = Hud.Diamond(ui, Mathf.CeilToInt(Duration).ToString(), new Vector2(1, 1), new Vector2(-110, -100), 130, Color.white, Hud.Ink);
        IsRunning = true;
        StartGame();
    }

    public void HandleInput(PlayerInfo p, Msg m)
    {
        if (IsRunning && Players.Contains(p)) OnInput(p, m);
    }

    // --- Dit vullen subklassen in ---

    protected abstract void Setup();
    protected virtual void StartGame() { }
    protected virtual void OnInput(PlayerInfo p, Msg m) { }
    protected virtual void GameUpdate() { }
    protected virtual void OnTimeUp() => EndGame();
    protected abstract float ScoreFor(PlayerInfo p); // hoger = beter

    void Update()
    {
        if (!IsRunning) return;
        TimeLeft -= Time.deltaTime;
        if (timerText != null)
        {
            int sec = Mathf.CeilToInt(Mathf.Max(TimeLeft, 0));
            if (timerText.text != sec.ToString())
            {
                timerText.text = sec.ToString();
                if (sec <= 5) { timerText.color = Hud.Red; Punchable.Punch(timerText.transform.parent, 0.3f); Juice.Play(Sound.Count, 1.5f, 0.3f); }
            }
        }
        GameUpdate();
        if (TimeLeft <= 0 && IsRunning) OnTimeUp();
    }

    protected void EndGame()
    {
        if (!IsRunning) return;
        IsRunning = false;
        CalculatePoints();
        // Winnaar blij, laatste verdrietig
        if (Points.Count > 0)
        {
            int best = Points.Values.Max(), worst = Points.Values.Min();
            foreach (var kv in avatars)
            {
                int pts = Points.TryGetValue(kv.Key, out int v) ? v : 0;
                Art.SetFace(kv.Value, pts == best ? Face.Blij : pts == worst && Players.Count > 1 ? Face.Verdrietig : Face.Normaal);
            }
        }
        Popup.AtScreen("KLAAR!", Vector2.zero, Hud.Yellow, 160);
        Juice.Shake(0.3f, 0.3f);
        Juice.Play(Sound.Win);
        IsFinished = true;
    }

    // Sorteer op ScoreFor en geef RankPoints. Gelijke score = gelijke plek.
    void CalculatePoints()
    {
        var scores = Players.ToDictionary(p => p.id, ScoreFor);
        foreach (var p in Players)
        {
            int rank = scores.Values.Count(s => s > scores[p.id]); // aantal spelers dat beter is
            Points[p.id] = RankPoints[Mathf.Min(rank, RankPoints.Length - 1)];
        }
    }

    // --- Handige helpers voor subklassen ---

    /// <summary>Y-positie voor baan/rij i bij n spelers (verdeeld over het scherm).</summary>
    protected static float LaneY(int i, int n, float spacing = 2f) => ((n - 1) / 2f - i) * spacing;

    /// <summary>Naam-label in de spelerkleur op een plek in de wereld (bijv. onder een dier).</summary>
    protected ArcadePanel NameTag(PlayerInfo p, Vector2 world, int size = 30, float rotation = -2f)
    {
        var tag = Hud.TextPanel(ui, p.name, size, p.Color, Hud.Ink, Vector2.zero, Vector2.zero, rotation, false, 16f);
        tag.Rect.position = Camera.main.WorldToScreenPoint(world);
        return tag;
    }

    /// <summary>Positie uit een ontwerp (1920x1080 pixels, y omlaag) naar wereld-units (midden = 0,0, y omhoog).</summary>
    protected static Vector2 DesignPx(float x, float y) => new Vector2((x - 960f) / 100f, (540f - y) / 100f);

    /// <summary>
    /// Teams voor team-games: met 4 spelers 2v2 (eerste twee = team 0), met 2 spelers 1v1.
    /// Met 3 spelers (alleen als 'freeForAll3') speelt iedereen voor zichzelf.
    /// </summary>
    protected int TeamOf(PlayerInfo p, bool freeForAll3 = false)
    {
        int i = Players.IndexOf(p), n = Players.Count;
        if (n == 3 && freeForAll3) return i;
        return i < (n + 1) / 2 ? 0 : 1;
    }

    /// <summary>Tekst zoals "Anna + Bram  VS  Cem + Dewi" voor de uitleg.</summary>
    protected string TeamsText(bool freeForAll3 = false)
    {
        if (Players == null || Players.Count == 0) return "";
        var groups = Players.GroupBy(p => TeamOf(p, freeForAll3)).Select(g => string.Join(" + ", g.Select(p => p.name.ToUpper())));
        return string.Join("  VS  ", groups);
    }

    protected virtual void OnDestroy()
    {
        if (ui != null) Destroy(ui.gameObject);
    }
}
