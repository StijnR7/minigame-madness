using UnityEngine;
using UnityEngine.UI;

// Hulpfuncties om UI vanuit code te maken (zodat we geen prefabs nodig hebben).
// Alles komt op één Canvas met referentie-resolutie 1920x1080.
// Posities zijn in "1080p-pixels" vanaf het anker (bijv. midden van het scherm).
public static class Hud
{
    public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    public static readonly Vector2 Top = new Vector2(0.5f, 1f);
    public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
    public static readonly Color Yellow = new Color32(255, 204, 0, 255);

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
        scaler.matchWidthOrHeight = 0.5f;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    /// <summary>Lege schermvullende container. Destroy hem om alles erin op te ruimen.</summary>
    public static RectTransform Group(string name, Transform parent = null)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent != null ? parent : Canvas.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 pos,
        Color? color = null, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var rt = new GameObject("Text", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        // pivot volgt de uitlijning, zodat links-uitgelijnde tekst bij 'pos' begint
        int i = (int)align;
        rt.pivot = new Vector2((i % 3) * 0.5f, 1f - (i / 3) * 0.5f);
        rt.sizeDelta = new Vector2(1700, size * 1.4f);
        rt.anchoredPosition = pos;

        var t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = align;
        t.color = color ?? Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, 0.8f);
        outline.effectDistance = new Vector2(3, -3);
        return t;
    }

    public static Image Box(Transform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size, Sprite sprite = null)
    {
        var rt = new GameObject("Box", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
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
}
