using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Deputy;
using ProjetMogus.Features.Roles.Thief;

namespace ProjetMogus.Tests;

/// <summary>Voleur : qui il peut voler, ce qui arrive sinon, quand le vol est retenu.</summary>
public static class ThiefRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Voleur : vole un imposteur, le Shérif selon le réglage ; toute autre cible le tue ; le bouclier arrête tout", Resolve));
        tests.Add(("Voleur : vol retenu seulement du Voleur vivant, sur un vivant, hors réunion ; pas de victoire en Voleur", Accepts));
        tests.Add(("Voleur : étape de ses tâches (rien volé, Shérif volé, imposteur volé, mort sans vol)", Stages));
        tests.Add(("Voleur : ses tâches comptent seulement devenu équipier ; consoles ouvertes en Voleur et en équipier, fermées en imposteur et mort", Tasks));
        tests.Add(("Voleur : le résumé écrit « Voleur → rôle volé », « rôle → Déchu » pour sa victime, « Adjoint → Shérif » pour un promu", History));
    }

    private static void History()
    {
        Check.Equal("Ninja", ThiefRules.RoleHistory("Ninja", "Voleur", "Déchu", wasThief: false, wasRobbed: false), "Joueur ordinaire");
        Check.Equal("Voleur → Ninja", ThiefRules.RoleHistory("Ninja", "Voleur", "Déchu", wasThief: true, wasRobbed: false), "Ancien Voleur");
        Check.Equal("Ninja → Déchu", ThiefRules.RoleHistory("Ninja", "Voleur", "Déchu", wasThief: false, wasRobbed: true), "Victime du Voleur");
        Check.Equal("Voleur → Ninja → Déchu", ThiefRules.RoleHistory("Ninja", "Voleur", "Déchu", true, true), "Ancien Voleur volé à son tour");

        string Promoted(bool promoted, bool robbed) =>
            ThiefRules.RoleHistory(DeputyRules.RoleHistory("Shérif", "Adjoint", promoted), "Voleur", "Déchu", wasThief: false, robbed);
        Check.Equal("Shérif", Promoted(promoted: false, robbed: false), "Shérif depuis le début");
        Check.Equal("Adjoint → Shérif", Promoted(promoted: true, robbed: false), "Adjoint promu");
        Check.Equal("Adjoint → Shérif → Déchu", Promoted(promoted: true, robbed: true), "Adjoint promu, puis volé (partie du 7 décembre)");
    }

    private static void Stages()
    {
        Check.Equal(ThiefTaskStage.Thief, ThiefRules.StageOf(stole: false, stolenRoleIsImpostor: false, isDead: false), "Encore Voleur");
        Check.Equal(ThiefTaskStage.DiedAsThief, ThiefRules.StageOf(false, false, isDead: true), "Mort sans avoir volé");
        Check.Equal(ThiefTaskStage.BecameCrewmate, ThiefRules.StageOf(stole: true, stolenRoleIsImpostor: false, false), "Shérif volé");
        Check.Equal(ThiefTaskStage.BecameImpostor, ThiefRules.StageOf(true, stolenRoleIsImpostor: true, false), "Imposteur volé");
        Check.Equal(ThiefTaskStage.BecameCrewmate, ThiefRules.StageOf(true, false, isDead: true), "Ancien Voleur devenu Shérif, mort : fantôme d'équipier");
        Check.Equal(ThiefTaskStage.BecameImpostor, ThiefRules.StageOf(true, true, isDead: true), "Ancien Voleur devenu imposteur, mort");
    }

    private static void Tasks()
    {
        var thief = ThiefRules.TasksAt(ThiefTaskStage.Thief);
        Check.True(!thief.CountForCrew && thief.OpensTaskConsoles, "Voleur : tâches faisables, hors du décompte");
        var crew = ThiefRules.TasksAt(ThiefTaskStage.BecameCrewmate);
        Check.True(crew.CountForCrew && crew.OpensTaskConsoles, "Devenu Shérif : tâches comptées et faisables");
        var impostor = ThiefRules.TasksAt(ThiefTaskStage.BecameImpostor);
        Check.True(!impostor.CountForCrew && !impostor.OpensTaskConsoles, "Devenu imposteur : rien à finir, consoles fermées");
        var dead = ThiefRules.TasksAt(ThiefTaskStage.DiedAsThief);
        Check.True(!dead.CountForCrew && !dead.OpensTaskConsoles, "Mort sans vol : fantôme neutre sans tâches");

        Check.True(ThiefRules.CanUseConsole(ThiefTaskStage.Thief, consoleAllowsImpostors: false), "Voleur : console de tâche ouverte");
        Check.True(!ThiefRules.CanUseConsole(ThiefTaskStage.BecameImpostor, false), "Imposteur : console de tâche fermée");
        Check.True(ThiefRules.CanUseConsole(ThiefTaskStage.BecameImpostor, consoleAllowsImpostors: true), "Imposteur : réparation de sabotage permise");
        Check.True(!ThiefRules.CanUseConsole(ThiefTaskStage.DiedAsThief, false), "Mort sans vol : console de tâche fermée");

        // Cohérent avec les règles du neutre mort : ses tâches sortent du décompte.
        Check.True(ProjetMogus.Features.Roles.NeutralGhostRules.LosesTasks(newRoleIsGhost: true, wasNeutral: true), "Voleur mort : tâches retirées par NeutralGhosts");
    }

    private static void Resolve()
    {
        Check.Equal(ThiefOutcome.Steals, ThiefRules.Resolve(targetIsImpostor: true, targetIsSheriff: false, canStealSheriff: true, targetShielded: false), "Imposteur");
        Check.Equal(ThiefOutcome.Steals, ThiefRules.Resolve(true, false, canStealSheriff: false, false), "Imposteur, même Shérif non volable");
        Check.Equal(ThiefOutcome.Steals, ThiefRules.Resolve(false, targetIsSheriff: true, canStealSheriff: true, false), "Shérif, réglage actif");
        Check.Equal(ThiefOutcome.ThiefDies, ThiefRules.Resolve(false, targetIsSheriff: true, canStealSheriff: false, false), "Shérif, réglage coupé : le Voleur meurt");
        Check.Equal(ThiefOutcome.ThiefDies, ThiefRules.Resolve(false, false, true, false), "Équipier ou neutre : le Voleur meurt");
        Check.Equal(ThiefOutcome.ShieldStops, ThiefRules.Resolve(true, false, true, targetShielded: true), "Imposteur protégé : rien");
        Check.Equal(ThiefOutcome.ShieldStops, ThiefRules.Resolve(false, false, true, targetShielded: true), "Équipier protégé : rien, le Voleur survit");
    }

    private static void Accepts()
    {
        Check.True(ThiefRules.AcceptsSteal(senderIsThief: true, senderAlive: true, targetAlive: true, inMeeting: false), "Cas normal");
        Check.True(!ThiefRules.AcceptsSteal(senderIsThief: false, true, true, false), "Pas le Voleur (ou déjà un autre rôle)");
        Check.True(!ThiefRules.AcceptsSteal(true, senderAlive: false, true, false), "Voleur mort");
        Check.True(!ThiefRules.AcceptsSteal(true, true, targetAlive: false, false), "Cible morte ou inconnue");
        Check.True(!ThiefRules.AcceptsSteal(true, true, true, inMeeting: true), "En réunion");
        Check.True(!ThiefRules.WinsAsThief(), "Tant qu'il est Voleur, il ne gagne pas");

        // La victime du Voleur n'a plus de camp : mêmes règles qu'un neutre mort.
        Check.True(ProjetMogus.Features.Roles.NeutralGhostRules.HasNoTeam(wasNeutral: false, wasRobbed: true), "Joueur volé : plus de camp");
        Check.True(ProjetMogus.Features.Roles.NeutralGhostRules.HasNoTeam(wasNeutral: true, wasRobbed: false), "Neutre : pas de camp");
        Check.True(!ProjetMogus.Features.Roles.NeutralGhostRules.HasNoTeam(false, false), "Équipier ou imposteur ordinaire : garde son camp");
        Check.True(!ProjetMogus.Features.Roles.NeutralGhostRules.KeepsWin(wasNeutral: true, isDead: true, modGameOver: false), "Joueur volé, mort : retiré des gagnants de son ancien camp");
    }
}
