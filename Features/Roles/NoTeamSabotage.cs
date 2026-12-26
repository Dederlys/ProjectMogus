using System;
using AmongUs.GameOptions;
using HarmonyLib;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Un mort sans camp ne sabote pas. L'imposteur à qui le Voleur a pris son rôle meurt en fantôme
/// d'imposteur, et le jeu laisse le sabotage à tout fantôme d'imposteur : bouton « Saboter »,
/// carte de sabotage, portes. Ici, chez ce joueur : le bouton est caché et la carte de sabotage
/// devient la carte ordinaire ; chez l'hôte : un sabotage demandé par lui est refusé.
/// La décision suit <see cref="NeutralGhostRules.CanSabotage"/>.
/// </summary>
[HarmonyPatch]
public static class NoTeamSabotage
{
    private static bool _buttonLogged;
    private static bool _mapLogged;
    private static bool _refusalLogged;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _buttonLogged = false;
        _mapLogged = false;
        _refusalLogged = false;
    }

    // Le jeu affiche le bouton « Saboter » à tout rôle d'imposteur, fantôme compris, chaque fois
    // qu'il remet les boutons à l'écran (mort, sortie de réunion, carte refermée).
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.SetHudActive), typeof(PlayerControl), typeof(RoleBehaviour), typeof(bool))]
    public static void AfterSetHudActive(HudManager __instance, PlayerControl localPlayer)
    {
        var data = localPlayer != null ? localPlayer.Data : null;
        if (data != null) HideButton(__instance, data, data.IsDead);
    }

    // Le joueur local reçoit son rôle de fantôme : le bouton part tout de suite, sans attendre
    // que le jeu remette les boutons à l'écran.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    public static void AfterSetRole(PlayerControl targetPlayer, RoleTypes roleType)
    {
        if (targetPlayer == null || targetPlayer != PlayerControl.LocalPlayer || targetPlayer.Data == null) return;
        if (!RoleManager.IsGhostRole(roleType)) return;

        HideButton(HudManager.Instance, targetPlayer.Data, isDead: true);
    }

    // La carte de sabotage, quel que soit ce qui l'ouvre : ce joueur voit la carte ordinaire à la
    // place, sans les boutons de sabotage ni de portes. C'est ce qui empêche vraiment le sabotage ;
    // le bouton caché n'est que l'affichage.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.ShowSabotageMap))]
    public static bool BeforeSabotageMap(MapBehaviour __instance)
    {
        var data = PlayerControl.LocalPlayer != null ? PlayerControl.LocalPlayer.Data : null;
        if (data == null || Allowed(data, data.IsDead)) return true;

        if (!_mapLogged)
        {
            _mapLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Mort sans camp : carte de sabotage refusée à {data.PlayerName} (son rôle a été pris par le Voleur, il n'est plus du camp des imposteurs) ; carte ordinaire ouverte à la place.");
        }

        __instance.ShowNormalMap();
        return false;
    }

    // Chez l'hôte, qui lance les sabotages pour tous : la demande d'un mort sans camp est refusée,
    // même si son jeu l'a laissée partir.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(SabotageSystemType), nameof(SabotageSystemType.UpdateSystem))]
    public static bool BeforeSabotage(PlayerControl player)
    {
        try
        {
            var data = player != null ? player.Data : null;
            if (data == null || Allowed(data, data.IsDead)) return true;

            if (!_refusalLogged)
            {
                _refusalLogged = true;
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Mort sans camp : sabotage demandé par {data.PlayerName} refusé par l'hôte (son rôle a été pris par le Voleur, il n'est plus du camp des imposteurs).");
            }

            return false;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Mort sans camp : contrôle du sabotage abandonné, sabotage laissé au jeu : {exception}");
            return true;
        }
    }

    private static bool Allowed(NetworkedPlayerInfo data, bool isDead) =>
        NeutralGhostRules.CanSabotage(isDead, NeutralGhosts.HasNoTeam(data.PlayerId));

    private static void HideButton(HudManager? hud, NetworkedPlayerInfo data, bool isDead)
    {
        try
        {
            if (hud == null || hud.SabotageButton == null || Allowed(data, isDead)) return;

            var button = hud.SabotageButton.gameObject;
            if (!button.activeSelf) return;

            button.SetActive(false);
            if (_buttonLogged) return;

            _buttonLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Mort sans camp : bouton « Saboter » caché à {data.PlayerName} (son rôle a été pris par le Voleur ; le jeu le laisse à tout fantôme d'imposteur) ; " +
                "la carte de sabotage lui est fermée aussi.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Mort sans camp : bouton « Saboter » non caché : {exception}");
        }
    }
}
