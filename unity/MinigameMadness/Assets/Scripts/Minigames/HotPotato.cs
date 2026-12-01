using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// HETE AARDAPPEL: wie de bom heeft, tikt om hem door te gooien. De lont is geheim...
// Ontploft hij bij jou, dan ben je af. Laatste overlevende wint.
public class HotPotato : Minigame
{
    public override string Title => "HETE AARDAPPEL";
    public override string Instructions => "Heb jij de bom? TIK om hem door te gooien!\nOntploft hij bij jou, dan ben je af.";
    public override string Layout => "button";
    public override float Duration => 90f; // veiligheidsgrens; stopt zelf als er 1 over is
    protected override bool ShowTimer => false;

    const float ThrowTime = 0.25f; // zo lang vliegt de bom

    readonly Dictionary<int, Transform> seats = new Dictionary<int, Transform>();
    readonly List<int> eliminated = new List<int>();
    List<PlayerInfo> alive;
    PlayerInfo holder;
    bool flying;
    float fuse;      // resterende tijd tot BOEM
    float fuseStart; // totale lont van deze ronde (voor het sneller tikken)
    float nextTick;
    Transform bomb;
    Coroutine flight;
    SpriteRenderer bombSprite;

    protected override void Setup()
    {
        alive = new List<PlayerInfo>(Players);
        // Grote ronde tafel met oranje stippelring (ontwerp)
        Art.Spawn("Schaduw", Art.Circle, Hud.Ink, new Vector2(0, -0.56f), new Vector2(13.16f, 7.16f), transform, -6);
        Art.Spawn("Rand", Art.Circle, Hud.Ink, new Vector2(0, -0.4f), new Vector2(13.16f, 7.16f), transform, -5);
        Art.Spawn("Tafel", Art.Circle, new Color32(61, 42, 107, 255), new Vector2(0, -0.4f), new Vector2(13f, 7f), transform, -4);
        Art.Spawn("Ring", Art.Circle, new Color(1f, 0.62f, 0.11f, 0.5f), new Vector2(0, -0.4f), new Vector2(11.1f, 5.7f), transform, -3);
        Art.Spawn("Ring binnen", Art.Circle, new Color32(61, 42, 107, 255), new Vector2(0, -0.4f), new Vector2(10.98f, 5.58f), transform, -2);
        Hud.TextPanel(ui, "<color=#C9B8F0>LONT</color>  <color=#FF9F1C>???</color>", 30, Hud.Ink, Color.white, new Vector2(1, 1), new Vector2(-150, -75), -2f);
        // Spelers rond de tafel
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            float a = i * Mathf.PI * 2f / Players.Count + Mathf.PI / 2f;
            var pos = new Vector2(Mathf.Cos(a) * 6.25f, Mathf.Sin(a) * 3.5f + 0.35f);
            seats[p.id] = Art.SpawnPlayer(p, pos, 1.7f, transform, 1).transform;
            Avatar(p, seats[p.id]);
            NameTag(p, pos + Vector2.down * 1.1f, 30);
        }
        bombSprite = Art.Spawn("Bom", Art.Circle, Color.black, Vector2.zero, Vector2.one * 0.9f, transform, 5);
        Art.Spawn("Bom rand", Art.Circle, Hud.Ink, Vector2.zero, Vector2.one * 1.15f, bombSprite.transform, 4);
        Art.Spawn("Lont", Art.Square, new Color(1f, 0.6f, 0.1f), new Vector2(0.25f, 0.5f), new Vector2(0.15f, 0.4f), bombSprite.transform, 6);
        bomb = bombSprite.transform;
    }

    protected override void StartGame() => NewRound();

    void NewRound()
    {
        fuseStart = fuse = Random.Range(5f, 10f);
        GiveTo(alive[Random.Range(0, alive.Count)], instant: true);
    }

    void GiveTo(PlayerInfo p, bool instant = false)
    {
        // Oude houder rustig, nieuwe houder schrikt
        if (holder != null && alive.Contains(holder)) Art.SetFace(seats[holder.id], Face.Normaal);
        holder = p;
        Art.SetFace(seats[p.id], Face.Geschrokken);
        Server.SendFeedback(p.id, "JIJ HEBT DE BOM! 💣\nTIK!");
        Server.Vibrate(p.id, 150);
        if (flight != null) StopCoroutine(flight);
        flight = StartCoroutine(Fly(seats[p.id], instant ? 0f : ThrowTime));
    }

    IEnumerator Fly(Transform seat, float time)
    {
        Vector3 target = seat.position;
        flying = true;
        Vector3 start = bomb.position;
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            // boogje door de lucht
            bomb.position = Vector3.Lerp(start, target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
            yield return null;
        }
        bomb.position = target + Vector3.up * 0.9f;
        flying = false;
        Punchable.Punch(seat, 0.3f);
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (m.action != "tap" || p != holder || flying) return;
        // Gooi naar een willekeurige andere speler die nog meedoet
        var others = alive.Where(o => o != p).ToList();
        if (others.Count == 0) return;
        Juice.Play(Sound.Tap, 1.3f, 0.4f);
        GiveTo(others[Random.Range(0, others.Count)]);
    }

    protected override void GameUpdate()
    {
        if (holder == null) return;
        fuse -= Time.deltaTime;

        // Tikken + rood knipperen gaat steeds sneller
        float danger = 1f - fuse / fuseStart;
        if (Time.time > nextTick)
        {
            nextTick = Time.time + Mathf.Lerp(0.6f, 0.08f, danger);
            Juice.Play(Sound.Count, 1.5f + danger, 0.25f);
            Punchable.Punch(bomb, 0.2f + danger * 0.3f);
            bombSprite.color = bombSprite.color == Color.black ? new Color(0.8f, 0.1f, 0.1f) : Color.black;
        }

        if (fuse <= 0) Explode();
    }

    void Explode()
    {
        var victim = holder;
        holder = null;
        if (flight != null) StopCoroutine(flight); // bom kan ook in de lucht ontploffen
        flying = false;
        alive.Remove(victim);
        eliminated.Add(victim.id);
        seats[victim.id].GetComponent<SpriteRenderer>().color = new Color(0.45f, 0.45f, 0.45f); // grijs = af
        Art.SetFace(seats[victim.id], Face.Verdrietig);
        Art.SpawnArt("rook", (Vector2)seats[victim.id].position + new Vector2(0.1f, 0.9f), 1.1f, transform, 3, Color.gray).gameObject.AddComponent<Bob>().period = 1.6f;
        bomb.gameObject.SetActive(false);
        Popup.AtWorld("BOEM!", seats[victim.id].position + Vector3.up, Hud.Yellow, 120);
        Juice.Shake(0.6f, 0.4f);
        Juice.Play(Sound.Hit, 0.5f, 0.9f);
        Juice.Play(Sound.Bad);
        Server.Vibrate(victim.id, 800);
        Server.SendFeedback(victim.id, "BOEM! Je bent af 💥");
        StartCoroutine(AfterExplosion());
    }

    IEnumerator AfterExplosion()
    {
        yield return new WaitForSeconds(1.5f);
        if (alive.Count <= 1)
        {
            if (alive.Count == 1) Popup.AtWorld("OVERLEVER!", seats[alive[0].id].position + Vector3.up, alive[0].Color, 90);
            EndGame();
            yield break;
        }
        bomb.gameObject.SetActive(true);
        bombSprite.color = Color.black;
        NewRound();
    }

    // Later ontploft = beter. Overlever = best.
    protected override float ScoreFor(PlayerInfo p)
    {
        int i = eliminated.IndexOf(p.id);
        return i >= 0 ? i : 100;
    }
}
