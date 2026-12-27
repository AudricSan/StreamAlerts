// ============================================================
//  StreamAlerts — WriteGoalMulti.cs
//  Écrit plusieurs objectifs dans goals_multi.json pour
//  le widget Goals en mode multi-objectifs.
//
//  Configurer dans Streamer.bot :
//    1. Créer une action "Update Multi Goals"
//    2. Déclencheur souhaité (channel point, timer, etc.)
//    3. Sous-action "Execute C# Code" → coller ce script
//
//  Fichier produit : overlay/data/goals_multi.json
//    {
//      "goals": [
//        { "label": "Objectif 1", "current": 42, "target": 100, "type": "subs" },
//        { "label": "Objectif 2", "current": 150, "target": 500, "type": "followers" }
//      ],
//      "rotateInterval": 5,
//      "timestamp": 1710000000000
//    }
//
//  AVERTISSEMENT : si plusieurs instances de Streamer.bot tournent
//  simultanément (ex. plusieurs profils actifs), un seul writer doit
//  être actif. Des écritures concurrentes peuvent corrompre le fichier.
// ============================================================

using System;
using System.IO;
using System.Text.Json;

public class CPHInline
{
    // Modifier ce chemin si StreamAlerts est installé ailleurs
    const string BASE_PATH = @"D:\audri\Xamp\htdocs\StreamAlerts";

    const string FILE_PATH = BASE_PATH + @"\overlay\data\goals_multi.json";

    // Intervalle de rotation entre les objectifs (en secondes)
    const int ROTATE_INTERVAL = 5;

    public bool Execute()
    {
        // ── Exemples d'objectifs — adapter selon votre configuration ──
        // Remplacez les valeurs par des variables Streamer.bot
        // ou des appels à l'API Twitch via CPH.TwitchGetChannelGoal()

        var goals = new[]
        {
            new
            {
                label   = "Abonnés du mois",
                current = GetCurrentSubs(),
                target  = 50,
                type    = "subs"
            },
            new
            {
                label   = "Followers",
                current = GetCurrentFollowers(),
                target  = 1000,
                type    = "followers"
            },
            new
            {
                label   = "Bits ce stream",
                current = GetCurrentBits(),
                target  = 5000,
                type    = "bits"
            }
        };

        long ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var payload = new
        {
            goals          = goals,
            rotateInterval = ROTATE_INTERVAL,
            timestamp      = ts
        };

        string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        WriteFile(FILE_PATH, json);
        return true;
    }

    // ── Méthodes à adapter selon vos sources de données ───────
    // Ces méthodes sont des exemples — remplacez-les par des
    // appels réels à CPH ou à des variables Streamer.bot.

    private int GetCurrentSubs()
    {
        // Exemple : CPH.GetGlobalVar<int>("subCount")
        return 0;
    }

    private int GetCurrentFollowers()
    {
        // Exemple : CPH.GetGlobalVar<int>("followerCount")
        return 0;
    }

    private int GetCurrentBits()
    {
        // Exemple : CPH.GetGlobalVar<int>("bitsSession")
        return 0;
    }

    // ── Helper : écriture sûre avec création du dossier ───────

    private static void WriteFile(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, content, System.Text.Encoding.UTF8);
    }
}
