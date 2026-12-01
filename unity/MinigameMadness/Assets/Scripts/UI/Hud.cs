using UnityEngine;
using UnityEngine.UI;

// Hulpfuncties om UI vanuit code te maken (zodat we geen prefabs nodig hebben).
// Alles komt op één Canvas met referentie-resolutie 1920x1080.
// Posities zijn in "1080p-pixels" vanaf het anker (bijv. midden van het scherm).
//
// STIJL = "1B Arcade-chaos" (zie art-ontwerp Stijlrichtingen): scheve panelen met een dikke
// donkerpaarse rand en een harde schaduw rechtsonder, comic-knallen, ruitjes, font Fredoka.
public static class Hud
{
    public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    public static readonly Vector2 Top = new Vector2(0.5f, 1f);
    public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

    // Palet (zelfde als art/svg/palet.json)
    public static readonly Color Ink = new Color32(30, 20, 51, 255);        // outline-kleur, nooit puur zwart
    public static readonly Color Yellow = new Color32(255, 204, 0, 255);
    public static readonly Color Red = new Color32(255, 77, 94, 255);
    public static readonly Color Green = new Color32(52, 208, 123, 255);
    public static readonly Color Blue = new Color32(61, 139, 255, 255);
    public static readonly Color Pink = new Color32(255, 122, 217, 255);
    public static readonly Color Cyan = new Color32(77, 232, 255, 255);
    public static readonly Color Orange = new Color32(255, 159, 28, 255);
    public static readonly Color Lilac = new Color32(201, 184, 240, 255);   // zachte tekst
    public static readonly Color Disabled = new Color32(74, 61, 102, 255);  // "bezet"/"vrij"
    public static readonly Color DisabledText = new Color32(138, 124, 168, 255);

    // Donkere "lucht"-kleur per speler voor banen (Tap Race, Parkour) en een iets lichtere voor gebouwen
    static readonly Color32[] sky = { new Color32(42, 27, 77, 255), new Color32(58, 24, 56, 255), new Color32(27, 31, 78, 255), new Color32(20, 54, 58, 255), new Color32(54, 40, 30, 255) };
    static readonly Color32[] skyMid = { new Color32(61, 42, 107, 255), new Color32(78, 33, 72, 255), new Color32(38, 44, 102, 255), new Color32(28, 74, 74, 255), new Color32(74, 56, 38, 255) };
    public static Color Sky(int playerId) => sky[Mathf.Clamp(playerId, 0, 4)];
    public static Color SkyMid(int playerId) => skyMid[Mathf.Clamp(playerId, 0, 4)];

    public const float SkewAngle = 10f; // graden, zoals skewX(-10deg) in het ontwerp

    static Canvas canvas;
    static Font font;

    public static Canvas Canvas
    {
        get
        {
            if (canvas == null) Create();
            return canvas;
        }
    }

