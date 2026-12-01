using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

// Lobby in arcade-stijl (ontwerp 1B):
// links de titel + QR-code + kamercode, rechts 4 spelersplekken en de START-knop.
public class Lobby : MonoBehaviour
{
    RectTransform ui;
    RawImage qr;
    ArcadePanel codeTag, statusButton, pingTag;
    Text urlText;
    readonly ArcadePanel[] slots = new ArcadePanel[4];
    readonly Text[] slotNames = new Text[4];
    readonly Image[] slotAnimals = new Image[4];
    readonly float[] happyUntil = new float[4]; // even blij kijken na skin wisselen
    string shownCode = "";
    string shownStatus = "";

    void Start()
    {
        ui = Hud.Group("Lobby UI");

        // ---- Titel: twee scheve banners die wiebelen, met een draaiende oranje knal erachter ----
        Hud.Burst(ui, Hud.Center, new Vector2(-640, 300), 300, Hud.Orange, 15f);
        var title = Hud.Group("Titel", ui);
        title.gameObject.AddComponent<Wobble>().baseAngle = -4f;
        Hud.TextPanel(title, "MINIGAME", 96, Hud.Red, Color.white, Hud.Center, new Vector2(-560, 380), 0, outline: true);
        Hud.TextPanel(title, "MADNESS!", 116, Hud.Yellow, Hud.Ink, Hud.Center, new Vector2(-470, 250));

        // ---- QR-code in een wit scheef paneel (de QR zelf blijft recht, anders kun je hem niet scannen) ----
        var qrPanel = Hud.Panel(ui, Color.white, Hud.Center, new Vector2(-560, -150), new Vector2(430, 430), 2f);
        qr = new GameObject("QR", typeof(RectTransform)).AddComponent<RawImage>();
        qr.rectTransform.SetParent(qrPanel.transform, false);
        qr.rectTransform.sizeDelta = new Vector2(390, 390);
        qr.rectTransform.localRotation = Quaternion.Euler(0, 0, -2f); // paneel staat 2 graden scheef, QR weer recht
        qr.color = new Color(1, 1, 1, 0); // onzichtbaar tot hij geladen is

        // Kamercode: donker label "KAMER ABCD"
        codeTag = Hud.TextPanel(ui, "KAMER ....", 52, Hud.Ink, Color.white, Hud.Center, new Vector2(-560, -420), -1f);
        urlText = Hud.Label(ui, "", 22, Hud.Center, new Vector2(-560, -500), Hud.Lilac, TextAnchor.MiddleCenter, false);

        // ---- Rechts: 4 spelersplekken (scheef, om en om een beetje gedraaid) ----
        for (int i = 0; i < 4; i++)
        {
            var pos = new Vector2(450, 330 - i * 165);
            slots[i] = Hud.Panel(ui, Hud.Disabled, Hud.Center, pos, new Vector2(640, 130), i % 2 == 0 ? -1.5f : 1.5f);
            slotNames[i] = Hud.Label(slots[i].transform, "", 52, new Vector2(0, 0.5f), new Vector2(170, 0), Hud.Ink, TextAnchor.MiddleLeft, false);
            slotNames[i].gameObject.AddComponent<Skew>();
            // Dier links, steekt een stukje uit het paneel en stuitert
            slotAnimals[i] = Hud.Box(slots[i].transform, Color.white, new Vector2(0, 0.5f), new Vector2(80, 14), new Vector2(150, 150));
            slotAnimals[i].preserveAspect = true;
            var bob = slotAnimals[i].gameObject.AddComponent<Bob>();
            bob.delay = i * 0.2f;
            bob.height = 12f;
        }

        // START-knop / status (groot, groen, pulserend)
        statusButton = Hud.TextPanel(ui, "", 50, Hud.Green, Hud.Ink, Hud.Center, new Vector2(450, -380), -2f);
        statusButton.gameObject.AddComponent<Pulse>().amount = 0.04f;
        pingTag = Hud.TextPanel(ui, "", 24, Hud.Ink, Hud.Lilac, new Vector2(1, 0), new Vector2(-110, 40));
    }

    void Update()
    {
        var server = PartyServer.Instance;
        var players = GameManager.Instance.Players;

        // Nieuwe kamercode? Dan QR-code (opnieuw) downloaden van de server
        string code = server.RoomCode ?? "";
        if (code != shownCode)
        {
            shownCode = code;
            codeTag.SetText(code == "" ? "KAMER ...." : "<color=#FF7AD9>KAMER</color>  " + code);
            urlText.text = code == "" ? "" : server.ControllerUrl;
            qr.color = new Color(1, 1, 1, 0);
            if (code != "") StartCoroutine(LoadQr(server.QrUrl));
        }

        // Spelersplekken bijwerken
        for (int i = 0; i < 4; i++)
        {
            var p = GameManager.Instance.GetPlayer(i + 1);
            slots[i].SetColor(p != null ? p.Color : Hud.Disabled);
            slotNames[i].text = p != null ? $"{p.name}\n<size=30>{p.SkinName.ToUpper()}</size>" : "VRIJ";
            slotNames[i].color = p != null ? Hud.Ink : Hud.DisabledText;
            var face = Time.time < happyUntil[i] ? Face.Blij : Face.Normaal;
            var sprite = p != null ? Art.SkinSprite(p, face) : null;
            slotAnimals[i].sprite = sprite;
            slotAnimals[i].enabled = sprite != null;
        }

        // Ping rechtsonder
        string ping = server.PingMs > 0 ? $"PING {Mathf.RoundToInt(server.PingMs)} ms" : "";
        if (pingTag.label.text != ping) pingTag.SetText(ping);
        pingTag.gameObject.SetActive(ping != "");

        // Status-knop: verbinden (roze), wachten op spelers (wit), of klaar om te starten (groen)
        string status; Color color;
        if (!server.IsConnected) { status = server.Status; color = Hud.Pink; }
        else if (players.Count == 0) { status = "SCAN DE QR-CODE!"; color = Color.white; }
        else { status = "SPATIE = START  >"; color = Hud.Green; }
        if (status != shownStatus)
        {
            shownStatus = status;
            statusButton.SetText(status);
            statusButton.SetColor(color);
        }
    }

    IEnumerator LoadQr(string url)
    {
        using (var req = UnityWebRequestTexture.GetTexture(url))
        {
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("QR laden mislukt: " + req.error);
                yield break;
            }
            var tex = DownloadHandlerTexture.GetContent(req);
            tex.filterMode = FilterMode.Point; // scherpe pixels, beter scanbaar
            qr.texture = tex;
            qr.color = Color.white;
        }
    }

    /// <summary>Spelerplek laten wiebelen + dier even blij (bij joinen of skin wisselen).</summary>
    public void Wiggle(int id)
    {
        if (id < 1 || id > 4 || slots[id - 1] == null) return;
        Punchable.Punch(slots[id - 1].transform, 0.15f);
        happyUntil[id - 1] = Time.time + 0.8f;
    }

    void OnDestroy()
    {
        if (ui != null) Destroy(ui.gameObject);
    }
}
