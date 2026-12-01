using System.Collections.Generic;
using UnityEngine;

// Testscript (scène "TestInput"): laat zien wat er van de telefoons binnenkomt.
// Toetsen: 1-5 = layout wait/button/joystick/buttons4/gyro naar iedereen, V = trillen, F = feedback.
[RequireComponent(typeof(PartyServer))]
public class PartyInputLogger : MonoBehaviour
{
    readonly List<string> log = new List<string>();
    readonly Dictionary<int, string> players = new Dictionary<int, string>();
    static readonly string[] layouts = { "wait", "button", "joystick", "buttons4", "gyro" };

    void Start()
    {
        var s = PartyServer.Instance;
        s.OnRoomCreated += code => Add("Kamer gemaakt: " + code + "  ->  " + s.ControllerUrl);
        s.OnPlayerJoin += (id, name) => { players[id] = name; Add($"JOIN  #{id} {name}"); };
        s.OnPlayerLeave += id => { players.Remove(id); Add($"LEAVE #{id}"); };
        s.OnInput += (id, m) => Add($"#{id} {m.action}  x={m.x:0.00} y={m.y:0.00} value={m.value}");
    }

    void Add(string line)
    {
        Debug.Log("[Test] " + line);
        log.Insert(0, line);
        if (log.Count > 25) log.RemoveAt(log.Count - 1);
    }

    void Update()
    {
        var s = PartyServer.Instance;
        for (int i = 0; i < layouts.Length; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { s.SetLayoutAll(layouts[i]); Add("-> layout " + layouts[i]); }
        if (Input.GetKeyDown(KeyCode.V)) { s.Vibrate(PartyServer.All, 300); Add("-> vibrate"); }
        if (Input.GetKeyDown(KeyCode.F)) { s.SendFeedback(PartyServer.All, "+150!"); Add("-> feedback"); }
    }

    void OnGUI()
    {
        var s = PartyServer.Instance;
        GUI.skin.label.fontSize = 18;
        GUILayout.BeginArea(new Rect(20, 20, Screen.width - 40, Screen.height - 40));
        GUILayout.Label("Status: " + s.Status);
        GUILayout.Label("Controller: " + (s.RoomCode != null ? s.ControllerUrl : "-"));
        GUILayout.Label("Spelers: " + string.Join(", ", players.Values));
        GUILayout.Label("Toetsen: 1-5 = layout (wait/button/joystick/buttons4/gyro), V = tril, F = feedback");
        GUILayout.Space(10);
        foreach (var line in log) GUILayout.Label(line);
        GUILayout.EndArea();
    }
}
