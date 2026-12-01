using System;
using System.Text;
using NativeWebSocket;
using UnityEngine;

// Verbinding tussen Unity en de Node.js relay server.
// Gebruik: PartyServer.Instance.OnInput += ... en PartyServer.Instance.SetLayout(...)
// DefaultExecutionOrder(-100): berichten worden vóór alle game-scripts verwerkt,
// zodat een tik nog in hetzelfde frame meetelt (scheelt tot 1 frame vertraging).
[DefaultExecutionOrder(-100)]
public class PartyServer : MonoBehaviour
{
    public static PartyServer Instance { get; private set; }

    public const int All = 0; // 'to = 0' betekent: naar alle spelers

    [Tooltip("Leeg laten = Config.ServerUrl gebruiken")]
    public string serverUrl = "";

    // --- Events waar andere scripts op kunnen 'abonneren' ---
    public event Action<string> OnRoomCreated;    // kamercode
    public event Action<int, string> OnPlayerJoin; // id, naam
    public event Action<int> OnPlayerLeave;       // id
    public event Action<int, int> OnPlayerSkin;   // id, skin (bij joinen én bij wisselen)
    public event Action<int, Msg> OnInput;        // id, bericht
    public event Action OnDisconnected;

    public string RoomCode { get; private set; }
    public string Status { get; private set; } = "Verbinden...";
    public bool IsConnected => ws != null && ws.State == WebSocketState.Open;

    /// <summary>Heen-en-terug tijd Unity &lt;-&gt; server in ms (0 = nog niet gemeten).</summary>
    public float PingMs { get; private set; }
    float nextPing;

    // http(s)-versie van de server-url, voor de QR-code en de controller-link
    public string HttpUrl => serverUrl.Replace("wss://", "https://").Replace("ws://", "http://").TrimEnd('/');
    public string ControllerUrl => HttpUrl + "/controller.html?room=" + RoomCode;
    public string QrUrl => HttpUrl + "/qr.png?room=" + RoomCode;

    WebSocket ws;
    string lastRoomCode; // onthouden voor als we opnieuw moeten verbinden
    bool quitting;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (string.IsNullOrEmpty(serverUrl)) serverUrl = Config.ServerUrl;
    }

    void Start() => Connect();

    async void Connect()
    {
        // Gratis Render-server slaapt na 15 min; wakker worden duurt soms ~1 minuut
        Status = "Verbinden met server... (kan tot 1 minuut duren)";
        ws = new WebSocket(serverUrl);
        // Vraag een kamer aan. Hadden we al een kamer (verbinding was even weg, of de server is herstart)?
        // Dan vragen we dezelfde code terug, zodat de telefoons vanzelf weer in de goede kamer komen.
        ws.OnOpen += () => Send(new Msg { type = "host", code = lastRoomCode ?? "" });
        ws.OnMessage += bytes => Handle(Encoding.UTF8.GetString(bytes));
        ws.OnError += err => Debug.LogWarning("[PartyServer] Fout: " + err);
        ws.OnClose += code =>
        {
            RoomCode = null;
            if (quitting) return;
            Status = "Geen verbinding met server, opnieuw proberen... (check internet)";
            OnDisconnected?.Invoke();
            // Na 3 sec opnieuw proberen (gratis Render-server kan ~30 sec nodig hebben om wakker te worden)
            CancelInvoke(nameof(Connect));
            Invoke(nameof(Connect), 3f);
        };
        await ws.Connect(); // deze await duurt zolang de verbinding open is
    }

    void Update()
    {
        // NativeWebSocket verzamelt berichten; hier verwerken we ze op de main thread
#if !UNITY_WEBGL || UNITY_EDITOR
        ws?.DispatchMessageQueue();
#endif
        // Elke 3 sec ping meten (wordt in de lobby getoond)
        if (IsConnected && Time.unscaledTime > nextPing)
        {
            nextPing = Time.unscaledTime + 3f;
            Send(new Msg { type = "ping", x = Time.realtimeSinceStartup * 1000f });
        }
    }

    void Handle(string json)
    {
        Msg m;
        try { m = JsonUtility.FromJson<Msg>(json); }
        catch { return; }

        switch (m.type)
        {
            case "room":
                RoomCode = m.code;
                lastRoomCode = m.code;
                Status = "Kamer " + m.code;
                Debug.Log("[PartyServer] Kamer: " + m.code + "  " + ControllerUrl);
                OnRoomCreated?.Invoke(m.code);
                break;
            case "join":
                OnPlayerJoin?.Invoke(m.id, m.name);
                OnPlayerSkin?.Invoke(m.id, m.skin);
                break;
            case "skin":
                OnPlayerSkin?.Invoke(m.id, m.skin);
                break;
            case "leave":
                OnPlayerLeave?.Invoke(m.id);
                break;
            case "input":
                OnInput?.Invoke(m.id, m);
                break;
            case "pong":
                float ms = Time.realtimeSinceStartup * 1000f - m.x;
                PingMs = PingMs == 0 ? ms : PingMs * 0.7f + ms * 0.3f; // rustig gemiddelde
                break;
        }
    }

    // --- Berichten naar telefoons ---

    public void Send(Msg m)
    {
        if (IsConnected) _ = ws.SendText(JsonUtility.ToJson(m));
    }

    /// <summary>Welke controller de telefoon toont. playerId 0 = iedereen.</summary>
    /// <param name="label">Tekst op de knop(pen), bijv. "SPRING". Bij "joystick2": "SPRING|SLA". Leeg = standaard.</param>
    public void SetLayout(int playerId, string layout, string label = "") => Send(new Msg { type = "layout", to = playerId, layout = layout, text = label });
    public void SetLayoutAll(string layout, string label = "") => SetLayout(All, layout, label);

    public void Vibrate(int playerId, int ms = 100) => Send(new Msg { type = "vibrate", to = playerId, ms = ms });

    /// <summary>Korte popup-tekst op de telefoon, bijv. "+150!"</summary>
    public void SendFeedback(int playerId, string text) => Send(new Msg { type = "feedback", to = playerId, text = text });

    void OnApplicationQuit()
    {
        quitting = true;
        Send(new Msg { type = "leave" }); // server ruimt de kamer meteen op (anders pas ~10 sec later)
        if (ws != null) _ = ws.Close();
    }
}
