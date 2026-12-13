using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.Roles;
using ProjetMogus.Features.Roles.Guesser;
using ProjetMogus.Features.TestPlayers;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>
/// Le couple d'Amoureux de la partie, connu de tous les joueurs. L'hôte le tire avant les
/// modificateurs et l'annonce à tous au début de la première manche (message Reactor) ; ensuite chaque joueur applique les
/// mêmes règles (<see cref="LoversRules"/>) : cœurs à côté des pseudos pour le couple et les
/// fantômes, mort liée si le réglage le dit. L'hôte seul surveille la victoire du couple et
/// retient la victoire des imposteurs par le nombre quand un amoureux est imposteur.
/// </summary>
[RegisterEventContainer]
[HarmonyPatch]
public static class LoversState
{
    /// <summary>Rose des Amoureux (celui de Better Other Roles).</summary>
    public static readonly Color Color = new Color32(232, 57, 185, 255);

    private const string Heart = " <color=#E839B9>♥</color>";

    private static readonly System.Random Dice = new();
    private static readonly HudLine Line = new("ProjetMogusLoversText", Color, -1.5f);

    private static byte? _first;
    private static byte? _second;
    // Chez l'hôte, entre le tirage et l'annonce ; refait à chaque partie.
    private static (byte First, byte Second)? _drawnCouple;
    private static bool _drawn;
    private static bool _winTriggered;
    private static bool _blockLogged;
    private static bool _failed;
    private static float _nextCheck;

    private static LoversOptions Options => OptionGroupSingleton<LoversOptions>.Instance;

    /// <summary>Vrai si ce joueur est l'un des deux amoureux.</summary>
    public static bool IsLover(byte playerId) => LoversRules.PartnerOf(_first, _second, playerId).HasValue;

    /// <summary>Partenaire de ce joueur, ou nul s'il n'est pas amoureux.</summary>
    public static byte? PartnerOf(byte playerId)
    {
        var partner = LoversRules.PartnerOf(_first, _second, playerId);
        return partner.HasValue ? (byte)partner.Value : null;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _first = null;
        _second = null;
        _winTriggered = false;
        _blockLogged = false;
        _failed = false;
        LoversGameOver.WinnerIds.Clear();
    }

    // --- Tirage du couple, chez l'hôte : avant les modificateurs, annoncé à la première manche ---

    /// <summary>Hôte : vrai si ce joueur est du couple tiré pour cette partie, pas encore annoncé.</summary>
    public static bool IsDrawnLover(byte playerId) =>
        _drawnCouple.HasValue && (_drawnCouple.Value.First == playerId || _drawnCouple.Value.Second == playerId);

    /// <summary>
    /// Hôte : tire le couple de la partie. Appelé une fois les rôles donnés et avant le tirage
    /// des modificateurs (<see cref="OneModifier"/>) : un amoureux n'en reçoit pas d'autre.
    /// </summary>
    public static void DrawCouple()
    {
        _drawnCouple = null;
        _drawn = false;
        try
        {
            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

            _drawn = true;
            var host = PlayerControl.LocalPlayer;
            var crew = new List<int>();
            var impostors = new List<int>();
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == null || player.Data == null || player.Data.IsDead || player.Data.Disconnected) continue;

                var role = player.Data.Role;
                if (role != null && role.IsImpostor) impostors.Add(player.PlayerId);
                else if (!IsNeutral(player)) crew.Add(player.PlayerId);
            }

