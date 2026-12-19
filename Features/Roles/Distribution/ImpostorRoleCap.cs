using System;
using System.Linq;
using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using ProjetMogus.Journal;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>
/// Empêche de régler plus de rôles d'imposteur que d'imposteurs (<see cref="ImpostorRoleCapRules"/>) :
/// le bouton + s'arrête au plafond, et une valeur devenue trop haute (baisse de « Imposteurs »,
/// preset chargé) est ramenée au plafond, avec un avertissement à l'hôte.
/// </summary>
/// <remarks>
/// Seul l'hôte agit ; MiraAPI envoie la nouvelle valeur aux autres joueurs et l'annonce dans le
/// salon comme tout changement de réglage.
/// </remarks>
public static class ImpostorRoleCap
{
    private const float NoticeSeconds = 10f;

    private static ModdedNumberOption? _option;
    private static CapNotice? _notice;
    private static float _noticeUntil;
    private static bool _failed;

    /// <summary>
    /// Contrôle du salon, deux fois par seconde (<see cref="RoleDistributionWarning"/>).
    /// </summary>
    /// <returns>Le texte de l'avertissement de réduction, ou nul.</returns>
    internal static string? Check(IGameOptions options)
    {
        if (_failed || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return null;

        try
        {
            Apply(options);
        }
        catch (Exception exception)
        {
            _failed = true;
            _notice = null;
            ProjetMogusPlugin.Logger.LogError($"Répartition des rôles : plafond des rôles d'imposteur arrêté jusqu'au prochain salon après une erreur : {exception}");
        }

        if (_notice is not { } notice) return null;

        // Le menu des réglages peut cacher la ligne : le temps ne compte qu'une fois le menu fermé.
        if (GameSettingMenu.Instance != null) _noticeUntil = Time.time + NoticeSeconds;
        if (Time.time >= _noticeUntil)
        {
            _notice = null;
            return null;
        }

        return Texts.Format(TextKeys.RoleDistributionImpostorReduced,
            ("%from%", notice.From.ToString()),
            ("%to%", notice.To.ToString()));
    }

    /// <summary>Sortie du salon : l'avertissement ne doit pas revenir au salon suivant.</summary>
    internal static void Forget() => _notice = null;

    /// <summary>Nouveau salon : le plafond reprend, même après une erreur.</summary>
    internal static void Rearm() => _failed = false;

    /// <summary>
    /// La ligne du réglage vient d'être créée (<see cref="Maps.WeightSliderPatches"/>) : son bouton +
    /// s'arrête au plafond.
    /// </summary>
    internal static void SetUpRow(ModdedNumberOption option)
    {
        if (!RoleDistributionOptions.IsImpostorRoles(option)) return;

        try
        {
            var options = GameOptionsManager.Instance?.CurrentGameOptions;
            if (options == null) return;
            if (CapOf(options, option) is { } cap) LimitRow(option, cap);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Impossible de plafonner la ligne « {option.Title} » : {exception}");
        }
    }

    private static void Apply(IGameOptions options)
    {
        var option = FindOption();
        if (option == null) return;

        if (CapOf(options, option) is not { } cap) return;

        var requested = (int)MathF.Round(option.Value);

        // À l'ouverture du salon, le personnage de l'hôte n'existe pas encore, et MiraAPI envoie
        // la nouvelle valeur par lui (erreur du 18 décembre 2026, qui arrêtait le plafond pour
        // tout le salon). On attend le contrôle suivant, une demi-seconde plus tard.
        if (requested > cap && PlayerControl.LocalPlayer == null) return;

        _notice = ImpostorRoleCapRules.NextNotice(_notice, requested, cap);
        if (requested > cap)
        {
            _noticeUntil = Time.time + NoticeSeconds;
            option.SetValue(cap, true);
            DecisionJournal.Record(
                $"Répartition des rôles : rôles d'imposteur ramenés de {requested} à {cap}, pas plus que d'imposteurs " +
                $"(réglage « Imposteurs » du jeu : {options.GetInt(Int32OptionNames.NumImpostors)}).");
        }

        LimitRow(option, cap);
    }

    // La plage de la ligne seule change : celle de l'option (0 à 3) sert aussi à lire la
    // configuration et les presets, qui doivent rester valables.
    private static void LimitRow(ModdedNumberOption option, int cap)
    {
        var row = option.OptionBehaviour != null ? option.OptionBehaviour.TryCast<NumberOption>() : null;
        if (row == null || (row.ValidRange != null && Mathf.Approximately(row.ValidRange.max, cap))) return;

        row.ValidRange = new FloatRange(option.Min, cap);
        row.AdjustButtonsActiveState();
    }

    private static int? CapOf(IGameOptions options, ModdedNumberOption option) =>
        ImpostorRoleCapRules.Cap(options.GetInt(Int32OptionNames.NumImpostors), (int)option.Max);

    private static ModdedNumberOption? FindOption() =>
        _option ??= OptionGroupSingleton<RoleDistributionOptions>.Instance?.Children
            .OfType<ModdedNumberOption>()
            .FirstOrDefault(RoleDistributionOptions.IsImpostorRoles);
}
