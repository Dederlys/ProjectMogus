using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using ProjetMogus.Features.MeetingInfo;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Deputy;
using ProjetMogus.Features.Roles.Arsonist;
using ProjetMogus.Features.Roles.Lovers;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Features.Roles.Thief;
using ProjetMogus.Journal;
using ProjetMogus.Localization;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.GameSummary;

/// <summary>
/// Résumé de fin de partie, en haut à gauche de l'écran de fin (demandes de l'utilisateur,
/// 4 et 7 décembre 2026) : pour chaque joueur, son pseudo (blanc s'il finit vivant, gris sinon), son
/// rôle, ses modificateurs, ses tâches et la façon dont il est mort.
/// Le résumé est dressé chez chaque joueur au moment où la partie s'arrête, tant que les
/// joueurs existent encore, puis affiché quand l'écran de fin se construit. Rien n'est envoyé :
/// chacun le dresse d'après ce qu'il a lui-même vu passer (<see cref="DeathLog"/>).
/// Les décisions suivent <see cref="GameSummaryRules"/>.
/// </summary>
[HarmonyPatch]
public static class GameSummaryPatches
{
    // Taille du texte, marge avec le bord de l'écran, et largeur au-delà de laquelle le bloc
    // est rétréci pour ne pas mordre sur le titre « Victoire » au centre. À ajuster en jeu.
    private const float FontSize = 1.25f;
    private const float Margin = 0.15f;
    private const float MaxWidth = 3.6f;

    private static readonly List<SummaryLine> Lines = new();

    // En premier, avant que quiconque touche aux gagnants : on ne lit que l'état des joueurs.
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void BeforeGameEnd(EndGameResult endGameResult)
    {
        Lines.Clear();
        try
        {
            if (GameData.Instance == null) return;

            var arsonistWon = endGameResult != null && endGameResult.GameOverReason == CustomGameOver.GameOverReason<ArsonistGameOver>();
            byte? arsonist = arsonistWon && ArsonistGameOver.WinnerIds.Count > 0 ? ArsonistGameOver.WinnerIds[0] : null;

            var lines = new List<SummaryLine>();
            foreach (var info in GameData.Instance.AllPlayers)
            {
                if (info != null) lines.Add(Describe(info, arsonistWon, arsonist));
            }

            Lines.AddRange(GameSummaryRules.Order(lines));

            var plain = new List<string>();
            foreach (var line in Lines) plain.Add(GameSummaryRules.Plain(line));
            var journal = "Résumé de fin de partie :\n  " + string.Join("\n  ", plain);
            ProjetMogusPlugin.Logger.LogInfo(journal);
            DecisionJournal.Record(journal);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Résumé de fin de partie non dressé : {exception}");
        }

        // Journal de partie (hôte seul) : la raison de la fin et l'état de chacun, lu ci-dessus.
        GameJournal.Ended(endGameResult);
    }

    private static SummaryLine Describe(NetworkedPlayerInfo info, bool arsonistWon, byte? arsonist)
    {
        byte id = info.PlayerId;

        // Le rôle retenu de son vivant d'abord : un mort n'a plus qu'un rôle de fantôme.
        var roleType = RoleMemory.TryGet(id, out var living) ? living : info.RoleType;
        string role;
        Color32 color;
        bool tasksCount;
        if (CustomRoleManager.GetCustomRoleBehaviour(roleType, out var custom) && custom != null)
        {
            role = custom.RoleName;
            color = custom.RoleColor;
            tasksCount = custom.Configuration.TasksCountForProgress;
        }
        else
        {
            var behaviour = RoleManager.Instance != null ? RoleManager.Instance.GetRole(roleType) : null;
            role = RoleJournal.NameOf(roleType);
            color = behaviour != null ? behaviour.TeamColor : Color.white;
            tasksCount = behaviour != null && behaviour.TasksCountTowardProgress;
        }

        // Un ancien Voleur, un Adjoint promu et la victime du Voleur sont montrés avec tous leurs
        // rôles, chacun à sa couleur.
        var promoted = DeputyState.IsPromoted(id) && custom is SheriffRole;
        var roles = GameSummaryRules.RoleSteps(
            new RoleStep(role, HexOf(color)),
            new RoleStep(Texts.Get(TextKeys.RoleThief), HexOf(ThiefRole.Color)), ThiefState.WasThief(id),
            new RoleStep(Texts.Get(TextKeys.RoleDeputy), HexOf(DeputyRole.Color)), promoted,
            new RoleStep(Texts.Get(TextKeys.ThiefFallen), HexOf(ThiefState.FallenColor)), ThiefState.WasRobbed(id));

        var modifiers = new List<string>();
        var player = info.Object;
        var component = player != null ? player.GetModifierComponent() : null;
        if (component != null)
        {
            foreach (var modifier in component.ActiveModifiers)
            {
                // Pas HideOnUi : il cache son modificateur au joueur pendant la partie, qui est finie ici.
                if (modifier != null && !string.IsNullOrEmpty(modifier.GetDescription())) modifiers.Add(modifier.ModifierName);
            }
        }

        // Les Amoureux ne sont pas un modificateur de MiraAPI : le couple est tenu par le mod.
        if (LoversState.IsLover(id)) modifiers.Add("♥ " + Texts.Get(TextKeys.Lovers));

        var isWinningArsonist = arsonist.HasValue && arsonist.Value == id;
        var alive = GameSummaryRules.EndsAlive(info.IsDead, info.Disconnected, arsonistWon, isWinningArsonist);

        DeathCause? noted = DeathLog.TryGet(id, out var cause, out var by) ? cause : null;
        var final = GameSummaryRules.FinalCause(noted, info.IsDead, info.Disconnected, arsonistWon, isWinningArsonist);
        if (final == DeathCause.Burned) by = arsonist;

        var completed = new List<bool>();
        var tasks = info.Tasks;
        if (tasks != null)
        {
            for (var index = 0; index < tasks.Count; index++)
            {
                var task = tasks[index];
                if (task != null) completed.Add(task.Complete);
            }
        }

        var counted = MeetingInfoRule.CountTasks(completed);
        (int Done, int Total)? shownTasks =
            GameSummaryRules.ShowsTasks(tasksCount, custom is ThiefRole, counted.Total) ? counted : null;

        GameJournal.FinalState(
            id, roleType, alive, info.Disconnected, final, by, counted.Done, counted.Total, shownTasks.HasValue,
            ThiefState.WasThief(id), ThiefState.WasRobbed(id), promoted);
        return new SummaryLine(info.PlayerName, alive, roles, modifiers, shownTasks, final.HasValue ? DeathText(final.Value, by) : null);
    }

