using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.Roles;
using ProjetMogus.Features.PlayerSettings;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Thief;
using ProjetMogus.Localization;
using TMPro;
using UnityEngine;

namespace ProjetMogus.Features.MeetingInfo;

/// <summary>
/// En réunion, ajoute une petite ligne sous le pseudo des joueurs : pour un mort, le rôle de
/// chacun et, pour les équipiers, les tâches faites sur le total ; pour un vivant, un rappel de
/// son propre rôle et de ses propres tâches. S'y ajoute, pour chaque joueur, une lettre qui dit
/// si sa couleur compte comme claire ou sombre. Tout se passe chez le joueur qui regarde, d'après ses propres réglages
/// (<see cref="PlayerSettingsTab"/>) : rien n'est envoyé aux autres.
/// </summary>
[HarmonyPatch]
public static class MeetingInfoPatches
{
    private const string LabelName = "ProjetMogusRoleInfo";

    // Relu deux fois par seconde : un réglage changé pendant la réunion s'applique aussitôt.
    private const float RefreshSeconds = 0.5f;

    // Le pseudo remonte un peu et la ligne se place dessous, en plus petit.
    private const float NameRise = 0.07f;
    private const float LabelDrop = 0.13f;
    private const float LabelScale = 0.6f;

    // Position d'origine du pseudo de chaque zone de vote, pour le remettre en place.
    private static readonly Dictionary<int, Vector3> NamePositions = new();

    // Échelle d'origine de chaque ligne, et dernière mesure de sa largeur dans la case.
    private static readonly Dictionary<int, Vector3> LabelScales = new();
    private static readonly Dictionary<int, FitResult> Fits = new();

    // Marge gardée de chaque côté de la ligne, en unités de l'écran de réunion.
    private const float EdgeMargin = 0.08f;

    private static float _nextRefresh;
    private static string _lastJournal = string.Empty;
    private static bool _failed;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterStart()
    {
        NamePositions.Clear();
        LabelScales.Clear();
        Fits.Clear();
        _nextRefresh = 0f;
        _lastJournal = string.Empty;
        _failed = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    public static void AfterUpdate(MeetingHud __instance)
    {
        if (_failed || Time.unscaledTime < _nextRefresh) return;

        _nextRefresh = Time.unscaledTime + RefreshSeconds;
        try
        {
            Refresh(__instance);
        }
        catch (Exception exception)
        {
            // Une seule fois par réunion : l'erreur se répéterait deux fois par seconde.
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Réunion : ligne sous les pseudos abandonnée pour cette réunion : {exception}");
        }
    }

    private static void Refresh(MeetingHud meeting)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.Data == null || meeting.playerStates == null || GameData.Instance == null) return;

        var settings = PlayerSettingsTab.Meeting;
        var tone = PlayerSettingsTab.ColorTone;
        var lightLetter = Texts.Get(TextKeys.MeetingInfoToneLight);
        var darkLetter = Texts.Get(TextKeys.MeetingInfoToneDark);
        var viewerIsDead = local.Data.IsDead;
        byte localId = local.PlayerId;
        var shown = new List<string>();

        foreach (var area in meeting.playerStates)
        {
            if (area == null || area.NameText == null) continue;

            byte id = area.PlayerId;
            var info = GameData.Instance.GetPlayerById(id);
            var rich = string.Empty;
            var plain = string.Empty;
            if (info != null)
            {
                Describe(info, id == localId, viewerIsDead, settings, out rich, out plain);

                // La lettre clair/sombre vaut pour tous les joueurs, morts compris : un tueur peut être mort.
                var colorKnown = TryGetLight(info, out var isLight);
                var letter = MeetingInfoRule.ToneLetter(tone, colorKnown, isLight, lightLetter, darkLetter);
                rich = MeetingInfoRule.WithTone(rich, letter);
                plain = MeetingInfoRule.WithTone(plain, letter);
                if (plain.Length > 0) shown.Add($"{info.PlayerName} : {plain}");
            }

            Apply(area, rich);
        }

        var why = MeetingInfoRule.Explain(viewerIsDead, settings)
            + $" ; lettre clair/sombre ({lightLetter}/{darkLetter}) = {(tone ? "oui" : "non")}";
        var journal = shown.Count > 0
            ? $"Réunion : ligne sous les pseudos ({why}) : {string.Join(" ; ", shown)}. Place dans la case : {DescribeFit()}."
            : $"Réunion : rien sous les pseudos ({why}).";
        if (journal == _lastJournal) return;

