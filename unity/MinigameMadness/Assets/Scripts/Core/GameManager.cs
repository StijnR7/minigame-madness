using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Regisseur van het spel: lobby -> minigames -> tussenstand -> podium -> lobby.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Soorten minigames. Een potje is vooral ACTIE, met wat party en een denkspelletje ertussen.
    public enum Category { Actie, Party, Brein }

    // Alle minigames + hun soort. Nieuwe minigame? Zet hem hier bij!
    public static readonly List<(Type game, Category kind)> Playlist = new List<(Type, Category)>
    {
        (typeof(KartRace), Category.Actie),
        (typeof(ParkourRun), Category.Actie),
        (typeof(BlobBrawl), Category.Actie),
        (typeof(BumperArena), Category.Actie),
        (typeof(CoinRush), Category.Actie),
        (typeof(HotPotato), Category.Party),
        (typeof(QuickDraw), Category.Party),
        (typeof(BalloonPump), Category.Party),
        (typeof(TapRace), Category.Party),
        (typeof(ColorChaos), Category.Brein),
        (typeof(MemoryFlash), Category.Brein),
        (typeof(BlobVoetbal), Category.Actie),
        (typeof(TankBattle), Category.Actie),
        (typeof(KleurVloer), Category.Actie),
        (typeof(MonsterTruck), Category.Actie),
        (typeof(AlienInvasie), Category.Actie),
    };

    // Hoeveel van elke soort per potje: 3 actie + 1 party + 1 brein = 5 games (~5 minuten).
    static readonly Dictionary<Category, int> PerRound = new Dictionary<Category, int>
    {
        { Category.Actie, 3 }, { Category.Party, 1 }, { Category.Brein, 1 },
    };

    // Kies de games voor een potje, in willekeurige volgorde.
    // Testen (command line): "-games 11" = alles spelen, "-only KartRace,BlobBrawl" = alleen deze.
    // Games die alleen met een bepaald aantal spelers kunnen (de rest kan altijd)
    static readonly Dictionary<Type, int[]> OnlyFor = new Dictionary<Type, int[]>
    {
        { typeof(BlobVoetbal), new[] { 2, 4 } },   // 1v1 of 2v2
        { typeof(TankBattle), new[] { 2, 3, 4 } }, // 1v1, 1v1v1 of 2v2
    };

    public static bool CanPlay(Type game, int players) =>
        !OnlyFor.TryGetValue(game, out var counts) || counts.Contains(players);

    public static List<Type> ChooseGames(int players)
    {
        string[] args = Environment.GetCommandLineArgs();
        int only = Array.IndexOf(args, "-only");
        if (only >= 0 && only < args.Length - 1)
        {
            var names = args[only + 1].Split(',');
            return Playlist.Select(e => e.game).Where(t => names.Contains(t.Name)).ToList();
        }

        var shuffled = Playlist.Where(e => CanPlay(e.game, players)).OrderBy(_ => UnityEngine.Random.value).ToList();
        int g = Array.IndexOf(args, "-games");
        if (g >= 0 && g < args.Length - 1 && int.TryParse(args[g + 1], out int n))
            return shuffled.Take(n).Select(e => e.game).ToList();

        var chosen = new List<Type>();
        foreach (var kv in PerRound)
            chosen.AddRange(shuffled.Where(e => e.kind == kv.Key).Take(kv.Value).Select(e => e.game));
        return chosen.OrderBy(_ => UnityEngine.Random.value).ToList();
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
        Server.OnPlayerSkin += HandleSkin;
        Server.OnInput += HandleInput;
        Server.OnDisconnected += HandleDisconnect;
        ShowLobby();
    }

    public PlayerInfo GetPlayer(int id) => Players.Find(p => p.id == id);

    public static bool StartPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);

    void Update()
    {
        // F11 = wisselen tussen volledig scherm en venster
        if (Input.GetKeyDown(KeyCode.F11)) GameBootstrap.SetFullscreen(!Screen.fullScreen);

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
            Server.SetLayout(id, "skins"); // in de lobby kies je je skin
            Server.SendFeedback(id, "Je doet mee!");
        }
        else
        {
            if (current != null && current.IsRunning) Server.SetLayout(id, current.Layout, current.ButtonLabel);
            else Server.SetLayout(id, "wait");
            Server.SendFeedback(id, "Welkom terug!");
        }
    }

    // Skin gekozen of gewisseld. De server heeft al gecheckt dat niemand anders hem heeft.
    // (Na de lobby krijgen telefoons geen skin-kiezer meer, dus wisselen kan alleen in de lobby.)
    void HandleSkin(int id, int skin)
    {
        var p = GetPlayer(id);
        if (p == null) return;
        bool changed = p.skin != skin;
        p.skin = skin;
        if (changed && CurrentState == State.Lobby)
        {
            lobby?.Wiggle(id);
            Juice.Play(Sound.Tap, 1f + id * 0.15f, 0.3f);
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
        Server.SetLayoutAll("skins");
        lobby = new GameObject("Lobby").AddComponent<Lobby>();
    }

    IEnumerator PlayAll()
    {
        CurrentState = State.Playing;
        Destroy(lobby.gameObject);
        lobby = null;
        foreach (var p in Players) p.score = 0;

        // Willekeurige keuze en volgorde
        var order = ChooseGames(Players.Count(p => p.connected));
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
        Server.SetLayoutAll(current.Layout, current.ButtonLabel);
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
