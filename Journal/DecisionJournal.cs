using System;
using System.IO;

namespace ProjetMogus.Journal;

/// <summary>
/// Historique des décisions du mod (tirages de carte, plus tard attribution des rôles), gardé
/// d'un lancement à l'autre. Le journal BepInEx est effacé à chaque démarrage du jeu : sans
/// ce fichier, on perd les tirages dès que le jeu est relancé.
/// </summary>
public static class DecisionJournal
{
    private const string FileName = "ProjetMogus-decisions.log";

    /// <summary>Écrit dans le journal BepInEx et ajoute la même entrée, datée, à l'historique.</summary>
    public static void Record(string text)
    {
        ProjetMogusPlugin.Logger.LogInfo(text);

        try
        {
            // À côté du fichier de config du mod : seul dossier sûr d'être inscriptible,
            // y compris sur Android.
            var folder = Path.GetDirectoryName(ProjetMogusPlugin.Settings.ConfigFilePath);
            if (string.IsNullOrEmpty(folder)) return;

            File.AppendAllText(
                Path.Combine(folder, FileName),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}{Environment.NewLine}");
        }
        catch (Exception e)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Historique des décisions non écrit : {e.Message}");
        }
    }
}
