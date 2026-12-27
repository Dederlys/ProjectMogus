using System;
using System.Collections;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Medic;
using ProjetMogus.Features.TestPlayers;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>
/// Le Devin en réunion. Chez lui : un bouton cible à côté de chaque joueur qu'il peut viser,
/// qui ouvre la fenêtre de choix du rôle (<see cref="GuessRoleMenu"/>), puis le tir. Chez tous
/// les joueurs (message Reactor) : la mort du perdant de la devinette, en pleine réunion, et
/// la mise à jour du vote. Les décisions suivent <see cref="GuesserRules"/>.
/// </summary>
[HarmonyPatch]
public static class GuesserMeeting
{
    private const string ButtonName = "ProjetMogusGuessButton";

    private static readonly Dictionary<byte, GameObject> Buttons = new();

    // Chaque sorte de Devin a son réglage et son compteur de tirs (un joueur n'a qu'un rôle : seul le sien sert).
    private static int _evilShotsLeft;
    private static int _niceShotsLeft;
    private static bool _shotThisMeeting;
    private static float _nextRefresh;
    private static bool _failed;
    private static GuessRoleMenu? _menu;

    private static GuesserOptions Options => OptionGroupSingleton<GuesserOptions>.Instance;

    private static NiceGuesserOptions NiceOptions => OptionGroupSingleton<NiceGuesserOptions>.Instance;

