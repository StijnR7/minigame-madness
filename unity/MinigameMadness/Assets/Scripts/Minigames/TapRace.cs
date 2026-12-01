using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// TAP RACE: elke tap duwt je blokje vooruit. Eerste bij de finish wint.
public class TapRace : Minigame
{
    public override string Title => "TAP RACE";
    public override string Instructions => "Tik zo snel als je kan! Eerste bij de finish wint.";
    public override string Layout => "button";
    public override float Duration => 25f;

    const int TapsToFinish = 60;
    const float StartX = -5.5f, FinishX = 7.5f; // links ruimte voor de namen

    class Racer
    {
        public PlayerInfo player;
        public Transform car;
        public int taps;
        public SpriteRenderer animal;
        public int place; // 0 = nog niet gefinisht, anders 1e/2e/3e/4e
        public bool Finished => place > 0;
    }

    readonly Dictionary<int, Racer> racers = new Dictionary<int, Racer>();
    int finishedCount;

    protected override void Setup()
    {
        // Finishlijn: geblokt wit/zwart
        // Finish-strook (1 plaatje = 0.5 breed, 2 hoog), 6x onder elkaar
        for (int i = 0; i < 6; i++)
            Art.SpawnArt("finish", new Vector2(FinishX + 0.6f, 4.4f - 1f - i * 2f), 0.5f, transform, 0, Color.white);

        // Banen zoals het ontwerp: onder het titel-label (vanaf 150 px) tot de onderkant, elk in de "lucht"-kleur van de speler
        float top = 3.9f, laneH = 9.3f / Players.Count;
        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            float y = top - laneH * (i + 0.5f), bottom = y - laneH / 2;
            Art.Spawn("Baan", Art.Square, Hud.Sky(p.id), new Vector2(0, y), new Vector2(24f, laneH), transform, -3);
            Art.Spawn("Lijn", Art.Square, Hud.Ink, new Vector2(0, y + laneH / 2), new Vector2(24f, 0.06f), transform, -2);
            Art.Spawn("Strook", Art.Square, Hud.Ink, new Vector2(0, bottom + 0.1f), new Vector2(24f, 0.2f), transform, -2);
            Art.Spawn("Strook", Art.Square, p.Color, new Vector2(0, bottom + 0.08f), new Vector2(24f, 0.12f), transform, -1);
            // Dier in een kart (kart in spelerkleur), rijdt over de gekleurde strook
            var (car, animal) = Art.SpawnRider(p, "kart", new Vector2(StartX, bottom + 0.75f), 1.5f, transform, 2);
            racers[p.id] = new Racer { player = p, car = car, animal = animal };
            Avatar(p, animal);
            NameTag(p, new Vector2(-8.3f, y), 30);
        }
    }

    protected override void OnInput(PlayerInfo p, Msg m)
    {
        if (m.action != "tap" || !racers.TryGetValue(p.id, out var r) || r.Finished) return;

        r.taps++;
        Punchable.Punch(r.car, 0.25f);
        Juice.Play(Sound.Tap, 0.8f + r.taps / (float)TapsToFinish, 0.25f); // toonhoogte stijgt richting finish

        if (r.taps % 10 == 0 && r.taps < TapsToFinish)
        {
            Popup.AtWorld(r.taps.ToString(), r.car.position + Vector3.up, p.Color, 48);
            Server.Vibrate(p.id, 40);
        }

        if (r.taps >= TapsToFinish)
        {
            finishedCount++;
            r.place = finishedCount;
            Art.SetFace(r.animal, Face.Blij);
            Popup.AtWorld(finishedCount + "e!", r.car.position + Vector3.up, Hud.Yellow, 90);
            Juice.Shake(0.3f, 0.2f);
            Juice.Play(Sound.Good);
            Server.Vibrate(p.id, 400);
            Server.SendFeedback(p.id, $"Finish! {finishedCount}e plek!");
            if (finishedCount == Players.Count) EndGame();
        }
    }

    protected override void GameUpdate()
    {
        // Blokjes glijden soepel naar hun doelpositie
        foreach (var r in racers.Values)
        {
            float targetX = Mathf.Lerp(StartX, FinishX, r.taps / (float)TapsToFinish);
            var pos = r.car.localPosition;
            pos.x = Mathf.Lerp(pos.x, targetX, Time.deltaTime * 15f);
            r.car.localPosition = pos;
        }
    }

    protected override float ScoreFor(PlayerInfo p)
    {
        var r = racers[p.id];
        // Gefinisht = altijd beter dan niet gefinisht. Op finish-volgorde (niet op tijd:
        // twee taps in hetzelfde frame hebben dezelfde tijd en zouden dan gelijk eindigen).
        return r.Finished ? 10000f - r.place : r.taps;
    }
}
