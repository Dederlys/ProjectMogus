using System;
using AmongUs.Data;
using AmongUs.QuickChat;
using HarmonyLib;
using InnerNet;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>
/// Discussion du couple : pendant les manches, les deux amoureux vivants ont le bouton de
/// discussion du jeu et s'écrivent sans que les autres vivants le voient ; les fantômes lisent.
/// Les décisions suivent <see cref="LoversRules"/>.
/// </summary>
/// <remarks>
/// Un message ordinaire du jeu part à tous les joueurs, et s'afficherait chez eux. Ceux du couple
/// passent donc par un message à part (Reactor), que chaque joueur n'affiche que s'il en a le
/// droit : même reçu une fois la réunion commencée, il reste privé.
/// </remarks>
[HarmonyPatch]
public static class LoversChat
{
    internal const string Mark = "♥ ";

    // Vrai tant que c'est nous qui montrons la discussion (le jeu la cache aux vivants en manche).
    private static bool _shown;
    private static bool _failed;

    // L'introduction n'est pas encore la manche : le couple est connu avant elle, mais la
    // discussion ne s'ouvre qu'une fois les joueurs en jeu.
    private static bool InRound =>
        ShipStatus.Instance != null && MeetingHud.Instance == null && ExileController.Instance == null && !IntroScreen.IsShowing;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _shown = false;
        _failed = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate(HudManager __instance)
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || __instance.Chat == null) return;

            // En réunion, dans le salon et chez un fantôme, c'est le jeu qui gère la discussion.
            if (!InRound || local.Data.IsDead)
            {
                _shown = false;
                return;
            }

            var chat = __instance.Chat;
            if (IsOpenFor(local))
            {
                // Les caméras de Polus cachent la discussion : on attend que le joueur les quitte.
                if (chat.gameObject.activeSelf || Minigame.Instance != null) return;

                chat.SetVisible(true);
                if (!_shown) ProjetMogusPlugin.Logger.LogInfo("Amoureux : discussion du couple ouverte (manche en cours, les deux amoureux sont vivants).");
                _shown = true;
            }
            else if (_shown)
            {
                _shown = false;
                chat.SetVisible(false);
                ProjetMogusPlugin.Logger.LogInfo("Amoureux : discussion du couple fermée (partenaire mort ou parti, ou réglage coupé).");
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Amoureux : bouton de discussion du couple abandonné pour cette partie : {exception}");
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSendChat))]
    public static bool BeforeSendChat(PlayerControl __instance, string chatText, ref bool __result) =>
        SendsToEveryone(__instance, () => chatText, false, ref __result);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSendQuickChat))]
    public static bool BeforeSendQuickChat(PlayerControl __instance, QuickChatPhraseBuilderResult data, ref bool __result) =>
        SendsToEveryone(__instance, () => data != null && data.IsValid() ? data.ToChatText() : null, true, ref __result);

    /// <summary>Un amoureux écrit à son partenaire ; affiché chez le couple et les fantômes seulement.</summary>
    [MethodRpc((uint)ModRpc.LoversChat)]
    public static void RpcLoversChat(this PlayerControl sender, string text, bool quickChat)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            var clean = LoversRules.CleanMessage(text);
            if (clean == null || local == null || local.Data == null || !HudManager.InstanceExists) return;

            if (!LoversState.IsLover(sender.PlayerId) || sender.Data == null || sender.Data.IsDead)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Amoureux : message du joueur {sender.PlayerId} ignoré (pas un amoureux vivant).");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("lovers_message", sender, null, ("length", clean.Length));

            var quickOnly = DataManager.Settings.Multiplayer.ChatMode == QuickChatModes.QuickChatOnly;
            if (!LoversRules.ReadsMessage(sender.PlayerId == local.PlayerId, LoversState.IsLover(local.PlayerId), local.Data.IsDead, quickOnly, quickChat)) return;

            // Le texte n'est pas écrit dans le journal : c'est une conversation privée.
            HudManager.Instance.Chat.AddChat(sender, Mark + clean, true);
            ProjetMogusPlugin.Logger.LogInfo($"Amoureux : message du couple, de {sender.Data.PlayerName}, affiché ({clean.Length} caractère(s)).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : message du couple non affiché : {exception}");
        }
    }

    // Rend vrai si le jeu doit envoyer le message lui-même, à tous.
    private static bool SendsToEveryone(PlayerControl sender, Func<string?> read, bool quickChat, ref bool result)
    {
        var route = LoversMessage.Everyone;
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || sender == null || sender.PlayerId != local.PlayerId) return true;

            route = LoversRules.Route(IsOpenFor(local), LoversState.IsLover(local.PlayerId), !local.Data.IsDead, InRound);
            if (route == LoversMessage.Everyone) return true;

            var text = route == LoversMessage.Couple ? LoversRules.CleanMessage(read()) : null;
            result = text != null;
            if (text != null) local.RpcLoversChat(text, quickChat);
            else if (route == LoversMessage.Dropped) ProjetMogusPlugin.Logger.LogInfo("Amoureux : message abandonné, la discussion du couple vient de se fermer ; il serait parti à tous.");
            return false;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : message non envoyé : {exception}");
            // Un message privé ne part jamais à tous à cause d'une erreur.
            result = false;
            return route == LoversMessage.Everyone;
        }
    }

    private static bool IsOpenFor(PlayerControl local)
    {
        var partnerId = LoversState.PartnerOf(local.PlayerId);
        if (!partnerId.HasValue) return false;

        var partner = GameData.Instance != null ? GameData.Instance.GetPlayerById(partnerId.Value) : null;
        var bothAlive = !local.Data.IsDead && partner != null && !partner.IsDead && !partner.Disconnected;
        return LoversRules.ChatOpen(OptionGroupSingleton<LoversOptions>.Instance.Chat, true, bothAlive, InRound);
    }
}
