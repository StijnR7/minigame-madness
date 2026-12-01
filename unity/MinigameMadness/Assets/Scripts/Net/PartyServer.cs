using System;
using System.Text;
using NativeWebSocket;
using UnityEngine;

// Verbinding tussen Unity en de Node.js relay server.
// Gebruik: PartyServer.Instance.OnInput += ... en PartyServer.Instance.SetLayout(...)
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
    public event Action<int, Msg> OnInput;        // id, bericht
    public event Action OnDisconnected;

    public string RoomCode { get; private set; }
    public string Status { get; private set; } = "Verbinden...";
    public bool IsConnected => ws != null && ws.State == WebSocketState.Open;

    // http(s)-versie van de server-url, voor de QR-code en de controller-link
    public string HttpUrl => serverUrl.Replace("wss://", "https://").Replace("ws://", "http://").TrimEnd('/');
    public string ControllerUrl => HttpUrl + "/controller.html?room=" + RoomCode;
    public string QrUrl => HttpUrl + "/qr.png?room=" + RoomCode;

    WebSocket ws;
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
        ws.OnOpen += () => Send(new Msg { type = "host" }); // vraag een kamer aan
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
                Status = "Kamer " + m.code;
                Debug.Log("[PartyServer] Kamer: " + m.code + "  " + ControllerUrl);
                OnRoomCreated?.Invoke(m.code);
                break;
            case "join":
                OnPlayerJoin?.Invoke(m.id, m.name);
                break;
            case "leave":
                OnPlayerLeave?.Invoke(m.id);
                break;
            case "input":
                OnInput?.Invoke(m.id, m);
                break;
        }
    }

    // --- Berichten naar telefoons ---

    public void Send(Msg m)
    {
        if (IsConnected) _ = ws.SendText(JsonUtility.ToJson(m));
    }

    /// <summary>Welke controller de telefoon toont. playerId 0 = iedereen.</summary>
    public void SetLayout(int playerId, string layout) => Send(new Msg { type = "layout", to = playerId, layout = layout });
    public void SetLayoutAll(string layout) => SetLayout(All, layout);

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
