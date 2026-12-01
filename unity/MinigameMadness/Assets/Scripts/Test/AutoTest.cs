using System;
using System.IO;
using UnityEngine;

// Automatisch testen zonder toetsenbord (handig voor Claude/CI).
// Start een build met:
//   MinigameMadness.exe -server ws://localhost:3000 -autostart -screenshots C:\pad\naar\map
// -autostart   : start het spel zodra er 2+ spelers zijn, sluit af na het podium
// -screenshots : maakt elke 1,5 sec een screenshot in die map
// Gebruik samen met server/test/fake-phones.js (nep-telefoons die random input sturen).
public class AutoTest : MonoBehaviour
{
    public static bool Active { get; private set; }

    string screenshotDir;
    float nextShot;
    int shotNumber;
    bool played;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-screenshots");
        bool auto = Array.IndexOf(args, "-autostart") >= 0;
        if (!auto && i < 0) return;

        var test = new GameObject("AutoTest").AddComponent<AutoTest>();
        Active = auto;
        if (i >= 0 && i < args.Length - 1)
        {
            test.screenshotDir = args[i + 1];
            Directory.CreateDirectory(test.screenshotDir);
        }
        DontDestroyOnLoad(test.gameObject);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (Active && gm != null)
        {
            if (gm.CurrentState == GameManager.State.Lobby && played)
            {
                Debug.Log("[AutoTest] Klaar, alles gespeeld");
                Application.Quit();
            }
            else if (gm.CurrentState == GameManager.State.Lobby && gm.Players.Count >= 2 && Time.time > 3f)
            {
                Debug.Log("[AutoTest] Start spel");
                played = true;
                gm.StartGame();
            }
        }

        if (screenshotDir != null && Time.time > nextShot)
        {
            nextShot = Time.time + 1.5f;
            ScreenCapture.CaptureScreenshot(Path.Combine(screenshotDir, $"shot_{shotNumber++:000}.png"));
        }
    }
}
