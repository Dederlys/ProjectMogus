using System;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>Réduction à signaler : valeur que l'hôte avait réglée, valeur gardée.</summary>
public readonly record struct CapNotice(int From, int To);

/// <summary>
/// Plafond du réglage « Imposteurs avec un rôle spécial » : jamais plus que d'imposteurs (demande
/// de l'utilisateur du 7 décembre 2026).
/// </summary>
/// <remarks>
/// Le plafond suit le nombre d'imposteurs <b>réglé</b>, pas celui que le jeu ajuste aux joueurs
/// présents : sinon le réglage de l'hôte serait écrasé pendant que le salon se remplit. Le manque
/// de joueurs reste signalé par <see cref="RoleDistributionRules.Check"/>.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </remarks>
public static class ImpostorRoleCapRules
{
    /// <summary>
    /// Plus haute valeur permise, ou nul si le nombre d'imposteurs n'est pas connu (réglages du
    /// jeu pas encore chargés) : on ne touche alors à rien.
    /// </summary>
    /// <param name="impostors">Réglage « Imposteurs » du jeu.</param>
    /// <param name="settingMax">Borne haute du réglage plafonné.</param>
    public static int? Cap(int impostors, int settingMax) =>
        impostors < 1 ? null : Math.Min(impostors, settingMax);

    /// <summary>
    /// Avertissement à montrer après ce contrôle. Plusieurs baisses de suite (3, puis 2, puis 1)
    /// n'en font qu'une, depuis la valeur de départ ; il disparaît dès que cette valeur est de
    /// nouveau permise.
    /// </summary>
    /// <param name="shown">Avertissement encore affiché, ou nul.</param>
    /// <param name="requested">Valeur du réglage avant ce contrôle.</param>
    public static CapNotice? NextNotice(CapNotice? shown, int requested, int cap)
    {
        if (requested > cap) return new CapNotice(Math.Max(requested, shown?.From ?? requested), cap);
        return shown is { } notice && cap >= notice.From ? null : shown;
    }
}