    public static Font Font
    {
        get
        {
            if (font == null)
            {
                // Fredoka Bold (Resources/Fonts). Reserve: het standaardfont van Unity.
                font = Resources.Load<Font>("Fonts/Fredoka-Bold");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }
    }

    static void Create()
    {
        var go = new GameObject("HUD Canvas");
        Object.DontDestroyOnLoad(go);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        // Expand: de hele 1920x1080-indeling past altijd, ook op 16:10 (laptop) of 4:3 (beamer)
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    /// <summary>Lege schermvullende container. Destroy hem om alles erin op te ruimen.</summary>
    public static RectTransform Group(string name, Transform parent = null)
    {
        var rt = NewRect(name, parent != null ? parent : Canvas.transform);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    /// <summary>
    /// Tekst in Fredoka met een dikke donkere rand + schaduw eronder (zoals de titels in het ontwerp).
    /// outline = false voor donkere tekst op een licht paneel.
    /// </summary>
    public static Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 pos,
        Color? color = null, TextAnchor align = TextAnchor.MiddleCenter, bool outline = true)
    {
        var rt = NewRect("Text", parent);
        rt.anchorMin = rt.anchorMax = anchor;
        // pivot volgt de uitlijning, zodat links-uitgelijnde tekst bij 'pos' begint
        int i = (int)align;
        rt.pivot = new Vector2((i % 3) * 0.5f, 1f - (i / 3) * 0.5f);
        rt.sizeDelta = new Vector2(1700, size * 1.4f);
        rt.anchoredPosition = pos;

        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color ?? Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        t.raycastTarget = false;
        if (outline)
        {
            float w = Mathf.Clamp(size / 20f, 2f, 5f); // dikkere rand bij grotere tekst
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(w, -w);
            var s = rt.gameObject.AddComponent<Shadow>();
            s.effectColor = Ink;
            s.effectDistance = new Vector2(0, -w * 1.6f);
        }
        return t;
    }

    public static Image Box(Transform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Sprite sprite = null)
    {
        var rt = NewRect("Box", parent);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Schermvullend vlak, bijv. om de achtergrond donker te maken.</summary>
    public static Image Fill(Transform parent, Color color)
    {
        var img = Box(parent, color, Center, Vector2.zero, Vector2.zero);
        img.rectTransform.anchorMin = Vector2.zero;
        img.rectTransform.anchorMax = Vector2.one;
        return img;
    }

    // ================= Arcade-bouwstenen =================

    /// <summary>
    /// Arcade-paneel: scheef, dikke donkere rand, harde schaduw rechtsonder.
    /// Zet tekst/plaatjes erin met panel.transform als parent (die komen er bovenop).
    /// </summary>
    public static ArcadePanel Panel(Transform parent, Color fill, Vector2 anchor, Vector2 pos, Vector2 size,
        float rotation = 0f, float shadow = 8f, bool skew = true)
    {
        var rt = NewRect("Paneel", parent);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        rt.localRotation = Quaternion.Euler(0, 0, rotation);

        var panel = rt.gameObject.AddComponent<ArcadePanel>();
        panel.shadow = Layer(rt, Ink, new Vector2(shadow, -shadow), 10f, skew);
        panel.border = Layer(rt, Ink, Vector2.zero, 10f, skew);
        panel.fill = Layer(rt, fill, Vector2.zero, 0f, skew);
        return panel;
    }

    // Eén laag van een paneel: vult de ouder (+ 'grow' pixels groter), eventueel verschoven
    static Image Layer(RectTransform parent, Color color, Vector2 offset, float grow, bool skew)
    {
        var rt = NewRect("Laag", parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offset - Vector2.one * (grow / 2);
        rt.offsetMax = offset + Vector2.one * (grow / 2);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (skew) rt.gameObject.AddComponent<Skew>();
        return img;
    }

    /// <summary>Paneel met tekst erin, precies zo breed als de tekst (+ marge).</summary>
    public static ArcadePanel TextPanel(Transform parent, string text, int size, Color fill, Color textColor,
        Vector2 anchor, Vector2 pos, float rotation = 0f, bool outline = false, float padding = 36f)
    {
        var panel = Panel(parent, fill, anchor, pos, Vector2.one * 10, rotation);
        var label = Label(panel.transform, text, size, Center, Vector2.zero, textColor, TextAnchor.MiddleCenter, outline);
        label.gameObject.AddComponent<Skew>();
        panel.label = label;
        panel.FitToText(padding);
        return panel;
    }

    /// <summary>Comic-knal: twee gedraaide vierkanten = ster met 8 punten, die langzaam draait.</summary>
    public static RectTransform Burst(Transform parent, Vector2 anchor, Vector2 pos, float size, Color color, float spinSpeed = 20f)
    {
        var rt = NewRect("Knal", parent);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = Vector2.one * size;
        foreach (float angle in new[] { 12f, 57f })
        {
            var outer = Box(rt, Ink, Center, Vector2.zero, Vector2.one * (size + 10));
            outer.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }
        foreach (float angle in new[] { 12f, 57f })
        {
            var inner = Box(rt, color, Center, Vector2.zero, Vector2.one * size);
            inner.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }
        rt.gameObject.AddComponent<Spin>().speed = spinSpeed;
        return rt;
    }

    /// <summary>Ruitje (45 graden gedraaid vierkant) met tekst, voor nummers zoals plek of aftellen.</summary>
    public static Text Diamond(Transform parent, string text, Vector2 anchor, Vector2 pos, float size, Color color, Color? textColor = null)
    {
        var rt = NewRect("Ruit", parent);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = Vector2.one * size;
        float side = size * 0.72f; // zijde zodat de punten binnen 'size' vallen
        var shadow = Box(rt, Ink, Center, new Vector2(size * 0.06f, -size * 0.06f), Vector2.one * (side + 8));
        var border = Box(rt, Ink, Center, Vector2.zero, Vector2.one * (side + 8));
        var fill = Box(rt, color, Center, Vector2.zero, Vector2.one * side);
        foreach (var img in new[] { shadow, border, fill }) img.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        // Donkere rand alleen bij lichte tekst (donkere tekst met donkere rand wordt een vlek)
        var tc = textColor ?? Color.white;
        bool lightText = tc.r * 0.3f + tc.g * 0.59f + tc.b * 0.11f > 0.5f;
        return Label(rt, text, Mathf.RoundToInt(size * 0.42f), Center, Vector2.zero, tc, TextAnchor.MiddleCenter, lightText);
    }
}

// Een arcade-paneel (zie Hud.Panel). Onthoudt zijn lagen zodat je kleur/maat kunt aanpassen.
public class ArcadePanel : MonoBehaviour
{
    public Image shadow, border, fill;
    public Text label; // alleen bij Hud.TextPanel

    public RectTransform Rect => (RectTransform)transform;

    public void SetColor(Color c) => fill.color = c;

    public void SetText(string text, float padding = 36f)
    {
        if (label == null) return;
        label.text = text;
        FitToText(padding);
    }

    public void FitToText(float padding = 36f)
    {
        if (label == null) return;
        // preferredWidth/Height = hoe groot de tekst echt is (werkt ook met meerdere regels)
        Rect.sizeDelta = new Vector2(label.preferredWidth + padding * 2, Mathf.Max(label.preferredHeight, label.fontSize * 1.2f) + padding * 0.6f);
    }
}
