using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Regisseur van het spel: lobby -> minigames -> tussenstand -> podium -> lobby.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Alle minigames. Per potje worden er GamesPerRound willekeurig uit gekozen.
    // Nieuwe minigame? Zet hem hier bij!
    public static readonly List<Type> Playlist = new List<Type>
    {
        typeof(TapRace),
        typeof(QuickDraw),
        typeof(BumperArena),
        typeof(HotPotato),
        typeof(ColorChaos),
        typeof(MemoryFlash),
        typeof(CoinRush),
        typeof(BalloonPump),
    };

    // Hoeveel minigames per potje (5 x ~45 sec = lekker kort potje).
    // Testen: start met "-games 8" om alles te spelen.
    public static int GamesPerRound
    {
        get
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-games");
            if (i >= 0 && i < args.Length - 1 && int.TryParse(args[i + 1], out int n)) return n;
            return 5;
        }
    }

    public enum State { Lobby, Playing, Podium }
    public State CurrentState { get; private set; } = State.Lobby;

    public readonly List<PlayerInfo> Players = new List<PlayerInfo>();

    Lobby lobby;
    Minigame current;
    PartyServer Server => PartyServer.Instance;

    void Awake() => Instance = this;

    void Start()
    {
        Server.OnPlayerJoin += HandleJoin;
        Server.OnPlayerLeave += HandleLeave;
        Server.OnInput += HandleInput;
        Server.OnDisconnected += HandleDisconnect;
        ShowLobby();
    }

    public PlayerInfo GetPlayer(int id) => Players.Find(p => p.id == id);

    public static bool StartPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);

    void Update()
    {
        if (CurrentState == State.Lobby && StartPressed() && Players.Count > 0)
            StartGame();
    }

    public void StartGame()
    {
        if (CurrentState == State.Lobby) StartCoroutine(PlayAll());
    }

    // ---------- Spelers ----------

    void HandleJoin(int id, string name)
    {
        var p = GetPlayer(id);
        if (p != null)
        {
            // Zelfde plek weer bezet (bijv. telefoon ververst): score blijft behouden
            p.name = name;
            p.connected = true;
        }
        else
        {
            p = new PlayerInfo(id, name);
            Players.Add(p);
            Players.Sort((a, b) => a.id.CompareTo(b.id));
        }

        Juice.Play(Sound.Join);
        if (CurrentState == State.Lobby)
        {
            Server.SetLayout(id, "button"); // in de lobby kun je alvast tikken (je blokje wiebelt)
            Server.SendFeedback(id, "Je doet mee!");
        }
        else
        {
            Server.SetLayout(id, current != null && current.IsRunning ? current.Layout : "wait");
            Server.SendFeedback(id, "Welkom terug!");
        }
    }

    void HandleLeave(int id)
    {
        var p = GetPlayer(id);
        if (p == null) return;
        if (CurrentState == State.Lobby) Players.Remove(p);
        else p.connected = false; // tijdens het spel: plek bewaren zodat je terug kunt komen
    }

    void HandleDisconnect()
    {
        // Server weg = kamer weg. Spelers moeten opnieuw scannen.
        if (CurrentState == State.Lobby) Players.Clear();
        else foreach (var p in Players) p.connected = false;
    }

    void HandleInput(int id, Msg m)
    {
        var p = GetPlayer(id);
        if (p == null) return;

        if (CurrentState == State.Lobby && m.action == "tap")
        {
            lobby?.Wiggle(id);
            Juice.Play(Sound.Tap, 1f + id * 0.15f, 0.3f);
        }
        else if (current != null)
        {
            current.HandleInput(p, m);
        }
    }

    // ---------- Spelverloop ----------

    void ShowLobby()
    {
        CurrentState = State.Lobby;
        Players.RemoveAll(p => !p.connected);
        foreach (var p in Players) p.score = 0;
        Server.SetLayoutAll("button");
        lobby = new GameObject("Lobby").AddComponent<Lobby>();
    }

    IEnumerator PlayAll()
    {
        CurrentState = State.Playing;
        Destroy(lobby.gameObject);
        lobby = null;
        foreach (var p in Players) p.score = 0;

        // Willekeurige keuze en volgorde
        var order = Playlist.OrderBy(_ => UnityEngine.Random.value).Take(GamesPerRound).ToList();
        for (int i = 0; i < order.Count; i++)
            yield return PlayMinigame(order[i], i + 1, order.Count);

        CurrentState = State.Podium;
        Server.SetLayoutAll("wait");
        yield return Screens.Podium(Players);
        ShowLobby();
    }

    IEnumerator PlayMinigame(Type type, int number, int total)
    {
        var go = new GameObject(type.Name);
        current = (Minigame)go.AddComponent(type);
        current.Prepare(Players.Where(p => p.connected).ToList());

        // Telefoons tonen alvast de juiste controller tijdens de uitleg
        Server.SetLayoutAll(current.Layout);
        Server.SendFeedback(PartyServer.All, current.Title);
        yield return Screens.Intro(current, number, total);

        current.Begin();
        yield return new WaitUntil(() => current.IsFinished);
        Server.SetLayoutAll("wait");
        yield return new WaitForSeconds(1.5f);

        // Punten optellen
        foreach (var kv in current.Points)
        {
            var p = GetPlayer(kv.Key);
            if (p != null) p.score += kv.Value;
        }
        var gained = new Dictionary<int, int>(current.Points);
        Destroy(go);
        current = null;

        yield return Screens.Scores(Players, gained, number == total);
    }
}