    /// <summary>Vrai pendant qu'une mort par devinette est appliquée : ce n'est pas une élimination par vote.</summary>
    public static bool Killing { get; private set; }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _evilShotsLeft = GuesserRules.StartingShots((int)Options.Shots);
        _niceShotsLeft = GuesserRules.StartingShots((int)NiceOptions.Shots);
        _shotThisMeeting = false;
        _failed = false;
        _menu = null;
        Buttons.Clear();
        ProjetMogusPlugin.Logger.LogInfo(
            $"Devin : tirs pour cette partie : Devin maléfique {GuesserRules.ShotsText(_evilShotsLeft)} (réglage {(int)Options.Shots}), " +
            $"Devin gentil {GuesserRules.ShotsText(_niceShotsLeft)} (réglage {(int)NiceOptions.Shots}) ; un réglage à 0 s'affiche « ∞ » : sans limite.");
    }

    // --- Boutons en réunion, chez le Devin seul ----------------------------------------------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterMeetingStart(MeetingHud __instance)
    {
        _shotThisMeeting = false;
        _nextRefresh = 0f;
        _failed = false;
        // Une fenêtre fermée sans choix à la réunion d'avant a disparu avec elle.
        _menu = null;
        Buttons.Clear();

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.IsDead || KindOf(local.Data) == GuesserKind.None) return;

            var made = 0;
            foreach (var area in __instance.playerStates)
            {
                if (area == null) continue;

                byte id = area.PlayerId;
                if (!CanTarget(local, id)) continue;

                var button = MakeButton(area, id);
                if (button == null) continue;

                Buttons[id] = button;
                made++;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Devin : réunion ouverte, {made} bouton(s) cible posé(s) pour le {GuesserRules.Label(KindOf(local.Data))} ; tirs restants : {GuesserRules.ShotsText(ShotsLeft(KindOf(local.Data)))}, " +
                (Options.MultipleShots ? "plusieurs tirs par réunion permis" : "un seul tir par réunion") +
                (KindOf(local.Data) == GuesserKind.Evil
                    ? (Options.CanGuessImpostors ? " ; imposteurs visables (réglage, comme Better Other Roles)." : " ; imposteurs épargnés (réglage décoché).")
                    : "."));
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Devin : boutons cible non posés : {exception}");
        }
    }

    // Les boutons ne se montrent que quand le Devin peut tirer, sur une cible encore vivante.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    public static void AfterMeetingUpdate(MeetingHud __instance)
    {
        if (_failed || Buttons.Count == 0 || Time.time < _nextRefresh) return;

        _nextRefresh = Time.time + 0.25f;
        try
        {
            var local = PlayerControl.LocalPlayer;
            var canShoot = local != null && local.Data != null && CanShoot(local, __instance);
            foreach (var pair in Buttons)
            {
                if (pair.Value == null) continue;

                var show = canShoot && CanTarget(local!, pair.Key);
                if (pair.Value.activeSelf != show) pair.Value.SetActive(show);
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Devin : boutons cible abandonnés pour cette réunion : {exception}");
        }
    }

    // Copie du bouton « annuler » de la case du joueur, avec notre icône, à gauche du pseudo.
    private static GameObject? MakeButton(PlayerVoteArea area, byte targetId)
    {
        if (area.CancelButton == null) return null;

        var button = Object.Instantiate(area.CancelButton.gameObject, area.transform);
        button.name = ButtonName;
        button.transform.localPosition = new Vector3(-0.95f, 0.03f, -1.3f);

        var renderer = button.GetComponent<SpriteRenderer>();
        if (renderer != null) renderer.sprite = Visuals.GuessTarget.LoadAsset();

        var passive = button.GetComponent<PassiveButton>();
        if (passive == null)
        {
            Object.Destroy(button);
            return null;
        }

        passive.OnClick.RemoveAllListeners();
        passive.OnClick.AddListener((UnityEngine.Events.UnityAction)(Action)(() => OpenMenu(targetId)));
        button.SetActive(false);
        return button;
    }

    // --- Fenêtre de choix ---------------------------------------------------------------------

    private static void OpenMenu(byte targetId)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            var meeting = MeetingHud.Instance;
            if (local == null || meeting == null || !CanShoot(local, meeting) || !CanTarget(local, targetId)) return;

            var roles = ListRoles(local);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Devin : fenêtre de choix ouverte sur {NameOf(targetId)}, {roles.Count} rôle(s) possible(s).");

            var menu = GuessRoleMenu.Create();
            _menu = menu;
            menu.Open(roles, entry =>
            {
                menu.Close();
                _menu = null;
                ProjetMogusPlugin.Logger.LogInfo($"Devin : « {entry.Name} » choisi pour {NameOf(targetId)}, le tir part (pas de confirmation).");
                Shoot(targetId, entry);
            });
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Devin : fenêtre de choix non ouverte : {exception}");
        }
    }

    /// <summary>
    /// Rôles que le Devin peut annoncer : les rôles de base, et ceux qui peuvent apparaître
    /// dans cette partie d'après l'onglet Rôles (ou donnés par l'outil de test). Triés par nom.
    /// </summary>
    private static List<GuessEntry> ListRoles(PlayerControl guesser)
    {
        var entries = new List<GuessEntry>();
        var own = guesser.Data.RoleType;
        var forced = HostRolePatches.ForcedExactRoles();
        var vanilla = GameOptionsManager.Instance.CurrentGameOptions.RoleOptions;

        foreach (var role in RoleManager.Instance.AllRoles)
        {
            if (role == null) continue;

            var type = role.Role;
            var isBase = type == RoleTypes.Crewmate || type == RoleTypes.Impostor;
            int count;
            int chance;
            string name;
            Color color;
            if (CustomRoleManager.GetCustomRoleBehaviour(type, out var custom) && custom != null)
            {
                count = custom.GetCount() ?? 0;
                chance = custom.GetChance() ?? 0;
                name = custom.RoleName;
                color = custom.RoleColor;
            }
            else
            {
                count = isBase ? 0 : vanilla.GetNumPerGame(type);
                chance = isBase ? 0 : vanilla.GetChancePerGame(type);
                name = role.NiceName;
                color = role.TeamColor;
            }

            if (!GuesserRules.IsListed(type == own, RoleManager.IsGhostRole(type), isBase, count, chance, forced.Contains((int)type))) continue;

            entries.Add(new GuessEntry((int)type, name, color));
        }

        entries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        return entries;
    }

    // --- Tir ----------------------------------------------------------------------------------

    private static void Shoot(byte targetId, GuessEntry entry)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            var meeting = MeetingHud.Instance;
            var target = PlayerById(targetId);
            if (local == null || meeting == null || target == null || target.Data == null) return;
            if (!CanShoot(local, meeting) || !CanTarget(local, targetId))
            {
                ProjetMogusPlugin.Logger.LogInfo($"Devin : tir sur {NameOf(targetId)} abandonné (le vote est clos, la cible ou le Devin est mort, ou plus de tir).");
                return;
            }

            if (GuesserRules.ShieldBlocks(MedicShield.Protected == targetId, Options.IgnoreShield))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Devin : {NameOf(targetId)} est sous le bouclier du Médecin et le réglage ne permet pas de l'ignorer ; pas de devinette, aucun tir consommé.");
                local.RpcMedicShieldAttempt(targetId);
                return;
            }

            var kind = KindOf(local.Data);
            if (kind == GuesserKind.Nice) _niceShotsLeft = GuesserRules.AfterShot(_niceShotsLeft);
            else _evilShotsLeft = GuesserRules.AfterShot(_evilShotsLeft);
            _shotThisMeeting = true;
            _nextRefresh = 0f;

            var actual = (int)target.Data.RoleType;
            var outcome = GuesserRules.Resolve(entry.Role, actual);
            var dying = outcome == GuessOutcome.TargetDies ? target : local;
            if (Misc.FirstShieldState.Protects(targetId))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Devin : {NameOf(targetId)} porte le bouclier de début de partie, qui n'arrête pas la devinette (il n'arrête que les meurtres) ; la devinette suit son cours.");
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"{GuesserRules.Label(kind)} : annonce « {entry.Name} » pour {NameOf(targetId)} : {GuesserRules.Explain(outcome)} ; tirs restants : {GuesserRules.ShotsText(ShotsLeft(kind))}.");
            ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.GuesserGuess, targetId, (byte)outcome, (uint)entry.Role);
            local.RpcGuesserShot(dying.PlayerId, targetId);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Devin : tir non effectué : {exception}");
        }
    }

    /// <summary>Le Devin a tiré : ce joueur (sa cible, ou lui-même s'il s'est trompé) meurt chez tous.</summary>
    [MethodRpc((uint)ModRpc.GuesserShot)]
    public static void RpcGuesserShot(this PlayerControl guesser, byte dyingId, byte targetId)
    {
        try
        {
            var dying = PlayerById(dyingId);
            if (dying == null || dying.Data == null || dying.Data.IsDead) return;
            ProjetMogus.Journal.GameJournal.Action("guesser_shot", guesser, targetId, ("dies", dyingId), ("correct", dyingId == targetId));

            ProjetMogusPlugin.Logger.LogInfo(
                $"Devin : {NameOf(guesser.PlayerId)} a visé {NameOf(targetId)} ; " +
                (dyingId == targetId ? "il avait raison, la cible meurt." : "il s'est trompé, c'est lui qui meurt."));

            // Pour le résumé de fin de partie : noté avant la mort, qui passe par la fonction d'élimination.
            GameSummary.DeathLog.Note(
                dyingId,
                dyingId == targetId ? GameSummary.DeathCause.Guessed : GameSummary.DeathCause.WrongGuess,
                dyingId == targetId ? guesser.PlayerId : null);
            KillInMeeting(dying);

            // Le bruit d'un meurtre, chez tous : que la cible meure ou que le Devin se soit trompé (demande de l'utilisateur).
            if (Constants.ShouldPlaySfx() && SoundManager.Instance != null && dying.KillSfx != null)
            {
                SoundManager.Instance.PlaySound(dying.KillSfx, false, 0.8f, null);
            }

            if (!dying.AmOwner) return;

            // Chez le joueur qui meurt : la fenêtre ouverte se ferme, l'animation de mort se joue.
            if (_menu != null)
            {
                var menu = _menu;
                _menu = null;
                try
                {
                    menu.ForceClose();
                }
                catch (Exception exception)
                {
                    // Fenêtre déjà détruite : l'animation de mort se joue quand même.
                    ProjetMogusPlugin.Logger.LogWarning($"Devin : fenêtre de choix déjà fermée, rien à refermer : {exception.Message}");
                }
            }

            ShowDeathAnimation(guesser, dying);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Devin : mort par devinette non appliquée : {exception}");
        }
    }

    // À part de la mort elle-même : l'animation du jeu échoue parfois chez la victime (séance du
    // 19 décembre 2026 : 3 devinettes sur 5, et 2 meurtres ordinaires sur 29 passés par MiraAPI ;
    // déjà en 0.1.7). La mort est déjà appliquée ; l'erreur ne doit pas dire le contraire.
    // Cause probable trouvée le 25 décembre 2026 et traitée dans Fixes/RoleKillAnimationsFix ;
    // ce garde-fou reste tant que les essais ne l'ont pas confirmé.
    private static void ShowDeathAnimation(PlayerControl guesser, PlayerControl dying)
    {
        try
        {
            var hud = HudManager.Instance;
            if (hud != null && hud.KillOverlay != null && guesser.Data != null) hud.KillOverlay.ShowKillAnimation(guesser.Data, dying.Data);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning(
                "Devin : la mort est appliquée, mais l'animation de mort du jeu n'a pas pu se jouer chez le joueur qui meurt " +
                $"(erreur du jeu dans son choix d'animation) : {exception.Message}");
        }
    }

    /// <summary>
    /// Fait mourir un joueur sans corps, en réunion ou pendant une élimination (devinette du
    /// Devin, amoureux qui suit son partenaire). À appeler chez tous les joueurs.
    /// </summary>
    public static void KillInMeeting(PlayerControl dying)
    {
        // Même mort qu'une élimination, mais ce n'en est pas une (le Bouffon ne gagne pas).
        Killing = true;
        try
        {
            dying.Exiled();
        }
        finally
        {
            Killing = false;
        }

        UpdateMeeting(dying.PlayerId);
    }

    // Case du mort barrée ; tant que le vote est ouvert, les votes qui le visaient sont rendus
    // chez chaque joueur (MiraAPI tient les votes dans PlayerVoteData, chez tous), puis l'hôte
    // recompte (le vote peut être complet maintenant).
    private static void UpdateMeeting(byte dyingId)
    {
        var meeting = MeetingHud.Instance;
        if (meeting == null) return;

        // Vote clos (résultats, élimination en cours) : on ne touche plus aux votes.
        var votingOpen = meeting.state == MeetingHud.MeetingStates.NotVoted || meeting.state == MeetingHud.MeetingStates.Voted;
        var host = votingOpen && AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
        var returned = 0;
        foreach (var area in meeting.playerStates)
        {
            if (area == null) continue;

            byte id = area.PlayerId;
            if (id == dyingId)
            {
                area.SetDead(true);
                if (area.Overlay != null) area.Overlay.gameObject.SetActive(true);
                continue;
            }

            if (!votingOpen) continue;

            var voter = PlayerById(id);
            var data = voter != null ? voter.GetVoteData() : null;
            if (data == null || !data.VotedFor(dyingId)) continue;

            // Le vote est retiré du décompte de MiraAPI et le votant retrouve une voix.
            data.RemovePlayerVote(dyingId);
            data.IncreaseRemainingVotes(1);
            area.UnsetVote();
            returned++;

            if (voter!.AmOwner) ReopenVoting(meeting, area);
            if (host) meeting.RpcClearVote(area.PlayerId);
        }

        if (returned > 0)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Devin : {returned} vote(s) contre {NameOf(dyingId)} rendu(s) à leur auteur, qui peut revoter.");
        }

        if (!host) return;

        ProjetMogusPlugin.Logger.LogInfo("Devin : hôte, vote recompté après la mort en réunion.");
        meeting.CheckForEndVoting();
    }

    // Chez le votant dont le vote est rendu : les boutons de vote redeviennent utilisables.
    private static void ReopenVoting(MeetingHud meeting, PlayerVoteArea own)
    {
        if (own.ThumbsDown != null) own.ThumbsDown.enabled = false;
        foreach (var area in meeting.playerStates)
        {
            if (area != null) area.VoteComplete = false;
        }

        if (meeting.SkipVoteButton == null) return;

        meeting.SkipVoteButton.VoteComplete = false;
        meeting.SkipVoteButton.gameObject.SetActive(true);
    }

    // --- Aides --------------------------------------------------------------------------------

    private static bool CanShoot(PlayerControl local, MeetingHud meeting)
    {
        var votingOpen = meeting.state == MeetingHud.MeetingStates.NotVoted || meeting.state == MeetingHud.MeetingStates.Voted;
        var kind = KindOf(local.Data);
        return kind != GuesserKind.None
            && GuesserRules.CanShoot(!local.Data.IsDead, ShotsLeft(kind), _shotThisMeeting, Options.MultipleShots, votingOpen);
    }

    private static bool CanTarget(PlayerControl local, byte targetId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(targetId) : null;
        if (info == null || info.Disconnected) return false;

        // Le bouclier de début de partie n'arrête pas la devinette (décision de l'utilisateur,
        // 20 décembre 2026) : le protégé garde son bouton cible, comme tout autre joueur.

        var role = info.Role;
        return GuesserRules.CanTarget(KindOf(local.Data), !info.IsDead, targetId == local.PlayerId, role != null && role.IsImpostor, Options.CanGuessImpostors);
    }

    // Sorte de Devin de ce joueur : le maléfique et le gentil partagent les boutons, la fenêtre et les règles de tir.
    private static GuesserKind KindOf(NetworkedPlayerInfo? player) =>
        GuesserRules.KindOf(EvilGuesserRole.Is(player), NiceGuesserRole.Is(player));

    private static int ShotsLeft(GuesserKind kind) => kind == GuesserKind.Nice ? _niceShotsLeft : _evilShotsLeft;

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
