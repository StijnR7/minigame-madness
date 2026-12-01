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

        if (Object.FindAnyObjectByType<PartyServer>() != null) return;

        SetupCamera();
        new GameObject("PartyServer").AddComponent<PartyServer>();
        new GameObject("GameManager").AddComponent<GameManager>();

        // Achtergrond (paars met confetti) achter alles. Minigames met een eigen veld tekenen eroverheen.
        // Iets breder dan het scherm, zodat je bij screenshake geen rand ziet.
        Art.SpawnArt("achtergrond", Vector2.zero, 20f, null, -100, Background);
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
        cam.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
    }
}
