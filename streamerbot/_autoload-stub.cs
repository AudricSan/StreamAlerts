// ============================================================
//  StreamOverlay — Chargeur dynamique (auto-reload)
//
//  BUT : coller CE stub une seule fois par action Streamer.bot.
//  Il relit et recompile le vrai script depuis le dépôt à CHAQUE
//  exécution — plus besoin de recoller le code après une modif.
//
//  UTILISATION :
//  1. Colle ce fichier tel quel dans le sous-action "Execute C# Code".
//  2. Change uniquement la constante SCRIPT_FILE ci-dessous pour
//     pointer vers le fichier voulu dans streamerbot/autoload/.
//  3. Le fichier ciblé doit être écrit en "script top-level"
//     (pas de "public class CPHInline { ... }" autour), voir les
//     exemples dans streamerbot/autoload/.
//
//  ⚠ TECHNIQUE NON OFFICIELLE — voir streamerbot/AUTOLOAD.md pour
//  le détail des risques avant de l'utiliser en direct. En cas de
//  doute ou d'erreur silencieuse, reviens au script classique
//  (copier-coller direct, comme WriteChat.cs à la racine) qui reste
//  la méthode recommandée et la plus fiable.
//
//  Le script compilé est mis en cache tant que le fichier ne change
//  pas, pour éviter de recompiler à chaque message de chat.
// ============================================================

using System;
using System.IO;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;

public class CPHInline
{
    // ── À changer pour chaque action ──────────────────────────
    const string SCRIPT_FILE = @"D:\audri\Xamp\htdocs\StreamOverlay\streamerbot\autoload\WriteChat.cs";

    static Script<bool> _cachedScript;
    static string       _cachedSource;

    public bool Execute()
    {
        try
        {
            string source = File.ReadAllText(SCRIPT_FILE);

            if (_cachedScript == null || source != _cachedSource)
            {
                _cachedScript = CSharpScript.Create<bool>(
                    source,
                    ScriptOptions.Default
                        .WithReferences(AppDomain.CurrentDomain.GetAssemblies())
                        .WithImports("System", "System.IO", "System.Text", "System.Linq", "System.Collections.Generic"),
                    globalsType: this.GetType()
                );
                _cachedScript.Compile(); // fait remonter les erreurs de syntaxe dans le log Streamer.bot
                _cachedSource = source;
            }

            return _cachedScript.RunAsync(this).GetAwaiter().GetResult().ReturnValue;
        }
        catch (Exception ex)
        {
            CPH.LogError("[StreamOverlay autoload] " + Path.GetFileName(SCRIPT_FILE) + " : " + ex.Message);
            return false;
        }
    }
}