        _lastJournal = journal;
        ProjetMogusPlugin.Logger.LogInfo(journal);
    }

    /// <summary>Ligne à afficher sous le pseudo de ce joueur ; faux s'il n'y a rien à afficher.</summary>
    private static bool Describe(
        NetworkedPlayerInfo info,
        bool isViewer,
        bool viewerIsDead,
        MeetingInfoSettings settings,
        out string rich,
        out string plain)
    {
        rich = string.Empty;
        plain = string.Empty;
        if (!TryGetRole(info, out var roleType)) return false;

        string name;
        Color32 color;
        bool isImpostor;
        bool roleTasksCount;
        if (CustomRoleManager.GetCustomRoleBehaviour(roleType, out var custom) && custom != null)
        {
            name = custom.RoleName;
            color = custom.RoleColor;
            isImpostor = custom.Team == ModdedRoleTeams.Impostor;
            roleTasksCount = custom.Configuration.TasksCountForProgress;
        }
        else
        {
            var role = RoleManager.Instance != null ? RoleManager.Instance.GetRole(roleType) : null;
            name = RoleJournal.NameOf(roleType);
            isImpostor = RoleManager.IsImpostorRole(roleType);
            color = role != null ? role.TeamColor : Color.white;
            roleTasksCount = role != null && role.TasksCountTowardProgress;
        }

        // La victime du Voleur n'a plus son rôle : c'est le Voleur qui le porte.
        if (ThiefState.WasRobbed(info.PlayerId))
        {
            name = Texts.Get(TextKeys.ThiefFallen);
            color = ThiefState.FallenColor;
        }

        // Un joueur sans camp (neutre mort, victime du Voleur) : ses tâches ne comptent plus.
        if (NeutralGhosts.HasNoTeam(info.PlayerId)) roleTasksCount = false;

        var tasks = CountTasks(info);
        var shownRole = MeetingInfoRule.ShowsRole(viewerIsDead, isViewer, settings) ? name : null;
        (int Done, int Total)? shownTasks =
            MeetingInfoRule.ShowsTasks(viewerIsDead, isViewer, isImpostor, roleTasksCount, tasks.Total, settings) ? tasks : null;

        plain = MeetingInfoRule.Plain(shownRole, shownTasks);
        rich = MeetingInfoRule.Rich(shownRole, MeetingInfoRule.Hex(color.r, color.g, color.b), shownTasks);
        return plain.Length > 0;
    }

    // Même calcul que les indices du Médium, du Détective et du journal des portails : la vraie
    // couleur du joueur (pas celle d'un Morphling transformé), classée par NinjaRules.IsLightColor.
    private static bool TryGetLight(NetworkedPlayerInfo info, out bool isLight)
    {
        isLight = false;
        var outfit = info.DefaultOutfit;
        var colors = Palette.PlayerColors;
        if (outfit == null || colors == null || outfit.ColorId < 0 || outfit.ColorId >= colors.Length) return false;

        var color = colors[outfit.ColorId];
        isLight = Roles.Ninja.NinjaRules.IsLightColor(color.r, color.g, color.b);
        return true;
    }

    // Le rôle retenu de son vivant d'abord : un mort n'a plus qu'un rôle de fantôme.
    private static bool TryGetRole(NetworkedPlayerInfo info, out RoleTypes roleType)
    {
        if (RoleMemory.TryGet(info.PlayerId, out roleType)) return true;

        roleType = info.RoleType;
        return info.Role != null && !RoleManager.IsGhostRole(roleType);
    }

    private static (int Done, int Total) CountTasks(NetworkedPlayerInfo info)
    {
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

        return MeetingInfoRule.CountTasks(completed);
    }

    /// <summary>
    /// Affiche la ligne sous le pseudo de cette zone de vote, ou la retire si elle est vide.
    /// Avec l'aide aux daltoniens, le jeu écrit le nom de la couleur juste sous le pseudo, là où
    /// va la ligne : il passe alors au bout de la ligne, et celui du jeu est caché (vu le
    /// 10 décembre 2026, « Pink » écrit par-dessus « Impostor »).
    /// </summary>
    private static void Apply(PlayerVoteArea area, string rich)
    {
        var colorName = area.ColorBlindName;
        var colorBlind = AmongUs.Data.DataManager.Settings != null && AmongUs.Data.DataManager.Settings.Accessibility.ColorBlindMode;
        if (colorName != null)
        {
            var showGameColor = colorBlind && rich.Length == 0;
            if (colorName.gameObject.activeSelf != showGameColor) colorName.gameObject.SetActive(showGameColor);
            if (colorBlind && rich.Length > 0 && !string.IsNullOrEmpty(colorName.text)) rich += MeetingInfoRule.Separator + colorName.text;
        }

        var nameText = area.NameText;
        var parent = nameText.transform.parent;
        var existing = parent != null ? parent.Find(LabelName) : null;
        var label = existing != null ? existing.GetComponent<TextMeshPro>() : null;
        var key = area.GetInstanceID();

        if (rich.Length == 0)
        {
            Fits.Remove(key);
            if (label == null || !label.gameObject.activeSelf) return;

            label.gameObject.SetActive(false);
            if (NamePositions.TryGetValue(key, out var original)) nameText.transform.localPosition = original;
            return;
        }

        if (label == null)
        {
            var origin = nameText.transform.localPosition;
            NamePositions[key] = origin;

            label = UnityEngine.Object.Instantiate(nameText, parent);
            label.gameObject.name = LabelName;
            label.transform.localPosition = origin + (Vector3.down * LabelDrop);
            label.fontSize *= LabelScale;
            label.fontSizeMax *= LabelScale;
            label.fontSizeMin = Mathf.Min(label.fontSizeMin, label.fontSizeMax);
            label.enableWordWrapping = false;
            label.color = Color.white;
        }

        if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
        if (NamePositions.TryGetValue(key, out var namePosition))
        {
            nameText.transform.localPosition = namePosition + (Vector3.up * NameRise);
        }

        if (label.text == rich && Fits.ContainsKey(key)) return;

        label.text = rich;
        Fit(area, label, key, rich);
    }

    /// <summary>
    /// Réduit la ligne si elle dépasse de la case de vote. La place est mesurée à l'écran : du
    /// centre de la ligne au bord droit de la case, des deux côtés (le texte est centré, et le
    /// personnage occupe la gauche de la case sur la même largeur), moins une marge.
    /// </summary>
    private static void Fit(PlayerVoteArea area, TextMeshPro label, int key, string rich)
    {
        if (!LabelScales.TryGetValue(key, out var baseScale))
        {
            baseScale = label.transform.localScale;
            LabelScales[key] = baseScale;
        }

        label.transform.localScale = baseScale;
        label.ForceMeshUpdate(true);

        var bounds = label.textBounds;
        var left = label.transform.TransformPoint(bounds.min).x;
        var right = label.transform.TransformPoint(bounds.max).x;
        var width = right - left;
        var background = area.Background;
        var available = background != null ? (2f * (background.bounds.max.x - ((left + right) / 2f))) - (2f * EdgeMargin) : 0f;

        var scale = MeetingInfoRule.FitScale(width, available);
        if (scale < 1f) label.transform.localScale = baseScale * scale;
        Fits[key] = new FitResult(MeetingInfoRule.StripTags(rich), width, available, scale);
    }

    // La ligne la plus serrée de la réunion, pour le journal : sa largeur, la place, l'échelle.
    private static string DescribeFit()
    {
        FitResult? worst = null;
        foreach (var fit in Fits.Values)
        {
            if (fit.Available <= 0f || fit.Width <= 0f) continue;
            if (worst == null || fit.Width / fit.Available > worst.Value.Width / worst.Value.Available) worst = fit;
        }

        if (worst is not { } found) return "largeur des lignes non mesurée";

        var verdict = found.Scale >= 1f
            ? "elle tient sans réduction"
            : MeetingInfoRule.Overflows(found.Width, found.Available, found.Scale)
                ? $"réduite à {found.Scale * 100f:0} %, le minimum : elle déborde encore de la case"
                : $"réduite à {found.Scale * 100f:0} % pour tenir";
        return $"ligne la plus large « {found.Text} » : {found.Width:0.00} pour {found.Available:0.00} de place, {verdict}";
    }

    private readonly record struct FitResult(string Text, float Width, float Available, float Scale);
}
