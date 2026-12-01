using System;

// Eén berichtklasse voor ALLES wat over de WebSocket gaat.
// JsonUtility kan geen dynamische JSON, dus we zetten alle mogelijke velden hierin.
// Velden die niet gebruikt worden zijn gewoon leeg/0.
[Serializable]
public class Msg
{
    public string type;   // "host", "room", "join", "leave", "skin", "input", "layout", "vibrate", "feedback"
    public int id;        // speler-id (1-4)
    public string name;   // spelernaam
    public string code;   // kamercode
    public string action; // bij input: "tap", "move", "choice", "tilt"
    public int to;        // ontvanger (0 = alle spelers)
    public string layout; // "wait", "skins", "button", "joystick", "buttons4", "gyro"
    public string text;   // feedback-tekst
    public float x;       // joystick/kantel x (-1..1)
    public float y;       // joystick/kantel y (-1..1)
    public int value;     // bij "choice": welke knop (0-3)
    public int ms;        // bij "vibrate": hoe lang
    public int skin;      // bij "join"/"skin": gekozen skin (0-7, zie PlayerInfo.SkinNames)
}
