using UnityEngine;

// Gegevens van één speler. Het id (1-4) komt van de server en bepaalt de kleur.
public class PlayerInfo
{
    public int id;
    public string name;
    public int score;
    public bool connected = true;
    public int skin; // 0-7 (welk dier), de server zorgt dat elk dier maar 1x gekozen is

    public PlayerInfo(int id, string name)
    {
        this.id = id;
        this.name = name;
    }

    public Color Color => ColorFor(id);
    public string SkinName => SkinNames[Mathf.Clamp(skin, 0, SkinNames.Length - 1)];

    // Zelfde volgorde als SKINS in server/public/controller.html en art/tools/generate.js!
    public static readonly string[] SkinNames = { "Vos", "Panda", "Kikker", "Pinguin", "Kat", "Beer", "Uil", "Haai" };

    // Zelfde kleuren als KLEUREN in server/public/controller.html!
    static readonly Color32[] colors =
    {
        new Color32(136, 136, 136, 255), // 0 = geen speler
        new Color32(255, 77, 94, 255),   // 1 rood
        new Color32(61, 139, 255, 255),  // 2 blauw
        new Color32(52, 208, 123, 255),  // 3 groen
        new Color32(255, 204, 0, 255),   // 4 geel
    };

    public static Color ColorFor(int id) => colors[Mathf.Clamp(id, 0, colors.Length - 1)];
}
