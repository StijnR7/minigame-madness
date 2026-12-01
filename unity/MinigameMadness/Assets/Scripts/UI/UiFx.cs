using UnityEngine;
using UnityEngine.UI;

// Kleine "beweeg"-componenten voor de arcade-stijl. Allemaal: AddComponent en klaar.

// Maakt een UI-element (plaatje of tekst) scheef, zoals skewX(-10deg) in CSS: de bovenkant schuift naar rechts.
// Werkt via de mesh, dus het blijft scherp.
public class Skew : BaseMeshEffect
{
    public float angle = Hud.SkewAngle;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        float k = Mathf.Tan(angle * Mathf.Deg2Rad);
        var v = new UIVertex();
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            v.position.x += v.position.y * k;
            vh.SetUIVertex(v, i);
        }
    }
}

// Blijft rond draaien (bijv. de comic-knal achter een titel)
public class Spin : MonoBehaviour
{
    public float speed = 20f; // graden per seconde
    void Update() => transform.Rotate(0, 0, speed * Time.deltaTime);
}

// Heen en weer wiebelen rond een hoek (bijv. de titel)
public class Wobble : MonoBehaviour
{
    public float baseAngle = -6f, amount = 2f, speed = 2.6f;
    void Update() => transform.localRotation = Quaternion.Euler(0, 0, baseAngle + Mathf.Sin(Time.time * speed) * amount);
}

// Zachtjes groter/kleiner (bijv. de START-knop)
public class Pulse : MonoBehaviour
{
    public float amount = 0.05f, speed = 4f;
    Vector3 baseScale;
    void Awake() => baseScale = transform.localScale;
    void Update() => transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * speed) * amount);
}

// Stuiteren zoals de dieren in het ontwerp: plat worden, omhoog springen, uitrekken
public class Bob : MonoBehaviour
{
    public float period = 1.1f, delay;
    public float height = 18f; // pixels (UI) of units/100 (wereld)
    Vector3 basePos, baseScale;
    bool isUi;

    void Start()
    {
        basePos = transform.localPosition;
        baseScale = transform.localScale;
        isUi = transform is RectTransform;
    }

    void Update()
    {
        float t = Mathf.Repeat((Time.time + delay) / period, 1f);
        // Zelfde sleutelmomenten als de CSS-animatie "bob": 30% plat, 55% hoog en lang, 80% even plat
        Vector2 s; float up;
        if (t < 0.3f) { float k = t / 0.3f; s = Vector2.Lerp(Vector2.one, new Vector2(1.12f, 0.88f), k); up = 0; }
        else if (t < 0.55f) { float k = (t - 0.3f) / 0.25f; s = Vector2.Lerp(new Vector2(1.12f, 0.88f), new Vector2(0.92f, 1.1f), k); up = k; }
        else if (t < 0.8f) { float k = (t - 0.55f) / 0.25f; s = Vector2.Lerp(new Vector2(0.92f, 1.1f), new Vector2(1.05f, 0.95f), k); up = 1 - k; }
        else { float k = (t - 0.8f) / 0.2f; s = Vector2.Lerp(new Vector2(1.05f, 0.95f), Vector2.one, k); up = 0; }
        transform.localScale = new Vector3(baseScale.x * s.x, baseScale.y * s.y, baseScale.z);
        transform.localPosition = basePos + Vector3.up * up * (isUi ? height : height / 100f);
    }
}
