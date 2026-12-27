using System;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Morphling;

/// <summary>
/// L'apparence empruntée du Morphling, chez tous les joueurs : à l'annonce (message Reactor),
/// il reçoit la tenue complète de sa cible par le mécanisme du jeu pour les changements de
/// forme (tenue « Shapeshifted »), et chacun la lui retire à la fin de la durée réglée, à sa
/// mort ou quand une réunion commence. Les décisions suivent <see cref="MorphlingRules"/>.
/// </summary>
[HarmonyPatch]
public static class MorphlingState
{
    private const byte None = 255;

    private static readonly HudLine Line = new("ProjetMogusMorphlingLine", MorphlingRole.Color);

    // Morph en cours, connu de tous : qui, sous l'apparence de qui, jusqu'à quand.
    private static byte _morphling = None;
    private static byte _target = None;
    private static float _until;
    private static bool _failed;

    private static MorphlingOptions Options => OptionGroupSingleton<MorphlingOptions>.Instance;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _morphling = None;
        _target = None;
        _until = 0f;
        _failed = false;
    }

    // La partie finit pendant un morph : la vraie apparence est rendue avant l'écran de fin, tant
    // que le numéro désigne encore le Morphling.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void BeforeGameEnd() => ResetLook("la partie est finie");

    /// <summary>Le Morphling prend l'apparence de ce joueur, chez tous, pour la durée réglée.</summary>
    [MethodRpc((uint)ModRpc.MorphlingMorph)]
    public static void RpcMorphlingMorph(this PlayerControl morphling, byte targetId)
    {
        try
        {
            var target = InfoOf(targetId);
            var alive = morphling.Data != null && !morphling.Data.IsDead;
            if (!MorphlingRules.AcceptsMorph(MorphlingRole.Is(morphling.Data), alive, target != null, MeetingHud.Instance != null))
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Morphling : changement d'apparence de {NameOf(morphling.PlayerId)} refusé (pas le Morphling vivant, cible inconnue, ou réunion en cours).");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("morphling_morph", morphling, targetId);

            // Tenue de base de la cible : pseudo, couleur, chapeau, visière, tenue, animal.
            morphling.RawSetOutfit(target!.DefaultOutfit, PlayerOutfitType.Shapeshifted);
            _morphling = morphling.PlayerId;
            _target = targetId;
            _until = Time.time + Options.Duration;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Morphling : {NameOf(morphling.PlayerId)} prend l'apparence de {target.PlayerName} pour {Options.Duration:0.#} s.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Morphling : apparence non appliquée : {exception}");
        }
    }

    // Chez tous : fin de l'apparence empruntée. Chez le Morphling : rappel de l'échantillon ou du morph.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        // Hors partie (salon, écran de fin) : le morph de la partie finie est oublié sans toucher à
        // personne. Les numéros de joueur ont changé : rendre « sa vraie apparence » au numéro
        // gardé viserait un autre joueur (revue du 26 décembre 2026).
        if (ShipStatus.Instance == null && _morphling != None)
        {
            _morphling = None;
            _target = None;
            _until = 0f;
        }

        // Fin du morph, chez tous : à part du rappel à l'écran et avant son test d'abandon. Sous ce
        // test, un morph pris après une erreur d'affichage ne finissait plus à l'heure (seulement
        // à la réunion, au meurtre ou en fin de partie).
        if (_morphling != None)
        {
            try
            {
                var info = InfoOf(_morphling);
                var alive = info != null && !info.IsDead && !info.Disconnected;
                var left = _until - Time.time;
                if (MorphlingRules.MorphEnds(left, alive, MeetingHud.Instance != null))
                {
                    ResetLook(left <= 0f ? "durée écoulée" : (alive ? "une réunion commence" : "le Morphling est mort"));
                }
            }
            catch (Exception exception)
            {
                // Pas répété : ResetLook oublie le morph avant de toucher au joueur.
                ProjetMogusPlugin.Logger.LogError($"Morphling : fin de l'apparence empruntée non contrôlée ; elle est rendue tout de suite : {exception}");
                ResetLook("contrôle de la durée en échec");
            }
        }

        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var isMorphling = local != null && local.Data != null && ShipStatus.Instance != null
                && !local.Data.IsDead && MorphlingRole.Is(local.Data) && MeetingHud.Instance == null;
            if (!isMorphling)
            {
                Line.Hide();
                return;
            }

            var sample = MorphlingButton.SampleName;
            if (_morphling == local!.PlayerId)
            {
                Line.Show(TextKeys.MorphlingHudMorph, (Name: NameOf(_target), Seconds: Mathf.CeilToInt(Mathf.Max(0f, _until - Time.time))),
                    static (text, values) => text.Replace("%name%", values.Name).Replace("%seconds%", values.Seconds.ToString()));
            }
            else if (sample != null)
            {
                Line.Show(TextKeys.MorphlingHudSample, sample, static (text, name) => text.Replace("%name%", name));
            }
            else
            {
                Line.Hide();
            }
        }
        catch (Exception exception)
        {
            // Une seule ligne au journal : le rappel à l'écran s'arrête, le morph en cours finit à l'heure.
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Morphling : rappel à l'écran abandonné pour cette partie (les morphs finissent toujours à l'heure) : {exception}");
            try
            {
                Line.Hide();
            }
            catch (Exception inner)
            {
                ProjetMogusPlugin.Logger.LogError($"Morphling : ligne du rappel non retirée : {inner}");
            }
        }
    }

    // Le Morphling tué sous une apparence empruntée la rend avant que son corps apparaisse.
    // Le bouton Tuer et les meurtres du mod passent par le meurtre de MiraAPI, qui n'appelle
    // pas PlayerControl.MurderPlayer : les deux chemins sont suivis (même raison que DeathLog).
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MiraAPI.Networking.CustomMurderRpc), nameof(MiraAPI.Networking.CustomMurderRpc.CustomMurder), typeof(PlayerControl), typeof(PlayerControl),
        typeof(MurderResultFlags), typeof(bool), typeof(bool), typeof(bool), typeof(bool), typeof(bool))]
    public static void BeforeModMurder(PlayerControl target, MurderResultFlags resultFlags) => BeforeMurder(target, resultFlags);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
    public static void BeforeMurder(PlayerControl target, MurderResultFlags resultFlags)
    {
        if (target == null || _morphling == None || target.PlayerId != _morphling) return;
        if ((resultFlags & MurderResultFlags.Succeeded) == 0) return;

        ResetLook("le Morphling est tué");
    }

    private static void ResetLook(string why)
    {
        if (_morphling == None) return;

        var id = _morphling;
        _morphling = None;
        _target = None;
        try
        {
            var info = InfoOf(id);
            var player = info != null ? info.Object : null;
            if (player != null && player.Data != null && player.CurrentOutfitType == PlayerOutfitType.Shapeshifted)
            {
                player.RawSetOutfit(player.Data.DefaultOutfit, PlayerOutfitType.Default);
            }

            ProjetMogusPlugin.Logger.LogInfo($"Morphling : {NameOf(id)} retrouve sa vraie apparence ({why}).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Morphling : vraie apparence non rendue : {exception}");
        }
    }

    private static bool IsLocalMorphling()
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && local.Data != null && MorphlingRole.Is(local.Data);
    }

    private static NetworkedPlayerInfo? InfoOf(byte id) =>
        GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;

    private static string NameOf(byte playerId)
    {
        var info = InfoOf(playerId);
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Une réunion commence : chacun retrouve sa vraie apparence, le bouton se libère.
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e)
        {
            ResetLook("une réunion commence");
            if (IsLocalMorphling()) CustomButtonSingleton<MorphlingButton>.Instance.StopForMeeting();
        }

        // Fin de réunion : l'échantillon est perdu, le délai repart.
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e)
        {
            if (IsLocalMorphling()) CustomButtonSingleton<MorphlingButton>.Instance.ResetAfterMeeting();
        }
    }
}
