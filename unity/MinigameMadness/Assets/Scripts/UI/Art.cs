using UnityEngine;

// Tijdelijke "art": vierkantjes en rondjes die in code gemaakt worden.
// Later vervangen we dit door echte sprites/models.
public static class Art
{
    static Sprite square, circle;

    public static Sprite Square
    {
        get { if (square == null) square = Make(false); return square; }
    }

    public static Sprite Circle
    {
        get { if (circle == null) circle = Make(true); return circle; }
    }

    // Maakt een wit plaatje van 64x64 pixels = 1x1 unit in de wereld
    static Sprite Make(bool round)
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

    /// <summary>Maak een gekleurd vierkant/rondje in de wereld.</summary>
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
}
