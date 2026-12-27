using System;
using System.Collections.Generic;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Engineer;

/// <summary>
/// Bouton « Réparer » de l'Ingénieur : sans délai, un nombre limité d'usages par partie,
/// utilisable seulement pendant un sabotage. Un clic répare tous les sabotages en cours, en
/// envoyant au jeu les mêmes mises à jour que si un joueur les avait réparés à la console.
/// </summary>
public sealed class EngineerRepairButton : CustomActionButton
{
    public override string Name => TextKeys.EngineerRepair;
    public override float Cooldown => 0f;
    public override LoadableAsset<Sprite> Sprite => Visuals.Repair;

    // Un nombre d'usages positif suffit à MiraAPI pour limiter le bouton et afficher le compteur.
    public override int MaxUses => (int)OptionGroupSingleton<EngineerOptions>.Instance.Fixes;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is ModEngineerRole;

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        var canMove = local != null && local.CanMove;

        // Question posée à chaque passage : le moins cher d'abord, et les tâches du joueur ne
        // sont relues que si le reste permet de réparer. La règle garde le dernier mot.
        if (!canMove || UsesLeft <= 0 || !base.CanUse()) return false;

        return EngineerRules.CanRepair(UsesLeft, SabotageTasks(), canMove);
    }

    protected override void OnClick()
    {
        var ship = ShipStatus.Instance;
        if (ship == null) return;

        var sabotages = ActiveSabotages();
        var done = new List<string>();
        // Pour le journal de partie : les sabotages réparés, un bit chacun.
        byte repaired = 0;
        foreach (var sabotage in sabotages)
        {
            try
            {
                Repair(ship, sabotage);
                done.Add(sabotage.ToString());
                repaired = ProjetMogus.Journal.JournalFactRules.WithRepair(repaired, (int)sabotage);
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Ingénieur : réparation de {sabotage} impossible : {exception}");
            }
        }

        ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.EngineerRepair, null, repaired);
        // Le compteur affiché par MiraAPI baisse après ce clic.
        ProjetMogusPlugin.Logger.LogInfo(
            $"Ingénieur : réparation à distance de {(done.Count > 0 ? string.Join(", ", done) : "rien")} ; " +
            $"il restait {UsesLeft} réparation(s) avant ce clic.");
    }

    /// <summary>Sabotages en cours, d'après les tâches de sabotage du joueur local.</summary>
    private static List<Sabotage> ActiveSabotages()
    {
        var active = new List<Sabotage>();
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.myTasks == null) return active;

        for (var index = 0; index < local.myTasks.Count; index++)
        {
            var sabotage = SabotageOf(local.myTasks[index]);
            if (sabotage.HasValue && !active.Contains(sabotage.Value)) active.Add(sabotage.Value);
        }

        return active;
    }

    /// <summary>
    /// Nombre de tâches de sabotage du joueur local, sans rien créer : pour savoir à chaque passage
    /// s'il y a quelque chose à réparer (un même sabotage peut compter deux fois, seul « zéro ou
    /// non » sert). La liste d'<see cref="ActiveSabotages"/> est gardée pour le clic.
    /// </summary>
    private static int SabotageTasks()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.myTasks == null) return 0;

        var count = 0;
        for (var index = 0; index < local.myTasks.Count; index++)
        {
            if (SabotageOf(local.myTasks[index]).HasValue) count++;
        }

        return count;
    }

    private static Sabotage? SabotageOf(PlayerTask? task) => task == null
        ? null
        : task.TaskType switch
        {
            TaskTypes.FixLights => Sabotage.Lights,
            TaskTypes.RestoreOxy => Sabotage.Oxygen,
            TaskTypes.ResetReactor => Sabotage.Reactor,
            TaskTypes.ResetSeismic => Sabotage.Seismic,
            TaskTypes.FixComms => Sabotage.Comms,
            TaskTypes.StopCharles => Sabotage.Helicopter,
            _ => null,
        };

    private static void Repair(ShipStatus ship, Sabotage sabotage)
    {
        if (sabotage == Sabotage.Lights)
        {
            var switches = ship.Systems[SystemTypes.Electrical].Cast<SwitchSystem>();
            foreach (var index in EngineerRules.SwitchesToFlip(switches.ActualSwitches, switches.ExpectedSwitches))
            {
                ship.RpcUpdateSystem(SystemTypes.Electrical, index);
            }

            return;
        }

        var system = sabotage switch
        {
            Sabotage.Oxygen => SystemTypes.LifeSupp,
            Sabotage.Seismic => SystemTypes.Laboratory,
            Sabotage.Comms => SystemTypes.Comms,
            // The Airship range son hélicoptère sous un système à part ; on prend celui qui existe.
            Sabotage.Helicopter => ship.Systems.ContainsKey(SystemTypes.HeliSabotage) ? SystemTypes.HeliSabotage : SystemTypes.Reactor,
            _ => SystemTypes.Reactor,
        };
        foreach (var amount in EngineerRules.RepairAmounts(sabotage)) ship.RpcUpdateSystem(system, amount);
    }
}