    private static string HexOf(Color32 color) => MeetingInfoRule.Hex(color.r, color.g, color.b);

    private static string DeathText(DeathCause cause, byte? by)
    {
        var info = by.HasValue && GameData.Instance != null ? GameData.Instance.GetPlayerById(by.Value) : null;
        var name = info != null ? info.PlayerName : "?";
        return cause switch
        {
            DeathCause.Killed => Texts.Format(TextKeys.SummaryKilled, ("%name%", name)),
            DeathCause.Voted => Texts.Get(TextKeys.SummaryVoted),
            DeathCause.WrongShot => Texts.Get(TextKeys.SummaryWrongShot),
            DeathCause.FailedTheft => Texts.Get(TextKeys.SummaryFailedTheft),
            DeathCause.Robbed => Texts.Format(TextKeys.SummaryRobbed, ("%name%", name)),
            DeathCause.Guessed => Texts.Format(TextKeys.SummaryGuessed, ("%name%", name)),
            DeathCause.WrongGuess => Texts.Get(TextKeys.SummaryWrongGuess),
            DeathCause.Grief => Texts.Format(TextKeys.SummaryGrief, ("%name%", name)),
            DeathCause.Burned => Texts.Format(TextKeys.SummaryBurned, ("%name%", name)),
            DeathCause.Exploded => Texts.Format(TextKeys.SummaryExploded, ("%name%", name)),
            DeathCause.Disconnected => Texts.Get(TextKeys.SummaryDisconnected),
            _ => Texts.Get(TextKeys.SummaryUnknown),
        };
    }

    // L'écran de fin est construit : le résumé se place en haut à gauche.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.SetEverythingUp))]
    public static void AfterEndScreen(EndGameManager __instance)
    {
        // Journal de partie (hôte seul) : les gagnants sont arrêtés, le fichier est fermé.
        GameJournal.Winners();

        try
        {
            var winText = __instance.WinText;
            var camera = Camera.main;
            if (Lines.Count == 0 || winText == null || camera == null) return;

            var rich = new List<string> { "<b>" + Texts.Get(TextKeys.SummaryTitle) + "</b>" };
            foreach (var line in Lines) rich.Add(GameSummaryRules.Rich(line));

            // Copie du titre « Victoire » : même police, puis tout le reste est refait.
            var block = Object.Instantiate(winText.gameObject, winText.transform.parent);
            block.name = "ProjetMogusGameSummary";

            // Si le titre du jeu porte un traducteur automatique, il réécrirait « Victoire » par-dessus.
            var translator = block.GetComponent<TextTranslatorTMP>();
            if (translator != null) Object.Destroy(translator);

            var text = block.GetComponent<TMP_Text>();
            text.richText = true;
            text.enableAutoSizing = false;
            text.fontSize = FontSize;
            text.enableWordWrapping = false;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.color = Color.white;
            text.text = string.Join("\n", rich);
            text.ForceMeshUpdate();

            // Le bloc a la taille de son texte et tient par son coin haut gauche, collé au bord
            // gauche de l'écran.
            var size = text.GetPreferredValues();
            var rect = block.GetComponent<RectTransform>();
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;

            var scale = size.x > MaxWidth ? MaxWidth / size.x : 1f;
            var parent = block.transform.parent;
            var parentScale = parent != null && parent.lossyScale.x > 0.001f ? parent.lossyScale.x : 1f;
            block.transform.localScale = Vector3.one * (scale / parentScale);

            var corner = camera.ViewportToWorldPoint(new Vector3(0f, 1f, camera.nearClipPlane));
            block.transform.position = new Vector3(corner.x + Margin, corner.y - Margin, winText.transform.position.z - 1f);

            ProjetMogusPlugin.Logger.LogInfo(
                $"Résumé de fin de partie affiché en haut à gauche : {Lines.Count} joueur(s), bloc de {size.x:0.00} x {size.y:0.00}" +
                (scale < 1f ? $", rétréci à {scale:P0} pour tenir en {MaxWidth:0.0} de large." : "."));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Résumé de fin de partie non affiché : {exception}");
        }
    }
}
