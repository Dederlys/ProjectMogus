using HarmonyLib;
using InnerNet;

namespace ProjetMogus.Features.Online;

/// <summary>
/// Annonce ProjetMogus au serveur quand l'hôte crée une partie en ligne. Le jeu fait l'envoi
/// lui-même (message HostModdedGame) dès que CurrentModRegistration contient un identifiant ;
/// HostGame est le seul endroit où il le lit pour créer une partie. Seul l'hôte est concerné.
/// https://github.com/Innersloth-LLC/AmongUsModdingInformation
/// </summary>
[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.HostGame))]
public static class ModRegistrationPatch
{
    public static void Prefix(InnerNetClient __instance, out string? __state)
    {
        __state = CurrentModRegistration.ModRegistrationGuidString;
        var mode = __instance.NetworkMode;
        var registration = ModRegistrationRules.Decide(mode == NetworkModes.OnlineGame, __state);
        CurrentModRegistration.ModRegistrationGuidString = registration.Guid;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Création de partie ({mode}) : {registration.Why}{(registration.Guid.Length > 0 ? $" ({registration.Guid})" : string.Empty)}.");
    }

    // Remis en place après l'envoi : la recherche de parties publiques lit la même valeur.
    public static void Postfix(string? __state) =>
        CurrentModRegistration.ModRegistrationGuidString = __state ?? string.Empty;
}
