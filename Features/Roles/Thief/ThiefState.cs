using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Roles;
using ProjetMogus.Features.GameSummary;
using ProjetMogus.Features.Roles.Jester;
using Reactor.Networking.Attributes;

namespace ProjetMogus.Features.Roles.Thief;

/// <summary>
/// Ce que le Voleur change dans le jeu : le vol lui-même (chez tous les joueurs, il reçoit le
/// rôle de sa cible avant qu'elle meure), ses tâches (vraies, mais hors du décompte de
/// l'équipage tant qu'il est Voleur) et sa vision d'imposteur (réglage).
/// Les décisions suivent <see cref="ThiefRules"/>.
/// </summary>
[HarmonyPatch]
public static class ThiefState
{
    /// <summary>Gris du Déchu, la victime du Voleur : elle n'a plus ni rôle ni camp.</summary>
    public static readonly UnityEngine.Color32 FallenColor = new(128, 128, 128, 255);

    // Joueurs à qui le Voleur a pris leur rôle, et anciens Voleurs, dans la partie en cours.
    private static readonly HashSet<byte> Robbed = new();
    private static readonly HashSet<byte> FormerThieves = new();

    private static bool _taskLockLogged;
    private static bool _impostorConsoleLogged;
    private static bool _visionLogged;

    private static ThiefOptions Options => OptionGroupSingleton<ThiefOptions>.Instance;

    /// <summary>
    /// Vrai si le Voleur a pris le rôle de ce joueur : il meurt sans camp, ses tâches ne
    /// comptent plus et il ne gagne avec personne (voir <see cref="NeutralGhosts"/>).
    /// </summary>
    public static bool WasRobbed(byte playerId) => Robbed.Contains(playerId);

