using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>
/// Tâches du couple qui compte un imposteur, comme dans Better Other Roles : tant que les deux
/// amoureux sont vivants et présents, les tâches de l'équipier amoureux sortent du décompte de
/// l'équipage ; dès que l'un des deux meurt ou part, elles recomptent
/// (<see cref="LoversRules.TasksLeaveCount"/>). Même moyen que pour le Voleur et les neutres
/// morts : le drapeau « ses tâches comptent » du rôle de ce joueur, posé chez chaque joueur, puis
/// la barre recalculée. Appelé par <see cref="LoversState"/> à l'annonce du couple, à la mort
/// d'un amoureux, et deux fois par seconde (départ d'un joueur, changement de rôle).
/// </summary>
public static class LoversTasks
{
    // Rôles dont le drapeau a été coupé ici, par joueur. Seul un drapeau coupé ici est remis : celui
    // du Voleur ou d'un neutre mort appartient à leurs règles. Un joueur qui meurt ou change de
    // rôle reçoit un autre exemplaire de rôle : l'ancien n'est alors plus à remettre.
    private static readonly Dictionary<byte, RoleBehaviour> Silenced = new();

    private static bool _failed;

    /// <summary>Vrai tant que les tâches d'un amoureux sont sorties du décompte par ce fichier.</summary>
    public static bool AreOut => Silenced.Count > 0;

    /// <summary>Nouvelle partie ou retour au salon : les rôles de la partie finie n'existent plus.</summary>
    public static void Forget()
    {
        Silenced.Clear();
        _failed = false;
    }

    /// <summary>Relit l'état du couple et met le décompte des tâches en accord avec lui.</summary>
    /// <param name="firstId">Premier amoureux, ou nul s'il n'y a pas de couple.</param>
    /// <param name="secondId">Second amoureux, ou nul s'il n'y a pas de couple.</param>
    /// <param name="moment">À quel moment la relecture a lieu, pour le journal.</param>
    public static void Refresh(byte? firstId, byte? secondId, string moment)
    {
        if (_failed) return;

        try
        {
            var first = firstId.HasValue ? LoversState.PlayerById(firstId.Value) : null;
            var second = secondId.HasValue ? LoversState.PlayerById(secondId.Value) : null;
            var firstAlive = IsAlive(first);
            var secondAlive = IsAlive(second);
            var hasImpostor = IsImpostor(first) || IsImpostor(second);
            var leave = LoversRules.TasksLeaveCount(firstId.HasValue && secondId.HasValue, hasImpostor, firstAlive && secondAlive);

            var data = GameData.Instance;
            var before = BarOf(data);
            var changed = new List<string>();
            if (leave)
            {
                Silence(first!, changed);
                Silence(second!, changed);
            }
            else
            {
                Restore(changed);
            }

            if (changed.Count == 0) return;

            if (data != null && ShipStatus.Instance != null) data.RecomputeTaskCounts();
            var names = string.Join(", ", changed);
            ProjetMogusPlugin.Logger.LogInfo(leave
                ? $"Amoureux : tâches ({moment}) : le couple compte un imposteur et les deux sont vivants ; les tâches de {names} sortent du décompte de l'équipage, " +
                  $"comme dans Better Other Roles (barre faites/total : {before} -> {BarOf(data)})."
                : $"Amoureux : tâches ({moment}) : {(firstAlive && secondAlive ? "le couple ne compte plus d'imposteur" : "le couple n'est plus vivant au complet")} " +
                  $"({StateOf(firstId, firstAlive)} ; {StateOf(secondId, secondAlive)}) ; " +
                  $"les tâches de {names} recomptent pour l'équipage (barre faites/total : {before} -> {BarOf(data)}).");
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Amoureux : décompte des tâches du couple abandonné pour cette partie : {exception}");
        }
    }

    // Coupe le drapeau du rôle actuel de cet amoureux, s'il compte. Un imposteur n'a rien à couper.
    private static void Silence(PlayerControl player, List<string> changed)
    {
        var role = player.Data.Role;
        if (role == null) return;

        var id = player.PlayerId;
        if (Silenced.TryGetValue(id, out var known) && known == role) return;

        // Autre exemplaire de rôle que celui coupé (rôle changé en cours de partie), ou jamais coupé.
        Silenced.Remove(id);
        if (!role.TasksCountTowardProgress) return;

        role.TasksCountTowardProgress = false;
        Silenced[id] = role;
        changed.Add(player.Data.PlayerName);
    }

    // Remet le drapeau des rôles coupés ici, pour ceux qui portent encore ce même rôle.
    private static void Restore(List<string> changed)
    {
        if (Silenced.Count == 0) return;

        foreach (var entry in Silenced)
        {
            var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(entry.Key) : null;
            var role = entry.Value;
            if (info == null || role == null || info.Role != role) continue;

            role.TasksCountTowardProgress = true;
            changed.Add(info.PlayerName);
        }

        Silenced.Clear();
    }

    private static bool IsAlive(PlayerControl? player) =>
        player != null && player.Data != null && !player.Data.IsDead && !player.Data.Disconnected;

    private static bool IsImpostor(PlayerControl? player)
    {
        var role = player != null && player.Data != null ? player.Data.Role : null;
        return role != null && role.IsImpostor;
    }

    private static string BarOf(GameData? data) => data != null ? $"{data.CompletedTasks}/{data.TotalTasks}" : "?";

    private static string StateOf(byte? id, bool alive) =>
        id.HasValue ? $"{LoversState.NameOf(id.Value)} : {(alive ? "vivant" : "mort ou parti")}" : "pas de couple";
}
