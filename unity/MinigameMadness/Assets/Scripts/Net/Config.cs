using System;

// Instellingen op één plek.
public static class Config
{
    // Standaard: de online server op Render. Werkt overal: telefoons mogen op 4G/5G
    // of een ander wifi-netwerk zitten dan de PC (ze praten allebei met de server op internet).
    // Let op: wss (met s) = beveiligde verbinding, nodig voor https-sites.
    public const string OnlineServerUrl = "wss://minigame-madness-06au.onrender.com";

    // Lokaal testen (server/ 'npm start' op je eigen PC): zet DefaultServerUrl op LocalServerUrl,
    // of start met -server ws://localhost:3000
    public const string LocalServerUrl = "ws://localhost:3000";

    public const string DefaultServerUrl = OnlineServerUrl;

    // In een build kun je de server ook meegeven: MinigameMadness.exe -server ws://localhost:3000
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