    /// <summary>Vrai si ce joueur a commencé la partie en Voleur et a volé un rôle depuis.</summary>
    public static bool WasThief(byte playerId) => FormerThieves.Contains(playerId);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Robbed.Clear();
        FormerThieves.Clear();
        _taskLockLogged = false;
        _impostorConsoleLogged = false;
        _visionLogged = false;
    }

    /// <summary>
    /// Le Voleur prend le rôle de ce joueur, chez tous : il change de rôle et de camp sur-le-champ
    /// (le meurtre de la cible suit dans un second message). La victime n'a plus de camp. Le
    /// rôle volé repart comme au sortir d'une réunion : tous ses délais en entier.
    /// </summary>
    [MethodRpc((uint)ModRpc.ThiefSteal)]
    public static void RpcThiefSteal(this PlayerControl thief, byte targetId)
    {
        try
        {
            var target = GameData.Instance != null ? GameData.Instance.GetPlayerById(targetId) : null;
            var alive = thief.Data != null && !thief.Data.IsDead;
            var targetAlive = target != null && !target.IsDead && !target.Disconnected;
            if (!ThiefRules.AcceptsSteal(ThiefRole.Is(thief.Data), alive, targetAlive, MeetingHud.Instance != null) || RoleManager.Instance == null)
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Voleur : vol annoncé par {NameOf(thief)} refusé (pas le Voleur vivant, cible morte ou inconnue, ou réunion en cours).");
                return;
            }

            var stolen = target!.RoleType;
            ProjetMogus.Journal.GameJournal.Action("role_stolen", thief, targetId, ("role", ProjetMogus.Journal.GameJournal.RoleKey(stolen)));
            var name = RoleMemory.RoleNameOf(targetId);
            // Noté avant le changement de rôle et le meurtre : la victime devient un fantôme sans camp.
            Robbed.Add(targetId);
            FormerThieves.Add(thief.PlayerId);
            DeathLog.Note(targetId, DeathCause.Robbed, thief.PlayerId);

            RoleManager.Instance.SetRole(thief, stolen);
            var role = thief.Data != null ? thief.Data.Role : null;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Voleur : {NameOf(thief)} prend le rôle de {target.PlayerName} ({name}) ; il est maintenant " +
                (role != null && role.IsImpostor ? "imposteur" : "dans le camp de ce rôle") + " et gagne avec lui. " +
                "La cible meurt ensuite, sans camp : ses tâches ne comptent plus et elle ne gagne avec personne.");

            // Ses tâches, chez tous : elles comptent s'il devient équipier, plus du tout s'il devient imposteur.
            if (role != null)
            {
                var stage = ThiefRules.StageOf(stole: true, stolenRoleIsImpostor: role.IsImpostor, isDead: false);
                ApplyTasks(thief, role, stage, $"vole le rôle {name}");
            }

            // Chez tous : le Voleur voit les autres imposteurs en rouge, et eux aussi le voient.
            NameColors.Refresh($"{NameOf(thief)} vole le rôle {name}");

            if (!thief.AmOwner || thief != PlayerControl.LocalPlayer) return;

            // Chez le Voleur : boutons du nouveau rôle affichés.
            var hud = HudManager.Instance;
            if (hud != null && role != null) hud.SetHudActive(thief, role, true);

            // Comme au sortir d'une réunion : délai de meurtre entier s'il devient imposteur, et
            // délai entier pour chaque bouton du mod que son nouveau rôle lui donne.
            var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
            var kill = role != null && role.IsImpostor && options != null;
            if (kill) thief.SetKillTimer(options!.GetFloat(FloatOptionNames.KillCooldown));

            var reset = new List<string>();
            foreach (var button in CustomButtonManager.Buttons)
            {
                if (button == null || role == null || !button.Enabled(role)) continue;

                button.ResetCooldownAndOrEffect();
                reset.Add($"{button.GetType().Name} ({button.Cooldown:0.#} s)");
            }

            ProjetMogusPlugin.Logger.LogInfo(
                "Voleur : le rôle volé repart comme au sortir d'une réunion ; délai de meurtre " +
                (kill ? "remis en entier" : "sans objet (pas imposteur)") + " ; boutons du mod remis en délai : " +
                (reset.Count > 0 ? string.Join(", ", reset) : "aucun") + ".");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Voleur : rôle non transmis : {exception}");
        }
    }

    // --- Tâches -----------------------------------------------------------------------------
    // Le jeu donne de vraies tâches au Voleur (rôle d'équipier). Ce qui change selon l'étape
    // (ThiefRules.TasksAt) : si elles comptent pour l'équipage (drapeau du rôle de ce joueur,
    // lu par GameData.RecomputeTaskCounts chez chaque joueur) et s'il peut ouvrir ses consoles.
    // La liste de tâches n'est jamais touchée : devenu imposteur, il la garde telle quelle, et le
    // jeu la montre sur la carte et la carte des sabotages (MapBehaviour.ShowNormalMap et
    // ShowSabotageMap appellent tous deux MapTaskOverlay.Show, sans condition de camp).

    /// <summary>Étape de ce joueur pour ses tâches, s'il est ou a été le Voleur ; nul sinon.</summary>
    public static ThiefTaskStage? TaskStageOf(NetworkedPlayerInfo? player)
    {
        if (player == null) return null;

        var stole = WasThief(player.PlayerId);
        if (!stole && !ThiefRole.Is(player)) return null;

        var role = player.Role;
        return ThiefRules.StageOf(stole, role != null && role.IsImpostor, player.IsDead);
    }

    // Le Voleur reçoit son rôle (début de partie, ou outil « Rôle » de développement) : ses
    // tâches restent hors du décompte de l'équipage.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    public static void AfterSetRole(PlayerControl targetPlayer, RoleTypes roleType)
    {
        try
        {
            if (targetPlayer == null || targetPlayer.Data == null || roleType != RoleId.GetType<ThiefRole>()) return;

            var role = targetPlayer.Data.Role;
            if (role == null) return;

            ApplyTasks(targetPlayer, role, ThiefTaskStage.Thief, "reçoit le rôle de Voleur");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Voleur : règle des tâches non appliquée au début : {exception}");
        }
    }

    // Applique la règle des tâches à ce rôle, chez ce joueur-ci, et recalcule la barre de
    // l'équipage (même calcul chez tous : chacun reçoit le même changement de rôle).
    private static void ApplyTasks(PlayerControl player, RoleBehaviour role, ThiefTaskStage stage, string why)
    {
        var access = ThiefRules.TasksAt(stage);
        role.TasksCountTowardProgress = access.CountForCrew;

        var data = GameData.Instance;
        var before = data != null ? $"{data.CompletedTasks}/{data.TotalTasks}" : "?";
        if (data != null && ShipStatus.Instance != null) data.RecomputeTaskCounts();
        var after = data != null ? $"{data.CompletedTasks}/{data.TotalTasks}" : "?";

        var mine = 0;
        var done = 0;
        if (player.myTasks != null)
        {
            foreach (var task in player.myTasks)
            {
                if (task == null || task.TryCast<NormalPlayerTask>() == null) continue;
                mine++;
                if (task.IsComplete) done++;
            }
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Voleur : {NameOf(player)} {why} ; {ThiefRules.Explain(stage)} " +
            $"(ses tâches : {done}/{mine} ; compte pour l'équipage : {(access.CountForCrew ? "oui" : "non")} ; consoles de tâche : {(access.OpensTaskConsoles ? "ouvertes" : "fermées")} ; " +
            $"compte interne de l'équipage, faites/total : {before} -> {after} ; barre affichée : {ShownBar()}).");
    }

    // Le compte interne change tout de suite (victoire aux tâches), mais la barre affichée suit le
    // réglage du jeu : ProgressTracker.FixedUpdate ne rapproche sa valeur du compte qu'en mode
    // « toujours », ou en mode « en réunion » quand une réunion est ouverte ; en « jamais » elle
    // est cachée. Rien n'est forcé ici.
    private static string ShownBar()
    {
        var options = GameManager.Instance != null ? GameManager.Instance.LogicOptions : null;
        if (options == null) return "réglage inconnu";

        return options.GetTaskBarMode() switch
        {
            TaskBarMode.Normal => "réglage « toujours » : elle suit le compte tout de suite",
            TaskBarMode.MeetingOnly => "réglage « en réunion » : elle ne bougera qu'à la prochaine réunion",
            _ => "réglage « jamais » : elle reste cachée",
        };
    }

    // Consoles de tâche selon l'étape du Voleur (vivant) ; les réparations de sabotage restent
    // permises. Les fantômes suivent NeutralGhosts (mort sans avoir volé) ou le jeu (ancien
    // Voleur mort, dans le camp de son rôle volé).
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
    public static void AfterConsoleCanUse(Console __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (pc == null || pc.IsDead) return;

        var stage = TaskStageOf(pc);
        if (!stage.HasValue) return;

        // Bêta-test B4.4 (5 décembre 2026) : « ma console s'ouvre toujours » après un vol
        // d'imposteur, alors que le journal ne montrait aucune console utilisée. Une ligne par
        // partie dit ce que le jeu répond pour la première console proche, avant notre blocage.
        if (stage == ThiefTaskStage.BecameImpostor && !_impostorConsoleLogged)
        {
            _impostorConsoleLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Voleur devenu imposteur ({pc.PlayerName}) près de la console « {__instance.name} » " +
                $"(ouverte aux imposteurs : {(__instance.AllowImpostor ? "oui" : "non")}) : le jeu répond utilisable = {(canUse ? "oui" : "non")}, " +
                $"à portée = {(couldUse ? "oui" : "non")} ; " +
                (ThiefRules.CanUseConsole(stage.Value, __instance.AllowImpostor) ? "laissée ouverte (réparation de sabotage)." : "fermée par le mod."));
        }

        if (!couldUse && !canUse) return;
        if (ThiefRules.CanUseConsole(stage.Value, __instance.AllowImpostor)) return;

        canUse = false;
        couldUse = false;
        __result = float.MaxValue;

        if (!_taskLockLogged)
        {
            _taskLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Voleur : consoles de tâche fermées à {pc.PlayerName} ({ThiefRules.Explain(stage.Value)}) ; les réparations de sabotage restent possibles.");
        }
    }

    // Vision des imposteurs, selon le réglage.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    public static void AfterLightRadius(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (player == null || player.IsDead || !ThiefRole.Is(player)) return;

        var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
        if (!Options.ImpostorVision || options == null) return;

        var before = __result;
        __result = JesterRules.LightRadius(true, true, before, __instance.MaxLightRadius, options.GetFloat(FloatOptionNames.ImpostorLightMod));

        if (!_visionLogged)
        {
            _visionLogged = true;
            ProjetMogusPlugin.Logger.LogInfo($"Voleur : vision des imposteurs (réglage actif), rayon {before:0.00} -> {__result:0.00}.");
        }
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";
}
