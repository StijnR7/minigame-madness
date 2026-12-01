using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

// Lobby: QR-code + kamercode links, 4 spelersplekken rechts.
public class Lobby : MonoBehaviour
{
    RectTransform ui;
    RawImage qr;
    Text codeText, urlText, statusText, pingText;
    readonly Image[] slotBoxes = new Image[4];
    readonly Text[] slotNames = new Text[4];
    readonly Image[] slotAnimals = new Image[4];
    readonly float[] happyUntil = new float[4]; // even blij kijken na skin wisselen
    string shownCode = "";

    void Start()
    {
        ui = Hud.Group("Lobby UI");
        var title = Hud.Label(ui, "MINIGAME MADNESS", 110, Hud.Top, new Vector2(0, -110), Hud.Yellow);
        Punchable.Punch(title.transform, 0.3f);

        // Links: QR-code met kamercode eronder
        Hud.Box(ui, Color.white, Hud.Center, new Vector2(-450, 30), new Vector2(480, 480));
        qr = new GameObject("QR", typeof(RectTransform)).AddComponent<RawImage>();
        qr.rectTransform.SetParent(ui, false);
        qr.rectTransform.sizeDelta = new Vector2(460, 460);
        qr.rectTransform.anchoredPosition = new Vector2(-450, 30);
        qr.color = new Color(1, 1, 1, 0); // onzichtbaar tot hij geladen is
        codeText = Hud.Label(ui, "....", 90, Hud.Center, new Vector2(-450, -290));
        urlText = Hud.Label(ui, "", 26, Hud.Center, new Vector2(-450, -360), new Color(1, 1, 1, 0.6f));

        // Rechts: 4 spelersplekken
        for (int i = 0; i < 4; i++)
        {
            var pos = new Vector2(400, 240 - i * 150);
            slotBoxes[i] = Hud.Box(ui, Color.gray, Hud.Center, pos, new Vector2(620, 120));
            slotNames[i] = Hud.Label(slotBoxes[i].transform, "", 54, Hud.Center, new Vector2(50, 0));
            // Dier van de speler links in het vakje (steekt er een beetje bovenuit)
            slotAnimals[i] = Hud.Box(slotBoxes[i].transform, Color.white, new Vector2(0, 0.5f), new Vector2(75, 8), new Vector2(140, 140));
            slotAnimals[i].preserveAspect = true;
        }

        statusText = Hud.Label(ui, "", 44, Hud.Bottom, new Vector2(0, 80));
        pingText = Hud.Label(ui, "", 26, new Vector2(1, 0), new Vector2(-30, 30), new Color(1, 1, 1, 0.5f), TextAnchor.LowerRight);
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
            codeText.text = code == "" ? "...." : "KAMER: " + code;
            urlText.text = code == "" ? "" : server.ControllerUrl;
            qr.color = new Color(1, 1, 1, 0);
            if (code != "") StartCoroutine(LoadQr(server.QrUrl));
        }

        // Spelersplekken bijwerken
        for (int i = 0; i < 4; i++)
        {
            var p = GameManager.Instance.GetPlayer(i + 1);
            slotBoxes[i].color = p != null ? p.Color : new Color(1, 1, 1, 0.08f);
            slotNames[i].text = p != null ? $"{p.name}\n<size=32>{p.SkinName}</size>" : "vrij"; // skinnaam kleiner eronder
            slotNames[i].color = p != null ? Color.black : new Color(1, 1, 1, 0.3f);
            var face = Time.time < happyUntil[i] ? Face.Blij : Face.Normaal;
            var sprite = p != null ? Art.SkinSprite(p, face) : null;
            slotAnimals[i].sprite = sprite;
            slotAnimals[i].enabled = sprite != null;
        }

        // Vertraging naar de server (heen en terug). Telefoons tonen hun eigen ping rechtsboven.
        pingText.text = server.PingMs > 0 ? $"server-ping: {Mathf.RoundToInt(server.PingMs)} ms" : "";

        if (!server.IsConnected) statusText.text = server.Status;
        else if (players.Count == 0) statusText.text = "Scan de QR-code met je telefoon om mee te doen!";
        else statusText.text = "Druk op SPATIE om te starten!";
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

    /// <summary>Spelerblokje laten wiebelen (als iemand in de lobby tikt).</summary>
    public void Wiggle(int id)
    {
        if (id < 1 || id > 4 || slotBoxes[id - 1] == null) return;
        Punchable.Punch(slotBoxes[id - 1].transform, 0.15f);
        happyUntil[id - 1] = Time.time + 0.8f;
    }

    void OnDestroy()
    {
        if (ui != null) Destroy(ui.gameObject);
    }
}
