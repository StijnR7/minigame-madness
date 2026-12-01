using UnityEngine;
using UnityEngine.UI;

// Tekst die opploept, omhoog zweeft en vervaagt (bijv. "+10!", "OUT!").
// Grote popups (zoals GO!, KLAAR!, KO!) krijgen een comic-knal erachter, in arcade-stijl.
public class Popup : MonoBehaviour
{
    CanvasGroup group;
    RectTransform rt;
    float age;
    float tilt;
    const float Life = 1.1f;
    const int BurstFromSize = 100; // vanaf deze lettergrootte een knal erachter

    /// <summary>Popup op een plek in de wereld (bijv. boven een speler).</summary>
    public static void AtWorld(string message, Vector3 worldPos, Color color, int size = 64)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var p = Make(message, color, size);
        p.rt.position = cam.WorldToScreenPoint(worldPos);
    }

    /// <summary>Popup op een plek op het scherm (in 1080p-pixels vanaf het midden).</summary>
    public static void AtScreen(string message, Vector2 pos, Color color, int size = 90)
    {
        var p = Make(message, color, size);
        p.rt.anchorMin = p.rt.anchorMax = Hud.Center;
        p.rt.anchoredPosition = pos;
    }

    static Popup Make(string message, Color color, int size)
    {
        var rt = new GameObject("Popup", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(Hud.Canvas.transform, false);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.sizeDelta = Vector2.one * size;
        if (size >= BurstFromSize)
        {
            // Knal in een kleur die past bij de tekst (gele tekst -> oranje knal, anders geel)
            var burstColor = color == Hud.Yellow ? Hud.Orange : Hud.Yellow;
            Hud.Burst(rt, Hud.Center, Vector2.zero, size * 1.9f, burstColor, 60f);
        }
        var label = Hud.Label(rt, message, size, Hud.Center, Vector2.zero, color);
        label.gameObject.AddComponent<Skew>();
        var p = rt.gameObject.AddComponent<Popup>();
        p.rt = rt;
        p.group = rt.gameObject.AddComponent<CanvasGroup>();
        p.group.blocksRaycasts = false;
        p.tilt = Random.Range(-8f, 8f); // elke popup een beetje scheef: chaos!
        return p;
    }

    void Update()
    {
        age += Time.deltaTime;
        // 0-0.12s: groot worden tot 1.3, daarna terug naar 1 (de "pop")
        float scale = age < 0.12f ? Mathf.Lerp(0f, 1.3f, age / 0.12f)
                    : age < 0.22f ? Mathf.Lerp(1.3f, 1f, (age - 0.12f) / 0.1f) : 1f;
        rt.localScale = Vector3.one * scale;
        rt.localRotation = Quaternion.Euler(0, 0, tilt);
        rt.position += Vector3.up * (120f * Time.deltaTime);
        group.alpha = Mathf.Clamp01((Life - age) / 0.35f);
        if (age > Life) Destroy(gameObject);
    }
}
