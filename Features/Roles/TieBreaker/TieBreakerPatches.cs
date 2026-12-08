using System;
using HarmonyLib;

namespace ProjetMogus.Features.Roles.TieBreaker;

/// <summary>
/// Annonce du résultat quand le Départage a tranché. MiraAPI calcule « égalité » avant que le
/// Départage désigne l'éliminé, puis envoie ce drapeau tel quel avec le résultat : sans cette
/// correction, le résultat partirait chez tous avec un éliminé et la mention « égalité ».
/// </summary>
[HarmonyPatch]
public static class TieBreakerPatches
{
    /// <summary>Hôte : vrai entre le moment où le Départage désigne l'éliminé et l'envoi du résultat.</summary>
    public static bool Broken { get; set; }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterMeetingStart() => Broken = false;

    // Hôte, juste avant l'envoi du résultat du vote à tous (et son affichage chez lui).
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.RpcVotingComplete))]
    public static void BeforeVotingComplete(ref bool tie)
    {
        try
        {
            var broken = Broken;
            Broken = false;
            if (!broken) return;

            var before = tie;
            tie = TieBreakerRule.AnnouncesTie(before, true);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Départage : résultat envoyé à tous sans la mention « égalité » (elle valait {before} avant que le Départage tranche).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Départage : mention « égalité » non retirée : {exception}");
        }
    }
}
