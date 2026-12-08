using System;
using System.Collections.Generic;
using MiraAPI.Hud;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>Une case de la fenêtre du Devin : un rôle à annoncer.</summary>
public sealed record GuessEntry(int Role, string Name, Color Color);

/// <summary>
/// Fenêtre de choix du rôle à annoncer, pour le Devin. C'est le menu de MiraAPI bâti sur la
/// fenêtre du Métamorphe du jeu (prévu pour s'ouvrir en réunion), avec un rôle par case au
/// lieu d'un joueur. Le clic sur un rôle tire aussitôt, sans confirmation (demande de
/// l'utilisateur, 7 décembre 2026 : le Devin est supposé sûr de son choix).
/// Pas non plus de confirmation propre à MiraAPI (Begin(..., true)) : en bêta-test (B3.2, 5 décembre
/// 2026), aucun clic n'y aboutissait. Sans elle, le même menu
/// marche (outil « Rôle », validé au même bêta-test).
/// </summary>
public sealed class GuessRoleMenu : CustomMultiSelectMenu<GuessEntry>
{
    /// <summary>Crée la fenêtre, avec l'apparence par défaut de MiraAPI.</summary>
    public static GuessRoleMenu Create() => Create<GuessRoleMenu>(null, null, null, null, null, null!, null!);

    /// <summary>Ouvre la fenêtre sur ces cases ; <paramref name="onPick"/> reçoit la case cliquée.</summary>
    public void Open(IEnumerable<GuessEntry> entries, Action<GuessEntry> onPick)
    {
        ScrollList.Reset();
        Begin(entries, entry => { if (entry != null) onPick(entry); }, false);
        ScrollList.Attach(this);
    }

    protected override void SetupPanelEntry(ShapeshifterPanel panel, int i, GuessEntry entry, Action onClick) =>
        NamePanel.Setup(panel, i, entry.Name, entry.Color, onClick);
}
