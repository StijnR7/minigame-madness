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
        public int place; // 0 = nog niet gefinisht, anders 1e/2e/3e/4e
        public bool Finished => place > 0;
    }

    readonly Dictionary<int, Racer> racers = new Dictionary<int, Racer>();
    int finishedCount;

    protected override void Setup()
    {
        // Finishlijn: geblokt wit/zwart
        for (int i = 0; i < 20; i++)
            Art.Spawn("Finish", Art.Square, i % 2 == 0 ? Color.white : Color.black,
                new Vector2(FinishX + 0.4f, 4.5f - i * 0.5f), new Vector2(0.5f, 0.5f), transform);

        for (int i = 0; i < Players.Count; i++)
        {
            var p = Players[i];
            float y = LaneY(i, Players.Count, 2.2f);
            Art.Spawn("Baan", Art.Square, new Color(1, 1, 1, 0.06f), new Vector2(1f, y), new Vector2(15f, 1.6f), transform, -1);
            var car = Art.Spawn(p.name, Art.Square, p.Color, new Vector2(StartX, y), new Vector2(1.1f, 1.1f), transform, 1);
            racers[p.id] = new Racer { player = p, car = car.transform };

            var cam = Camera.main;
            // Naam links van de startlijn (rechts uitgelijnd)
            var label = Hud.Label(ui, p.name, 40, Vector2.zero, Vector2.zero, p.Color, TextAnchor.MiddleRight);
            label.rectTransform.position = cam.WorldToScreenPoint(new Vector2(StartX - 0.8f, y));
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
