using UnityEngine;

// "Punch": een object even groter laten worden en terugveren. Werkt op sprites én UI.
public class Punchable : MonoBehaviour
{
    Vector3 baseScale;
    float punch;

    public static void Punch(Transform t, float amount = 0.3f)
    {
        if (t == null) return;
        var p = t.GetComponent<Punchable>();
        if (p == null) p = t.gameObject.AddComponent<Punchable>();
        p.punch = Mathf.Max(p.punch, amount);
    }

    void Awake() => baseScale = transform.localScale;

    void Update()
    {
        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 2.5f);
        transform.localScale = baseScale * (1f + punch);
    }

    /// <summary>Gebruik dit als je de schaal van een punchable object wilt veranderen.</summary>
    public void SetBaseScale(Vector3 s) => baseScale = s;
}
