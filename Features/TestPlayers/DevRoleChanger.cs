using System;
using System.Collections;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Bait;
using ProjetMogus.Features.Roles.Bloody;
using ProjetMogus.Features.Roles.Chameleon;
using ProjetMogus.Features.Roles.Guesser;
using ProjetMogus.Features.Roles.TieBreaker;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Outil de développement « Rôle » : l'hôte d'une partie locale avec joueurs de test change de
/// rôle ou de modificateur en pleine partie. Le rôle change chez tous par un message Reactor,
/// comme le vol du Voleur (RoleManager.SetRole) ; chez l'hôte, l'interface est rafraîchie, les
/// boutons du nouveau rôle remis en délai entier et leurs utilisations remises au réglage. Les
/// modificateurs passent par les messages de MiraAPI (RpcAddModifier, RpcRemoveModifier). Les
/// décisions suivent <see cref="DevRoleRules"/>.
/// </summary>
/// <remarks>
/// Ce qui n'est pas refait : les compteurs propres à la partie, tenus par l'état de chaque rôle et
/// non par un bouton (tirs du Devin, échanges de l'Échangeur, corps mangés du Vautour, arrosés
/// du Pyromane, charges du Trappeur, menottes déjà posées par l'Adjoint, bouclier déjà posé par
/// le Médecin) : ils ne comptent que si l'hôte a déjà eu ce rôle et s'en est servi dans la partie.
/// </remarks>
[HarmonyPatch]
public static class DevRoleChanger
{
    private static readonly HudLine Line = new("ProjetMogusDevRoleLine", new Color32(255, 214, 102, 255), -1.4f);

    private const float LineSeconds = 4f;

    // Modificateurs du mod que l'outil sait ajouter et retirer (les Amoureux ne sont pas un
    // modificateur MiraAPI : laissés de côté).
    private static readonly ModifierChoice[] Modifiers =
    {
        new(TextKeys.ModifierBait, p => p.HasModifier<BaitModifier>(), p => p.RpcAddModifier<BaitModifier>(), p => p.RpcRemoveModifier<BaitModifier>()),
        new(TextKeys.ModifierTieBreaker, p => p.HasModifier<TieBreakerModifier>(), p => p.RpcAddModifier<TieBreakerModifier>(), p => p.RpcRemoveModifier<TieBreakerModifier>()),
        new(TextKeys.ModifierChameleon, p => p.HasModifier<ChameleonModifier>(), p => p.RpcAddModifier<ChameleonModifier>(), p => p.RpcRemoveModifier<ChameleonModifier>()),
        new(TextKeys.ModifierBloody, p => p.HasModifier<BloodyModifier>(), p => p.RpcAddModifier<BloodyModifier>(), p => p.RpcRemoveModifier<BloodyModifier>()),
    };

    private static DevRoleMenu? _menu;
    private static float _lineUntil;
    private static bool _hudDeferred;
    private static bool _failed;

    /// <summary>Vrai si le bouton « Rôle » s'affiche chez ce joueur.</summary>
    public static bool ButtonShown() =>
        DevRoleRules.ShowsButton(TestPlayerSpawner.IsLocalHost, ShipStatus.Instance != null, TestPlayerSpawner.HasTestPlayers());

