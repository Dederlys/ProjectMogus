using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MiraAPI.Modifiers;
using MiraAPI.Modifiers.Types;
using MiraAPI.Roles;
using ProjetMogus.Features.Roles.Distribution;
using ProjetMogus.Features.Roles.Lovers;
using ProjetMogus.Journal;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Remplace, chez l'hôte, le tirage des modificateurs de MiraAPI : un seul par joueur
/// (<see cref="OneModifierRule"/>) et un partage équitable entre eux (<see cref="ModifierDrawRules"/>).
/// Si notre tirage échoue avant d'avoir rien donné, MiraAPI tire comme avant ; chaque modificateur
/// du mod répond à <c>IsModifierValidOn</c> par <see cref="Allows"/>, et la limite tient encore.
/// </summary>
/// <remarks>
/// MiraAPI a un interrupteur public pour laisser un mod tirer les modificateurs à sa place
/// (<c>ModifierManager.MiraAssignsModifiers</c>) : le mod l'éteint (<see cref="TakeOverDraw"/>)
/// et tire au même moment que MiraAPI, juste après le tirage des rôles, par un patch du jeu
/// (<c>RoleManager.SelectRoles</c>). Aucune méthode de MiraAPI n'est patchée.
/// L'outil « Rôle » de développement n'est pas concerné : il ajoute ce qu'on lui demande.
/// </remarks>
[HarmonyPatch]
public static class OneModifier
{
    private static readonly Random Random = new();

    /// <summary>Vrai si le joueur qui tient ce rôle peut encore recevoir un modificateur.</summary>
    public static bool Allows(RoleBehaviour role)
    {
        var player = role != null ? role.Player : null;
        if (player == null) return true;

        // « true » : avec les modificateurs donnés à l'instant, que MiraAPI n'active qu'un peu après.
        var component = player.GetModifierComponent();
        var hasModifier = component != null && component.HasModifier<GameModifier>(true);
        return OneModifierRule.CanReceive(hasModifier, LoversState.IsDrawnLover(player.PlayerId));
    }

    /// <summary>Le mod tire les modificateurs : MiraAPI ne les tire plus de lui-même.</summary>
    public static void TakeOverDraw() => ModifierManager.MiraAssignsModifiers = false;

    // Avant tout tirage : l'interrupteur est remis à chaque partie, au cas où il aurait été rallumé.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
    public static void BeforeSelectRoles() => TakeOverDraw();

    // Une fois les rôles donnés : après l'outil « rôle de l'hôte » (en premier), avant le postfix
    // de MiraAPI (priorité normale, où il tirait les modificateurs) et avant le journal des rôles
    // (en dernier). Le couple d'abord.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.HigherThanNormal)]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
    public static void AfterSelectRoles()
    {
        if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

        LoversState.DrawCouple();

        // Réglage « Surprise » : ni couple (refusé dans DrawCouple), ni modificateurs.
        if (Surprise.SurpriseMode.IsOn())
        {
            DecisionJournal.Record("Tirage des modificateurs : pas fait, le réglage « Surprise » est coché (aucun modificateur, aucun couple d'Amoureux).");
            return;
        }

        // Mêmes joueurs que MiraAPI : vivants et connectés.
        var players = new List<PlayerControl>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.Data != null && !player.Data.IsDead && !player.Data.Disconnected) players.Add(player);
        }

        List<(PlayerControl Player, GameModifier Modifier)> plan;
        try
        {
            plan = Plan(players);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Tirage des modificateurs impossible, MiraAPI le fait à la place : {exception}");
            try
            {
                ModifierManager.AssignModifiers(players);
            }
            catch (Exception fallback)
            {
                ProjetMogusPlugin.Logger.LogError($"Tirage des modificateurs par MiraAPI en échec lui aussi : {fallback}");
            }

            LogAssigned();
            return;
        }

        foreach (var (player, modifier) in plan)
        {
            try
            {
                player.RpcAddModifier(modifier.TypeId);
            }
            catch (Exception exception)
            {
                // Une erreur sur un joueur ne doit pas priver les autres.
                ProjetMogusPlugin.Logger.LogError($"Modificateur {modifier.ModifierName} non donné au joueur {player.PlayerId} : {exception}");
            }
        }

        LogAssigned();
    }

    private static List<(PlayerControl Player, GameModifier Modifier)> Plan(List<PlayerControl> players)
    {
        var byId = players.Where(player => player != null && player.Data != null).ToDictionary(player => (int)player.PlayerId);
        var modifiers = ModifierManager.Modifiers.OfType<GameModifier>().ToList();
        if (modifiers.Count == 0) throw new InvalidOperationException("aucun modificateur enregistré par MiraAPI");

        var settings = modifiers
            .Select(modifier => new DrawableModifier(modifier.ModifierName, modifier.GetAmountPerGame(), modifier.GetAssignmentChance()))
            .ToList();

        var journal = new List<string>();
        var given = ModifierDrawRules.Draw(settings, byId.Keys.ToList(), (index, id) => CanReceive(byId[id], modifiers[index]), Random.Next, journal);
        DecisionJournal.Record("Tirage des modificateurs :\n  " + string.Join("\n  ", journal));
        return given.ConvertAll(pair => (byId[pair.Player], modifiers[pair.Modifier]));
    }

    // Les contrôles de MiraAPI, et notre limite pour tous, modificateurs d'un autre mod compris.
    private static bool CanReceive(PlayerControl player, GameModifier modifier)
    {
        var role = player.Data.Role;
        return role != null
            && Allows(role)
            && (role is not ICustomRole custom || custom.IsModifierApplicable(modifier))
            && modifier.IsModifierValidOn(role)
            && modifier.IsModifierValidOnPostCheck(role)
            && modifier.CanSpawnOnCurrentMode();
    }

    // Le tirage est fini : qui a reçu quoi, pour le journal.
    private static void LogAssigned()
    {
        try
        {
            var lines = new List<string>();
            var several = false;
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                var component = player != null && player.Data != null ? player.GetModifierComponent() : null;
                if (component == null) continue;

                var names = new List<string>();
                component.HasModifier<GameModifier>(true, modifier =>
                {
                    names.Add(modifier.ModifierName);
                    return false;
                });
                if (LoversState.IsDrawnLover(player!.PlayerId)) names.Add("Amoureux");
                if (names.Count == 0) continue;

                several |= names.Count > 1;
                lines.Add($"{player.Data!.PlayerName} : {string.Join(" + ", names)}");
            }

            var journal = "Modificateurs tirés (un seul par joueur, Amoureux compris) : " + (lines.Count > 0 ? string.Join(" ; ", lines) : "aucun") + ".";
            if (several) ProjetMogusPlugin.Logger.LogWarning(journal + " Un joueur en a plusieurs : règle non tenue.");
            else ProjetMogusPlugin.Logger.LogInfo(journal);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Modificateurs : tirage non écrit au journal : {exception}");
        }
    }
}
