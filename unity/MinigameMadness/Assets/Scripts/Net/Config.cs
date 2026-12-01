using System;

// Instellingen op één plek.
public static class Config
{
    // Lokaal testen: "ws://localhost:3000"
    // Online (Render): "wss://jouw-app-naam.onrender.com"  (let op: wss, met s!)
    public const string DefaultServerUrl = "ws://localhost:3000";

    // In een build kun je de server ook meegeven: MinigameMadness.exe -server wss://...
    public static string ServerUrl
    {
        get
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-server") return args[i + 1];
            return DefaultServerUrl;
        }
    }
}
