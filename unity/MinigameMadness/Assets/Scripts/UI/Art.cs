using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Gezicht van een dier (elke skin heeft deze 4 plaatjes)
public enum Face { Normaal, Blij, Geschrokken, Verdrietig }

// Alles wat met plaatjes te maken heeft.
// - Echte art (van Andy) staat als PNG in Assets/Resources/Art (gemaakt door art/tools/export-png.js).
//   Elk art-plaatje is precies 1 unit breed (zie Editor/ArtImporter.cs), dus localScale = breedte.
// - Vierkantjes/rondjes (Square/Circle) blijven bestaan voor simpele dingen en als reserve
//   als een plaatje ontbreekt.
public static class Art
{
    // ---------- Vormpjes (in code gemaakt) ----------
    static Sprite square, circle;

    public static Sprite Square
    {
        get { if (square == null) square = MakeShape(false); return square; }
    }

    public static Sprite Circle
    {
        get { if (circle == null) circle = MakeShape(true); return circle; }
    }

    // Maakt een wit plaatje van 64x64 pixels = 1x1 unit in de wereld
    static Sprite MakeShape(bool round)
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float alpha = 1f;
                if (round)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    alpha = Mathf.Clamp01(r - d); // zachte rand
                }
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>Maak een sprite in de wereld. size = schaal (bij vormpjes én art-plaatjes = breedte x hoogte-schaal).</summary>
    public static SpriteRenderer Spawn(string name, Sprite sprite, Color color, Vector2 pos, Vector2 size,
        Transform parent = null, int order = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    // ---------- Echte art ----------
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static readonly string[] colorNames = { "rood", "rood", "blauw", "groen", "geel" }; // index = speler-id

    /// <summary>Plaatje uit Resources/Art laden (bijv. "arena"). null als het niet bestaat.</summary>
    public static Sprite Load(string name)
    {
        if (!cache.TryGetValue(name, out var s))
        {
            s = Resources.Load<Sprite>("Art/" + name);
            if (s == null) Debug.LogWarning("[Art] Plaatje niet gevonden: " + name);
            cache[name] = s;
        }
        return s;
    }

    public static string ColorName(int playerId) => colorNames[Mathf.Clamp(playerId, 0, 4)];

    /// <summary>Het dier van een speler, in zijn kleur, met een gezicht.</summary>
    public static Sprite SkinSprite(PlayerInfo p, Face face) =>
        Load($"skin_{p.SkinName.ToLower()}_{ColorName(p.id)}_{face.ToString().ToLower()}");

    /// <summary>Art-plaatje in de wereld, 'width' units breed. Ontbreekt het? Dan een vierkantje in 'fallback'-kleur.</summary>
    public static SpriteRenderer SpawnArt(string name, Vector2 pos, float width, Transform parent = null, int order = 0, Color? fallback = null)
    {
        var sprite = Load(name);
        if (sprite == null) return Spawn(name, Square, fallback ?? Color.magenta, pos, Vector2.one * width, parent, order);
        return Spawn(name, sprite, Color.white, pos, Vector2.one * width, parent, order);
    }

    /// <summary>
    /// Het dier van een speler in de wereld (size = breedte). Het gezicht kun je later
    /// veranderen met SetFace/FlashFace. Ontbreekt de art? Dan een rondje in de spelerkleur.
    /// </summary>
    public static SpriteRenderer SpawnPlayer(PlayerInfo p, Vector2 pos, float size, Transform parent = null, int order = 0)
    {
        var sprite = SkinSprite(p, Face.Normaal);
        var sr = Spawn(p.name, sprite != null ? sprite : Circle, sprite != null ? Color.white : p.Color, pos, Vector2.one * size, parent, order);
        if (sprite != null) sr.gameObject.AddComponent<Expression>().Init(p, sr, null);
        return sr;
    }

    /// <summary>
    /// Dier in een voertuig ("kart" of "bumper"). Geeft de root terug (zet daar physics op)
    /// en het dier (voor gezichten). Plaatjes zitten in het kind "Beeld", dat je kunt spiegelen.
    /// </summary>
    public static (Transform root, SpriteRenderer animal) SpawnRider(PlayerInfo p, string vehicle, Vector2 pos, float width, Transform parent, int order)
    {
        var root = new GameObject(p.name).transform;
        root.SetParent(parent, false);
        root.localPosition = pos;
        var visual = new GameObject("Beeld").transform;
        visual.SetParent(root, false);

        SpriteRenderer animal;
        if (vehicle == "kart")
        {
            // Dier zit achter de kart: alleen hoofd en schouders steken erboven uit
            SpawnArt("kart_" + ColorName(p.id), Vector2.zero, width, visual, order, p.Color);
            animal = SpawnPlayer(p, new Vector2(-0.08f * width, 0.28f * width), 0.62f * width, visual, order - 1);
        }
        else
        {
            // Bumper = ring; het dier zit er bovenop in het midden
            SpawnArt("bumper_" + ColorName(p.id), Vector2.zero, width, visual, order, p.Color);
            animal = SpawnPlayer(p, new Vector2(0, 0.04f * width), 0.8f * width, visual, order + 1);
        }
        return (root, animal);
    }

    /// <summary>Dier van een speler als UI-plaatje (voor lobby, scores, podium).</summary>
    public static Image PlayerImage(Transform parent, PlayerInfo p, Vector2 anchor, Vector2 pos, float size)
    {
        var sprite = SkinSprite(p, Face.Normaal);
        var img = Hud.Box(parent, sprite != null ? Color.white : p.Color, anchor, pos, new Vector2(size, size), sprite);
        img.preserveAspect = true;
        if (sprite != null) img.gameObject.AddComponent<Expression>().Init(p, null, img);
        return img;
    }

    /// <summary>Gezicht veranderen (blijft zo).</summary>
    public static void SetFace(Component c, Face face)
    {
        var e = c != null ? c.GetComponent<Expression>() : null;
        if (e != null) e.Set(face);
    }

    /// <summary>Gezicht even veranderen (bijv. geschrokken bij een klap), daarna terug.</summary>
    public static void FlashFace(Component c, Face face, float seconds = 0.6f)
    {
        var e = c != null ? c.GetComponent<Expression>() : null;
        if (e != null) e.Flash(face, seconds);
    }
}

// Onthoudt welk gezicht een dier heeft, en zet het na een "flash" terug.
public class Expression : MonoBehaviour
{
    PlayerInfo player;
    SpriteRenderer sr;
    Image img;
    Face current = Face.Normaal, baseFace = Face.Normaal;
    float until;

    public void Init(PlayerInfo p, SpriteRenderer spriteRenderer, Image image)
    {
        player = p;
        sr = spriteRenderer;
        img = image;
    }

    public void Set(Face face)
    {
        baseFace = face;
        until = 0;
        Apply(face);
    }

    public void Flash(Face face, float seconds)
    {
        Apply(face);
        until = Time.time + seconds;
    }

    /// <summary>Skin kan in de lobby wisselen: dan opnieuw het plaatje zetten.</summary>
    public void Refresh(PlayerInfo p)
    {
        player = p;
        Apply(current, force: true);
    }

    void Update()
    {
        if (until > 0 && Time.time > until)
        {
            until = 0;
            Apply(baseFace);
        }
    }

    void Apply(Face face, bool force = false)
    {
        if (face == current && !force) return;
        current = face;
        var s = Art.SkinSprite(player, face);
        if (s == null) return;
        if (sr != null) sr.sprite = s;
        if (img != null) img.sprite = s;
    }
}
