using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Maakt de scènes Main en TestInput opnieuw aan.
// Menu: Minigame Madness > Maak scenes opnieuw
// (Is ook gebruikt om het project de eerste keer klaar te zetten.)
public static class ProjectSetup
{
    [MenuItem("Minigame Madness/Maak scenes opnieuw")]
    public static void CreateScenes()
    {
        // Main: alleen een camera. GameBootstrap maakt de rest aan als je op Play drukt.
        var main = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        EditorSceneManager.SaveScene(main, "Assets/Scenes/Main.unity");

        // TestInput: camera + PartyServer + logger (stap 2 van de werkwijze)
        var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        var go = new GameObject("PartyServer");
        go.AddComponent<PartyServer>();
        go.AddComponent<PartyInputLogger>();
        EditorSceneManager.SaveScene(test, "Assets/Scenes/TestInput.unity");

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        PlayerSettings.runInBackground = true;
        PlayerSettings.productName = "Minigame Madness";
        PlayerSettings.companyName = "Minigame Madness";
        AssetDatabase.SaveAssets();

        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        Debug.Log("Scenes aangemaakt: Assets/Scenes/Main.unity en TestInput.unity");
    }

    // Menu: Minigame Madness > Build Windows  ->  Builds/Windows/MinigameMadness.exe
    [MenuItem("Minigame Madness/Build Windows")]
    public static void BuildWindows()
    {
        // Standaard volledig scherm (randloos venster op de schermresolutie), venster mag groter/kleiner
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Builds/Windows/MinigameMadness.exe",
            target = BuildTarget.StandaloneWindows64,
        });
        Debug.Log("Build klaar: " + report.summary.result);
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    static void CreateCamera()
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.4f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = GameBootstrap.Background;
        go.transform.position = new Vector3(0, 0, -10);
        go.AddComponent<AudioListener>();
    }
}