    private static bool InMeeting => MeetingHud.Instance != null || ExileController.Instance != null;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _menu = null;
        _lineUntil = 0f;
        _hudDeferred = false;
        _failed = false;
        Line.Hide();
    }

    // ---- Fenêtre -----------------------------------------------------------------------------

    /// <summary>Clic sur le bouton « Rôle » : ouvre la liste, sauf si une autre fenêtre est ouverte.</summary>
    public static void OpenFromButton()
    {
        if (Minigame.Instance != null)
        {
            ProjetMogusPlugin.Logger.LogInfo("Outil « Rôle » : une fenêtre du jeu est déjà ouverte (tâche, caméras…) ; la fenêtre de l'outil attend qu'elle soit fermée.");
            return;
        }

        OpenMenu();
    }

    private static void OpenMenu()
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || !ButtonShown() || RoleManager.Instance == null) return;

            var choices = ListChoices(local);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Outil « Rôle » : fenêtre ouverte, {choices.Count} choix ; l'hôte est {RoleJournal.NameOf(local.Data.RoleType)}" +
                (local.Data.IsDead ? " (mort : seuls les modificateurs peuvent changer)." : "."));

            var menu = DevRoleMenu.Create();
            _menu = menu;
            menu.Open(choices, choice =>
            {
                try
                {
                    menu.Close();
                    _menu = null;
                    // La fenêtre finit de se fermer avant le changement.
                    Coroutines.Start(CoApply(choice));
                }
                catch (Exception exception)
                {
                    ProjetMogusPlugin.Logger.LogError($"Outil « Rôle » : choix non traité : {exception}");
                }
            });
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Outil « Rôle » : fenêtre non ouverte : {exception}");
        }
    }

    private static IEnumerator CoApply(DevChoice choice)
    {
        yield return new WaitForSeconds(0.3f);

        try
        {
            if (choice.Kind == DevChoiceKind.Role) RequestRole(choice);
            else if (choice.Kind == DevChoiceKind.Modifier) ToggleModifier(choice);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Outil « Rôle » : changement « {choice.Name} » non fait : {exception}");
        }
    }

    /// <summary>
    /// Rôles du mod (noms traduits, couleur du rôle) triés par nom, précédés de l'Équipier et de
    /// l'Imposteur du jeu de base ; puis les modificateurs du mod, marqués portés ou non.
    /// </summary>
    private static List<DevChoice> ListChoices(PlayerControl local)
    {
        var baseRoles = new List<DevChoice>();
        var modRoles = new List<DevChoice>();
        var seen = new HashSet<int>();
        var ours = typeof(DevRoleChanger).Assembly;

        foreach (var role in RoleManager.Instance.AllRoles)
        {
            if (role == null) continue;

            var type = role.Role;
            if (RoleManager.IsGhostRole(type) || !seen.Add((int)type)) continue;

            if (CustomRoleManager.GetCustomRoleBehaviour(type, out var custom) && custom != null)
            {
                if (custom.GetType().Assembly != ours) continue;

                modRoles.Add(new DevChoice(DevChoiceKind.Role, (int)type, -1, custom.RoleName, custom.RoleColor));
            }
            else if (type == RoleTypes.Crewmate || type == RoleTypes.Impostor)
            {
                baseRoles.Add(new DevChoice(DevChoiceKind.Role, (int)type, -1, RoleJournal.NameOf(type), role.TeamColor));
            }
        }

        baseRoles.Sort((a, b) => a.Role.CompareTo(b.Role));
        modRoles.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

        var choices = new List<DevChoice>(baseRoles);
        choices.AddRange(modRoles);
        for (var index = 0; index < Modifiers.Length; index++)
        {
            var worn = Modifiers[index].Has(local);
            var name = Texts.Get(Modifiers[index].NameKey);
            choices.Add(new DevChoice(
                DevChoiceKind.Modifier,
                -1,
                index,
                Texts.Format(worn ? TextKeys.DevModifierWorn : TextKeys.DevModifierNotWorn, ("%name%", name)),
                worn ? new Color32(120, 230, 120, 255) : Color.white));
        }

        return choices;
    }

    // ---- Rôle --------------------------------------------------------------------------------

    private static void RequestRole(DevChoice choice)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.Data == null) return;

        var type = (RoleTypes)choice.Role;
        var refusal = DevRoleRules.CheckRole(ButtonShown(), RoleKnown(type), InMeeting, !local.Data.IsDead);
        if (refusal != DevRoleRefusal.None)
        {
            ProjetMogusPlugin.Logger.LogWarning(
                $"Outil « Rôle » : l'hôte demande le rôle {choice.Name} (il est {RoleJournal.NameOf(local.Data.RoleType)}) : {DevRoleRules.Explain(refusal)}.");
            if (refusal == DevRoleRefusal.HostDead) ShowLine(Texts.Get(TextKeys.DevRoleRefusedDead));
            else if (refusal == DevRoleRefusal.Meeting) ShowLine(Texts.Get(TextKeys.DevRoleRefusedMeeting));
            return;
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Outil « Rôle » : l'hôte demande le rôle {choice.Name} (il est {RoleJournal.NameOf(local.Data.RoleType)}) ; annonce à tous.");
        local.RpcDevSetRole(choice.Role);
    }

    /// <summary>L'hôte d'une partie de test prend ce rôle, chez tous (outil de développement).</summary>
    [MethodRpc((uint)ModRpc.DevSetRole)]
    public static void RpcDevSetRole(this PlayerControl host, int roleType)
    {
        try
        {
            var type = (RoleTypes)roleType;
            var client = AmongUsClient.Instance;
            var senderIsHost = client != null && host.OwnerId == client.HostId;
            var alive = host.Data != null && !host.Data.IsDead && !host.Data.Disconnected;
            var running = ShipStatus.Instance != null && client != null && !client.IsGameOver;
            if (!DevRoleRules.AcceptsRole(senderIsHost, alive, RoleKnown(type), running) || RoleManager.Instance == null)
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Outil « Rôle » : changement de rôle de {NameOf(host)} vers {RoleJournal.NameOf(type)} refusé ici " +
                    $"({(!senderIsHost ? "il n'est pas l'hôte" : !alive ? "il est mort" : !running ? "pas de partie en cours" : "rôle inconnu")}).");
                return;
            }

            var before = host.Data!.RoleType;
            RoleManager.Instance.SetRole(host, type);
            var role = host.Data.Role;

            // La barre de l'équipage suit le nouveau rôle (ses tâches comptent ou non), chez tous.
            var data = GameData.Instance;
            if (data != null) data.RecomputeTaskCounts();
            ProjetMogusPlugin.Logger.LogInfo(
                $"Outil « Rôle » : {NameOf(host)} passe du rôle {RoleJournal.NameOf(before)} au rôle {RoleJournal.NameOf(type)} " +
                $"({(role != null && role.IsImpostor ? "imposteur" : "pas imposteur")} ; ses tâches comptent pour l'équipage : {(role != null && role.TasksCountTowardProgress ? "oui" : "non")} ; " +
                $"barre faites/total : {(data != null ? $"{data.CompletedTasks}/{data.TotalTasks}" : "?")}) ; outil de développement, partie de test.");

            NameColors.Refresh($"outil « Rôle », {NameOf(host)} devient {RoleJournal.NameOf(type)}");

            if (!host.AmOwner || host != PlayerControl.LocalPlayer) return;

            PrepareLocal(host, role);
            ShowLine(Texts.Format(TextKeys.DevRoleChanged, ("%name%", RoleJournal.NameOf(type))));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Outil « Rôle » : changement de rôle non appliqué : {exception}");
        }
    }

    // Chez l'hôte : comme au sortir d'une réunion (modèle du Voleur), boutons du nouveau rôle
    // affichés, délais en entier, utilisations limitées remises au réglage.
    private static void PrepareLocal(PlayerControl host, RoleBehaviour? role)
    {
        var hud = HudManager.Instance;
        if (hud != null && role != null)
        {
            if (GameHudVisible(hud) && !InMeeting)
            {
                hud.SetHudActive(host, role, true);
            }
            else
            {
                _hudDeferred = true;
                ProjetMogusPlugin.Logger.LogInfo("Outil « Rôle » : l'interface du jeu est cachée ; les boutons du nouveau rôle s'afficheront à son retour.");
            }
        }

        var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
        var kill = role != null && role.IsImpostor && options != null;
        if (kill) host.SetKillTimer(options!.GetFloat(FloatOptionNames.KillCooldown));

        var reset = new List<string>();
        foreach (var button in CustomButtonManager.Buttons)
        {
            if (button == null || role == null || button is DevRoleButton || button is EndGameButton || !button.Enabled(role)) continue;

            var text = $"{button.GetType().Name} ({button.Cooldown:0.#} s";
            if (button.LimitedUses)
            {
                var uses = DevRoleRules.UsesAfterChange(true, button.MaxUses, button.UsesLeft);
                button.SetUses(uses);
                text += $", {uses} utilisation(s)";
            }

            button.ResetCooldownAndOrEffect();
            reset.Add(text + ")");
        }

        ProjetMogusPlugin.Logger.LogInfo(
            "Outil « Rôle » : nouveau rôle prêt ; délai de meurtre " + (kill ? "remis en entier" : "sans objet (pas imposteur)") +
            " ; boutons du mod remis en délai entier : " + (reset.Count > 0 ? string.Join(", ", reset) : "aucun") + ".");
    }

    private static bool RoleKnown(RoleTypes type)
    {
        try
        {
            return RoleManager.Instance != null && !RoleManager.IsGhostRole(type) && RoleManager.Instance.GetRole(type) != null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // ---- Modificateurs -----------------------------------------------------------------------

    private static void ToggleModifier(DevChoice choice)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.Data == null || choice.Modifier < 0 || choice.Modifier >= Modifiers.Length) return;

        var modifier = Modifiers[choice.Modifier];
        var name = Texts.Get(modifier.NameKey);
        var refusal = DevRoleRules.CheckModifier(ButtonShown(), InMeeting);
        if (refusal != DevRoleRefusal.None)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Outil « Rôle » : modificateur {name} de l'hôte : {DevRoleRules.Explain(refusal)}.");
            if (refusal == DevRoleRefusal.Meeting) ShowLine(Texts.Get(TextKeys.DevRoleRefusedMeeting));
            return;
        }

        var change = DevRoleRules.ModifierChange(modifier.Has(local));
        if (change == DevModifierChange.Add) modifier.Add(local);
        else modifier.Remove(local);

        var now = modifier.Has(local);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Outil « Rôle » : modificateur {name} {(change == DevModifierChange.Add ? "ajouté à" : "retiré de")} {NameOf(local)} " +
            $"({(change == DevModifierChange.Add ? "il ne l'avait pas" : "il l'avait")}), annoncé à tous par MiraAPI ; porté maintenant chez l'hôte : {(now ? "oui" : "non")}.");
        ShowLine(Texts.Format(change == DevModifierChange.Add ? TextKeys.DevModifierAdded : TextKeys.DevModifierRemoved, ("%name%", name)));
    }

    // ---- Chaque image : ligne de message, boutons d'un changement fait interface cachée -------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate(HudManager __instance)
    {
        if (_failed || (_lineUntil <= 0f && !_hudDeferred)) return;

        try
        {
            if (_lineUntil > 0f && (Time.time >= _lineUntil || MeetingHud.Instance != null))
            {
                _lineUntil = 0f;
                Line.Hide();
            }

            if (!_hudDeferred || InMeeting || !GameHudVisible(__instance)) return;

            _hudDeferred = false;
            var local = PlayerControl.LocalPlayer;
            var role = local != null && local.Data != null ? local.Data.Role : null;
            if (local == null || role == null || local.Data!.IsDead) return;

            __instance.SetHudActive(local, role, true);
            ProjetMogusPlugin.Logger.LogInfo($"Outil « Rôle » : interface revenue, boutons du rôle {RoleJournal.NameOf(local.Data.RoleType)} affichés.");
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Outil « Rôle » : suivi de l'interface abandonné pour cette partie : {exception}");
        }
    }

    // L'interface du jeu est visible si son bouton Utiliser l'est (ni carte, ni écran qui la cache).
    private static bool GameHudVisible(HudManager hud) => hud.UseButton != null && hud.UseButton.isActiveAndEnabled;

    private static void ShowLine(string text)
    {
        Line.Show(text);
        _lineUntil = Time.time + LineSeconds;
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";

    private sealed record ModifierChoice(
        string NameKey,
        Func<PlayerControl, bool> Has,
        Action<PlayerControl> Add,
        Action<PlayerControl> Remove);
}
