using UnityEngine;
using UnityEngine.UI;

// Tekst die opploept, omhoog zweeft en vervaagt (bijv. "+10!", "OUT!").
public class Popup : MonoBehaviour
{
    Text text;
    RectTransform rt;
    float age;
    const float Life = 1.1f;

    /// <summary>Popup op een plek in de wereld (bijv. boven een speler).</summary>
    public static void AtWorld(string message, Vector3 worldPos, Color color, int size = 64)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var t = Hud.Label(Hud.Canvas.transform, message, size, Vector2.zero, Vector2.zero, color);
        t.rectTransform.position = cam.WorldToScreenPoint(worldPos);
        t.gameObject.AddComponent<Popup>();
    }

    /// <summary>Popup op een plek op het scherm (in 1080p-pixels vanaf het midden).</summary>
    public static void AtScreen(string message, Vector2 pos, Color color, int size = 90)
    {
        var t = Hud.Label(Hud.Canvas.transform, message, size, Hud.Center, pos, color);
        t.gameObject.AddComponent<Popup>();
    }

    void Awake()
    {
        text = GetComponent<Text>();
        rt = (RectTransform)transform;
        rt.localScale = Vector3.zero;
    }

    void Update()
    {
        age += Time.deltaTime;
        // 0-0.12s: groot worden tot 1.3, daarna terug naar 1 (de "pop")
        float scale = age < 0.12f ? Mathf.Lerp(0f, 1.3f, age / 0.12f)
                    : age < 0.22f ? Mathf.Lerp(1.3f, 1f, (age - 0.12f) / 0.1f) : 1f;
        rt.localScale = Vector3.one * scale;
        rt.position += Vector3.up * (120f * Time.deltaTime);
        var c = text.color;
        c.a = Mathf.Clamp01((Life - age) / 0.35f);
        text.color = c;
        if (age > Life) Destroy(gameObject);
    }
}
