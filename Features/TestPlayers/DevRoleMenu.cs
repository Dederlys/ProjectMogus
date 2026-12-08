using System;
using System.Collections.Generic;
using MiraAPI.Hud;
using ProjetMogus.Features.Roles.Guesser;
using UnityEngine;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>Sorte de case de la fenêtre de l'outil « Rôle ».</summary>
public enum DevChoiceKind
{
    Role,
    Modifier,
}

/// <summary>
/// Une case de la fenêtre de l'outil « Rôle » : un rôle (valeur de RoleTypes), ou un modificateur
/// (rang dans la liste de <see cref="DevRoleChanger"/>).
/// </summary>
public sealed record DevChoice(DevChoiceKind Kind, int Role, int Modifier, string Name, Color Color);

/// <summary>
/// Fenêtre de choix de l'outil « Rôle ». Même technique que la fenêtre du Devin : le menu de
/// MiraAPI bâti sur la fenêtre du Métamorphe du jeu (un mini-jeu accroché à la caméra, donc
/// utilisable hors réunion comme en réunion), avec un nom par case au lieu d'un joueur. Pas de
/// bouton de confirmation : un mauvais choix se corrige d'un autre clic.
/// </summary>
public sealed class DevRoleMenu : CustomMultiSelectMenu<DevChoice>
{
    /// <summary>Crée la fenêtre, avec l'apparence par défaut de MiraAPI.</summary>
    public static DevRoleMenu Create() => Create<DevRoleMenu>(null, null, null, null, null, null!, null!);

    /// <summary>Ouvre la fenêtre sur ces cases ; <paramref name="onPick"/> reçoit la case cliquée.</summary>
    public void Open(IEnumerable<DevChoice> entries, Action<DevChoice> onPick)
    {
        ScrollList.Reset();
        Begin(entries, entry => { if (entry != null) onPick(entry); }, false);
        ScrollList.Attach(this);
    }

    protected override void SetupPanelEntry(ShapeshifterPanel panel, int i, DevChoice entry, Action onClick) =>
        NamePanel.Setup(panel, i, entry.Name, entry.Color, onClick);
}
