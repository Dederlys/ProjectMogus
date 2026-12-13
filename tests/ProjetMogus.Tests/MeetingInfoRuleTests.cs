using System;
using System.Collections.Generic;
using ProjetMogus.Features.MeetingInfo;

namespace ProjetMogus.Tests;

/// <summary>Ligne sous les pseudos en réunion : qui voit quoi, et comment elle s'écrit.</summary>
public static class MeetingInfoRuleTests
{
    private static readonly MeetingInfoSettings AllOn = new(RolesWhenDead: true, TasksWhenDead: true, OwnRoleWhenAlive: true, OwnTasksWhenAlive: true);
    private static readonly MeetingInfoSettings AllOff = new(RolesWhenDead: false, TasksWhenDead: false, OwnRoleWhenAlive: false, OwnTasksWhenAlive: false);

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Réunion : un mort voit le rôle de tous, un vivant seulement le sien", WhoSeesRoles));
        tests.Add(("Réunion : chaque affichage de rôle suit son propre réglage", RoleSettingsAreIndependent));
        tests.Add(("Réunion : un mort voit les tâches des équipiers, un vivant seulement les siennes", WhoSeesTasks));
        tests.Add(("Réunion : chaque affichage de tâches suit son propre réglage", TaskSettingsAreIndependent));
        tests.Add(("Réunion : compte des tâches faites sur le total", TaskCount));
        tests.Add(("Réunion : écriture de la ligne, avec et sans rôle, avec et sans tâches", LineText));
        tests.Add(("Réunion : couleur du rôle au format des balises du jeu", ColorHex));
        tests.Add(("Réunion : lettre clair/sombre selon le réglage du joueur, au bout de la ligne ou seule", ToneLetter));
        tests.Add(("Réunion : ligne réduite pour tenir dans la case de vote, jamais sous l'échelle minimale", FitInVoteArea));
    }

    private static void ToneLetter()
    {
        Check.Equal("(C)", MeetingInfoRule.ToneLetter(settingOn: true, colorKnown: true, isLight: true, "C", "O"), "Couleur claire, en français, entre parenthèses");
        Check.Equal("(O)", MeetingInfoRule.ToneLetter(true, true, isLight: false, "C", "O"), "Couleur sombre, en français");
        Check.Equal("(L)", MeetingInfoRule.ToneLetter(true, true, true, "L", "D"), "Couleur claire, en anglais");
        Check.Equal("(D)", MeetingInfoRule.ToneLetter(true, true, false, "L", "D"), "Couleur sombre, en anglais");
        Check.True(MeetingInfoRule.ToneLetter(settingOn: false, true, true, "C", "O") == null, "Réglage coupé : pas de lettre");
        Check.True(MeetingInfoRule.ToneLetter(true, colorKnown: false, true, "C", "O") == null, "Couleur inconnue : pas de lettre");

        Check.Equal("Shérif (3/8) · (C)", MeetingInfoRule.WithTone("Shérif (3/8)", "(C)"), "Au bout de la ligne du rôle");
        Check.Equal("(O)", MeetingInfoRule.WithTone(string.Empty, "(O)"), "Seule quand il n'y a pas de ligne");
        Check.Equal("Shérif", MeetingInfoRule.WithTone("Shérif", null), "Sans lettre : la ligne telle quelle");
        Check.Equal(string.Empty, MeetingInfoRule.WithTone(string.Empty, null), "Rien du tout : toujours rien");
    }

    private static void FitInVoteArea()
    {
        Check.Equal(1f, MeetingInfoRule.FitScale(textWidth: 1.4f, availableWidth: 2f), "La ligne tient : pas de réduction");
        Check.Equal(1f, MeetingInfoRule.FitScale(2f, 2f), "Juste à la largeur de la case : pas de réduction");
        Check.Equal(0.8f, MeetingInfoRule.FitScale(2.5f, 2f), "Trop large d'un quart : réduite à 80 %");
        Check.Equal(MeetingInfoRule.MinFitScale, MeetingInfoRule.FitScale(4f, 2f), "Deux fois trop large : arrêtée à l'échelle minimale");
        Check.Equal(1f, MeetingInfoRule.FitScale(0f, 2f), "Largeur non mesurée : échelle laissée à 1");
        Check.Equal(1f, MeetingInfoRule.FitScale(2.5f, 0f), "Place non mesurée : échelle laissée à 1");

        Check.True(!MeetingInfoRule.Overflows(2.5f, 2f, 0.8f), "Réduite à 80 %, elle tient");
        Check.True(MeetingInfoRule.Overflows(4f, 2f, MeetingInfoRule.MinFitScale), "À l'échelle minimale, elle déborde encore");
        Check.True(!MeetingInfoRule.Overflows(0f, 2f, 1f), "Largeur non mesurée : pas de débordement annoncé");

        Check.Equal(
            "Devin maléfique · (O) · Vert forêt",
            MeetingInfoRule.StripTags("<color=#FF1919>Devin maléfique</color> · (O) · Vert forêt"),
            "Journal : la ligne sans ses balises");
        Check.Equal("(3/8)", MeetingInfoRule.StripTags("<color=#FAD934>(3/8)</color>"), "Journal : tâches seules");
    }

    private static void WhoSeesRoles()
    {
        Check.True(MeetingInfoRule.ShowsRole(viewerIsDead: true, isViewer: false, AllOn), "Mort : voit le rôle d'un autre joueur");
        Check.True(MeetingInfoRule.ShowsRole(viewerIsDead: true, isViewer: true, AllOn), "Mort : voit aussi le sien");
        Check.True(MeetingInfoRule.ShowsRole(viewerIsDead: false, isViewer: true, AllOn), "Vivant : voit le sien");
        Check.True(!MeetingInfoRule.ShowsRole(viewerIsDead: false, isViewer: false, AllOn), "Vivant : ne voit jamais le rôle d'un autre");
    }

    private static void RoleSettingsAreIndependent()
    {
        var onlyDead = AllOff with { RolesWhenDead = true };
        var onlyOwn = AllOff with { OwnRoleWhenAlive = true };

        Check.True(MeetingInfoRule.ShowsRole(true, false, onlyDead), "Réglage des morts seul : un mort voit les rôles");
        Check.True(!MeetingInfoRule.ShowsRole(false, true, onlyDead), "Réglage des morts seul : pas de rappel pour un vivant");
        Check.True(MeetingInfoRule.ShowsRole(false, true, onlyOwn), "Rappel seul : un vivant voit son rôle");
        Check.True(!MeetingInfoRule.ShowsRole(true, true, onlyOwn), "Rappel seul : un mort ne voit rien, même pour lui");
        Check.True(!MeetingInfoRule.ShowsRole(true, false, AllOff), "Tout coupé, mort");
        Check.True(!MeetingInfoRule.ShowsRole(false, true, AllOff), "Tout coupé, vivant");
    }

    private static void WhoSeesTasks()
    {
        Check.True(MeetingInfoRule.ShowsTasks(viewerIsDead: true, isViewer: false, isImpostor: false, roleTasksCount: true, total: 8, AllOn), "Mort : tâches d'un autre équipier");
        Check.True(MeetingInfoRule.ShowsTasks(viewerIsDead: true, isViewer: true, isImpostor: false, roleTasksCount: true, total: 8, AllOn), "Mort : les siennes aussi");
        Check.True(MeetingInfoRule.ShowsTasks(viewerIsDead: false, isViewer: true, isImpostor: false, roleTasksCount: true, total: 8, AllOn), "Vivant : les siennes");
        Check.True(!MeetingInfoRule.ShowsTasks(viewerIsDead: false, isViewer: false, isImpostor: false, roleTasksCount: true, total: 8, AllOn), "Vivant : jamais celles d'un autre");

        Check.True(!MeetingInfoRule.ShowsTasks(viewerIsDead: true, isViewer: false, isImpostor: true, roleTasksCount: true, total: 8, AllOn), "Imposteur : ses tâches sont fausses");
        Check.True(!MeetingInfoRule.ShowsTasks(viewerIsDead: false, isViewer: true, isImpostor: true, roleTasksCount: true, total: 8, AllOn), "Imposteur vivant : pas de compteur pour lui non plus");
        Check.True(!MeetingInfoRule.ShowsTasks(viewerIsDead: true, isViewer: false, isImpostor: false, roleTasksCount: false, total: 8, AllOn), "Bouffon : ses tâches ne comptent pas");
        Check.True(!MeetingInfoRule.ShowsTasks(viewerIsDead: false, isViewer: true, isImpostor: false, roleTasksCount: false, total: 8, AllOn), "Bouffon vivant : pas de compteur pour lui non plus");
        Check.True(!MeetingInfoRule.ShowsTasks(viewerIsDead: true, isViewer: false, isImpostor: false, roleTasksCount: true, total: 0, AllOn), "Aucune tâche");
    }

    private static void TaskSettingsAreIndependent()
    {
        var onlyDead = AllOff with { TasksWhenDead = true };
        var onlyOwn = AllOff with { OwnTasksWhenAlive = true };

        Check.True(MeetingInfoRule.ShowsTasks(true, false, false, true, 8, onlyDead), "Réglage des morts seul : un mort voit les tâches, sans les rôles");
        Check.True(!MeetingInfoRule.ShowsTasks(false, true, false, true, 8, onlyDead), "Réglage des morts seul : rien pour un vivant");
        Check.True(MeetingInfoRule.ShowsTasks(false, true, false, true, 8, onlyOwn), "Réglage du vivant seul : un vivant voit ses tâches");
        Check.True(!MeetingInfoRule.ShowsTasks(true, true, false, true, 8, onlyOwn), "Réglage du vivant seul : un mort ne voit rien, même pour lui");
        Check.True(!MeetingInfoRule.ShowsTasks(true, false, false, true, 8, AllOn with { TasksWhenDead = false }), "Réglage des morts coupé");
        Check.True(!MeetingInfoRule.ShowsTasks(false, true, false, true, 8, AllOn with { OwnTasksWhenAlive = false }), "Réglage du vivant coupé");
    }

    private static void TaskCount()
    {
        Check.Equal((3, 5), MeetingInfoRule.CountTasks(new[] { true, false, true, true, false }), "Trois tâches faites sur cinq");
        Check.Equal((0, 0), MeetingInfoRule.CountTasks(Array.Empty<bool>()), "Aucune tâche");
        Check.Equal((2, 2), MeetingInfoRule.CountTasks(new[] { true, true }), "Tout est fait");
    }

    private static void LineText()
    {
        Check.Equal("Shérif (3/8)", MeetingInfoRule.Plain("Shérif", (3, 8)), "Journal : rôle et tâches");
        Check.Equal("Imposteur", MeetingInfoRule.Plain("Imposteur", null), "Journal : rôle seul");
        Check.Equal("(3/8)", MeetingInfoRule.Plain(null, (3, 8)), "Journal : tâches seules");
        Check.Equal(string.Empty, MeetingInfoRule.Plain(null, null), "Journal : rien");

        Check.Equal(
            "<color=#F8CD46>Shérif</color> <color=#FAD934>(3/8)</color>",
            MeetingInfoRule.Rich("Shérif", "#F8CD46", (3, 8)),
            "Écran : rôle dans sa couleur, tâches en jaune");
        Check.Equal("<color=#F8CD46>Shérif</color>", MeetingInfoRule.Rich("Shérif", "#F8CD46", null), "Écran : rôle seul");
        Check.Equal("<color=#FAD934>(3/8)</color>", MeetingInfoRule.Rich(null, "#F8CD46", (3, 8)), "Écran : tâches seules, en jaune, sans balise de rôle vide");
        Check.Equal(string.Empty, MeetingInfoRule.Rich(null, "#F8CD46", null), "Écran : rien");
    }

    private static void ColorHex()
    {
        Check.Equal("#F8CD46", MeetingInfoRule.Hex(248, 205, 70), "Or du Shérif");
        Check.Equal("#000A0F", MeetingInfoRule.Hex(0, 10, 15), "Valeurs à un chiffre complétées par un zéro");
    }
}