            // Outil de test : l'hôte est l'un des deux amoureux, quels que soient le nombre et la chance réglés.
            var forceHost = OptionGroupSingleton<TestPlayerOptions>.Instance.HostIsLover && host != null;
            var couples = (int)Options.Amount;
            var chance = (int)Options.Chance;
            var impostorChance = (int)Options.ImpostorChance;
            var couple = LoversRules.Draw(crew, impostors, couples, chance, impostorChance, forceHost ? host!.PlayerId : null, () => Dice.Next(1, 101), count => Dice.Next(count));
            if (!couple.HasValue)
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Amoureux : pas de couple dans cette partie (nombre de couples {couples}, chance {chance} %, {crew.Count} équipier(s) et {impostors.Count} imposteur(s) possibles ; les neutres sont écartés).");
                return;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Amoureux : hôte, couple tiré (chance {chance} %, imposteur dans le couple {impostorChance} %" +
                (forceHost ? ", hôte imposé par l'outil de test" : string.Empty) + ") ; annonce à tous au début de la manche.");
            _drawnCouple = ((byte)couple.Value.First, (byte)couple.Value.Second);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : tirage du couple impossible : {exception}");
        }
    }

    [RegisterEvent]
    public static void OnRoundStart(RoundStartEvent e)
    {
        try
        {
            if (!e.TriggeredByIntro || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

            // Si MiraAPI n'a pas distribué de modificateurs, le couple n'est pas encore tiré.
            if (!_drawn) DrawCouple();
            var couple = _drawnCouple;
            _drawnCouple = null;
            _drawn = false;

            var host = PlayerControl.LocalPlayer;
            if (!couple.HasValue || host == null) return;

            var first = PlayerById(couple.Value.First);
            var second = PlayerById(couple.Value.Second);
            if (first == null || second == null || !IsAlive(first) || !IsAlive(second))
            {
                ProjetMogusPlugin.Logger.LogInfo("Amoureux : un des deux joueurs tirés a quitté la partie avant la première manche ; pas de couple.");
                return;
            }

            host.RpcSetLovers(couple.Value.First, couple.Value.Second);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : couple non annoncé : {exception}");
        }
    }

    /// <summary>L'hôte annonce le couple de la partie à tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.LoversSet)]
    public static void RpcSetLovers(this PlayerControl host, byte first, byte second)
    {
        _first = first;
        _second = second;
        var local = PlayerControl.LocalPlayer;
        var mine = local != null ? PartnerOf(local.PlayerId) : null;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Amoureux : le couple est {NameOf(first)} et {NameOf(second)}" +
            (mine.HasValue ? $" ; le joueur local est amoureux de {NameOf(mine.Value)}." : " ; le joueur local n'en fait pas partie (cœurs cachés tant qu'il est vivant)."));
    }

    // --- Mort liée ----------------------------------------------------------------------------

    // Chez chaque joueur, à la mort d'un amoureux (meurtre, vote, devinette) : son partenaire
    // meurt aussi si le réglage le dit. Hors réunion il laisse un corps ; en réunion ou
    // pendant une élimination, il meurt sans corps.
    [RegisterEvent]
    public static void OnPlayerDeath(PlayerDeathEvent e)
    {
        try
        {
            var dead = e.Player;
            if (dead == null) return;

            var partnerId = PartnerOf(dead.PlayerId);
            if (!partnerId.HasValue) return;

            var partner = PlayerById(partnerId.Value);
            var alive = partner != null && partner.Data != null && !partner.Data.IsDead;
            if (!LoversRules.PartnerDiesToo(Options.BothDie, alive))
            {
                if (alive) ProjetMogusPlugin.Logger.LogInfo($"Amoureux : {NameOf(dead.PlayerId)} est mort ; {NameOf(partnerId.Value)} survit (réglage « les deux meurent » coupé).");
                return;
            }

            var inMeeting = MeetingHud.Instance != null || ExileController.Instance != null;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Amoureux : {NameOf(dead.PlayerId)} est mort, {NameOf(partnerId.Value)} meurt avec lui (réglage « les deux meurent »), " +
                (inMeeting ? "sans corps (réunion ou élimination en cours)." : "en laissant un corps."));

            // Pour le résumé de fin de partie : noté avant la mort, qui passe par un meurtre ou une élimination.
            GameSummary.DeathLog.Note(partnerId.Value, GameSummary.DeathCause.Grief, dead.PlayerId);
            if (inMeeting) GuesserMeeting.KillInMeeting(partner!);
            else CustomMurderRpc.CustomMurder(partner!, partner!, MurderResultFlags.Succeeded, false, true, false, false, false);

            // Chez celui qui meurt de chagrin seulement : son personnage pleure, le cœur se brise, il tombe.
            if (GriefRules.Plays(partner!.AmOwner)) GriefOverlay.Play(partner.Data, NameOf(dead.PlayerId));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : mort liée non appliquée : {exception}");
        }
    }

    // --- Affichage, et victoire surveillée par l'hôte -------------------------------------------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || ShipStatus.Instance == null || !_first.HasValue || !_second.HasValue)
            {
                Line.Hide();
                return;
            }

            var mine = PartnerOf(local.PlayerId);
            if (LoversRules.SeesHearts(mine.HasValue, local.Data.IsDead)) ShowHearts();

            if (mine.HasValue && !local.Data.IsDead && MeetingHud.Instance == null)
            {
                Line.Show(TextKeys.LoversHud, NameOf(mine.Value), static (text, name) => text.Replace("%name%", name));
            }
            else
            {
                Line.Hide();
            }

            if (Time.time < _nextCheck) return;

            _nextCheck = Time.time + 0.5f;
            CheckWin();
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Amoureux : affichage et suivi abandonnés pour cette partie : {exception}");
        }
    }

    // Un cœur après le pseudo des deux amoureux, en jeu et en réunion ; remis si le jeu réécrit le pseudo.
    private static void ShowHearts()
    {
        ShowHeart(_first!.Value);
        ShowHeart(_second!.Value);

        var meeting = MeetingHud.Instance;
        if (meeting == null) return;

        foreach (var area in meeting.playerStates)
        {
            if (area == null || area.NameText == null) continue;

            byte id = area.PlayerId;
            if (IsLover(id) && !area.NameText.text.Contains("♥")) area.NameText.text += Heart;
        }
    }

    private static void ShowHeart(byte playerId)
    {
        var player = PlayerById(playerId);
        var name = player != null && player.cosmetics != null ? player.cosmetics.nameText : null;
        if (name != null && !name.text.Contains("♥")) name.text += Heart;
    }

    // Hôte seul, hors réunion : le couple vivant gagne seul à trois joueurs vivants ou moins.
    private static void CheckWin()
    {
        if (_winTriggered || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;
        if (MeetingHud.Instance != null || ExileController.Instance != null) return;

        var first = PlayerById(_first!.Value);
        var second = PlayerById(_second!.Value);
        if (first == null || second == null || first.Data == null || second.Data == null) return;

        var alive = 0;
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.Data != null && !player.Data.IsDead && !player.Data.Disconnected) alive++;
        }

        if (!LoversRules.WinAlone(IsAlive(first) && IsAlive(second), alive)) return;

        _winTriggered = true;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Amoureux : hôte, {NameOf(_first.Value)} et {NameOf(_second.Value)} sont vivants et il reste {alive} joueur(s) vivant(s) ; ils gagnent seuls, annonce de la fin de partie.");
        CustomGameOver.Trigger<LoversGameOver>(new[] { first.Data, second.Data });
    }

    // Hôte : la victoire des imposteurs par le nombre attend, tant qu'un imposteur amoureux
    // est vivant avec son partenaire (le couple gagnera seul, ou l'un des deux mourra).
    [RegisterEvent]
    public static void OnBeforeGameEnd(BeforeGameEndEvent e)
    {
        try
        {
            if (!_first.HasValue || !_second.HasValue) return;

            var first = PlayerById(_first.Value);
            var second = PlayerById(_second.Value);
            if (first == null || second == null) return;

            var byNumbers = e.Reason == GameOverReason.ImpostorsByKill || e.Reason == GameOverReason.ImpostorsByVote;
            var hasImpostor = IsImpostor(first) || IsImpostor(second);
            if (!LoversRules.BlocksImpostorWin(byNumbers, hasImpostor, IsAlive(first) && IsAlive(second))) return;

            e.Cancel();
            if (_blockLogged) return;

            _blockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                "Amoureux : victoire des imposteurs par le nombre retenue, un imposteur amoureux est vivant avec son partenaire ; la partie continue.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : fin de partie non examinée : {exception}");
        }
    }

    // En tout dernier, après MiraAPI : la liste des gagnants est celle annoncée par l'hôte.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void AfterGameEnd(EndGameResult endGameResult)
    {
        try
        {
            if (endGameResult == null || endGameResult.GameOverReason != CustomGameOver.GameOverReason<LoversGameOver>()) return;

            var winners = EndGameResult.CachedWinners;
            var before = winners.Count;
            winners.Clear();
            var names = new List<string>();
            foreach (var id in LoversGameOver.WinnerIds)
            {
                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
                if (info == null) continue;

                winners.Add(new CachedPlayerData(info));
                names.Add(info.PlayerName);
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Amoureux : écran de fin, gagnants ({before} d'après les rôles) fixés à : " +
                (names.Count > 0 ? string.Join(", ", names) : "personne (gagnants introuvables)") + ".");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : liste des gagnants non corrigée : {exception}");
        }
    }

    // --- Aides --------------------------------------------------------------------------------

    private static bool IsNeutral(PlayerControl player) =>
        CustomRoleManager.GetCustomRoleBehaviour(player.Data.RoleType, out var custom)
        && custom != null
        && custom.Team == ModdedRoleTeams.Custom;

    private static bool IsImpostor(PlayerControl player)
    {
        var role = player.Data != null ? player.Data.Role : null;
        return role != null && role.IsImpostor;
    }

    private static bool IsAlive(PlayerControl player) =>
        player.Data != null && !player.Data.IsDead && !player.Data.Disconnected;

    private static PlayerControl? PlayerById(byte id)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return info != null ? info.Object : null;
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }
}
