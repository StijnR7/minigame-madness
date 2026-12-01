using UnityEngine;

// Achtergrond in arcade-stijl: schuine paarse strepen die langzaam schuiven,
// met een grote lichtere cirkel linksonder (zoals ontwerp 1B).
// Ligt achter alles; minigames met een eigen veld (racebaan, parkour) tekenen eroverheen.
public class StripeBackground : MonoBehaviour
{
    static readonly Color32 StripeA = new Color32(42, 27, 77, 255);  // #2A1B4D
    static readonly Color32 StripeB = new Color32(36, 23, 74, 255);  // #24174A
    static readonly Color32 Circle = new Color32(61, 42, 107, 255);  // #3D2A6B

    const int Period = 64;        // pixels: 1 lichte + 1 donkere streep
    const float StripeUnits = 1.68f; // zo breed is 1 periode in de wereld (= 84px op 1080p, zoals het ontwerp)
    const float Speed = 0.56f;    // units per seconde

    Transform stripes;
    float tileWidth;

    public static void Create()
    {
        var go = new GameObject("Achtergrond (strepen)");
        go.AddComponent<StripeBackground>().Build();
    }

    void Build()
    {
        // Tegel van 2x2 periodes, met strepen die naadloos doorlopen (x + y/2 herhaalt elke Period pixels)
        int size = Period * 2;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = (x + y / 2) % Period < Period / 2 ? StripeA : StripeB;
        tex.SetPixels32(px);
        tex.Apply();

        float ppu = Period / StripeUnits;
        tileWidth = size / ppu;
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);

        var sr = new GameObject("Strepen").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(19.2f + tileWidth * 2 + 2f, 16f); // breder dan het scherm, zodat schuiven + screenshake kan
        sr.sortingOrder = -100;
        stripes = sr.transform;

        // Grote cirkel linksonder
        Art.Spawn("Cirkel", Art.Circle, Circle, new Vector2(-4.6f, -1.8f), Vector2.one * 6.8f, transform, -99);
    }

    void Update()
    {
        // Strepen schuiven naar rechts; na 1 tegel terug (valt niet op, want hij herhaalt)
        stripes.localPosition = new Vector3(Mathf.Repeat(Time.time * Speed, tileWidth), 0, 0);
    }
}
