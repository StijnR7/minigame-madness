using UnityEngine;

// Start het spel automatisch als je op Play drukt, in elke scène.
// Uitzondering: als de scène zelf al een PartyServer heeft (zoals de TestInput-scène),
// dan doen we niks en gebruik je die scène zoals hij is.
public static class GameBootstrap
{
    // Donkerpaars uit het art-palet (art/svg/palet.json: bgDark)
    public static readonly Color Background = new Color32(27, 16, 51, 255);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        // Belangrijk: blijf draaien als het venster geen focus heeft,
        // anders komen berichten van telefoons pas binnen als je terugklikt.
        Application.runInBackground = true;
        Application.targetFrameRate = 60;
        StartFullscreen();

        if (Object.FindAnyObjectByType<PartyServer>() != null) return;

        SetupCamera();
        new GameObject("PartyServer").AddComponent<PartyServer>();
        new GameObject("GameManager").AddComponent<GameManager>();

        // Arcade-achtergrond: schuivende schuine strepen. Minigames met een eigen veld tekenen eroverheen.
        StripeBackground.Create();
    }

    // Altijd volledig scherm op de echte schermresolutie.
    // Waarom in code: Unity onthoudt anders de vorige venstergrootte (bijv. van een test in een klein venster).
    // Uitzondering: testen met "-screen-fullscreen 0" of "-windowed" blijft een venster. F11 wisselt (zie GameManager).
    static void StartFullscreen()
    {
        if (Application.isEditor) return;
        var args = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(args, "-screen-fullscreen") >= 0 || System.Array.IndexOf(args, "-windowed") >= 0) return;
        SetFullscreen(true);
    }

    public static void SetFullscreen(bool on)
    {
        if (on) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
    }

    // 2D-camera: 10.8 units hoog, 19.2 breed (bij 16:9). Midden = (0,0).
    static void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.gameObject.AddComponent<CameraFit>();
        cam.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
    }
}

// Zorgt dat het hele speelveld (19.2 x 10.8 units, gemaakt voor 16:9) altijd in beeld is.
// Op een smaller scherm (bijv. 16:10 laptop of 4:3 beamer) zie je dan iets meer boven/onder,
// in plaats van dat er links en rechts een stuk afvalt.
public class CameraFit : MonoBehaviour
{
    const float Width = 19.2f, Height = 10.8f;
    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        Update(); // meteen goed, zodat posities in de eerste frame al kloppen
    }

    void Update()
    {
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        cam.orthographicSize = Mathf.Max(Height / 2f, Width / 2f / aspect);
    }
}
