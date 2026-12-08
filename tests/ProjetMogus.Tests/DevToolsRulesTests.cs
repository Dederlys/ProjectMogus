using System;
using System.Collections.Generic;
using ProjetMogus.Features.TestPlayers;

namespace ProjetMogus.Tests;

/// <summary>Outils de développement : bouton « Rôle » (changement de rôle et de modificateur) et nom du relevé de carte.</summary>
public static class DevToolsRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Outil « Rôle » : bouton visible comme le bouton « Fin » (hôte local, en partie, joueurs de test)", ShowsButton));
        tests.Add(("Outil « Rôle » : chez l'hôte, changement de rôle refusé hors partie de test, rôle inconnu, réunion ou hôte mort", CheckRole));
        tests.Add(("Outil « Rôle » : à la réception, seul l'hôte vivant change de rôle, pour un rôle connu, en partie", AcceptsRole));
        tests.Add(("Outil « Rôle » : modificateur ajouté s'il manque, retiré s'il est porté, permis mort, refusé en réunion", Modifiers));
        tests.Add(("Outil « Rôle » : un bouton à utilisations limitées repart au réglage, les autres gardent leur compteur", Uses));
        tests.Add(("Boutons « Rôle » et « Fin » : largeur du bouton de la carte, bornée par la case", TopRightScale));
        tests.Add(("Boutons « Rôle » et « Fin » : au bout de la rangée du haut, après le bouton de guide", TopRightOrder));
        tests.Add(("Listes de rôles : ordre alphabétique de la langue affichée, sans les accents, « Aléatoire » en premier", RoleListOrder));
        tests.Add(("Relevé de carte : nom du fichier d'après la carte, nettoyé, sinon l'objet de la carte", MapFileName));
    }

    private static void ShowsButton()
    {
        Check.True(DevRoleRules.ShowsButton(localHost: true, inGame: true, hasTestPlayers: true), "Hôte local en partie de test");
        Check.True(!DevRoleRules.ShowsButton(localHost: false, inGame: true, hasTestPlayers: true), "Pas l'hôte, ou partie en ligne");
        Check.True(!DevRoleRules.ShowsButton(localHost: true, inGame: false, hasTestPlayers: true), "Dans le lobby");
        Check.True(!DevRoleRules.ShowsButton(localHost: true, inGame: true, hasTestPlayers: false), "Sans joueur de test");
    }

    private static void CheckRole()
    {
        Check.Equal(DevRoleRefusal.None, DevRoleRules.CheckRole(buttonShown: true, roleKnown: true, inMeeting: false, hostAlive: true), "Cas normal");
        Check.Equal(DevRoleRefusal.NotTestGame, DevRoleRules.CheckRole(false, true, false, true), "Pas une partie de test");
        Check.Equal(DevRoleRefusal.UnknownRole, DevRoleRules.CheckRole(true, roleKnown: false, false, true), "Rôle inconnu");
        Check.Equal(DevRoleRefusal.Meeting, DevRoleRules.CheckRole(true, true, inMeeting: true, true), "Réunion");
        Check.Equal(DevRoleRefusal.HostDead, DevRoleRules.CheckRole(true, true, false, hostAlive: false), "Hôte mort : pas de résurrection");
        Check.Equal(DevRoleRefusal.Meeting, DevRoleRules.CheckRole(true, true, inMeeting: true, hostAlive: false), "Réunion passe avant la mort");
        Check.True(DevRoleRules.Explain(DevRoleRefusal.HostDead).Contains("mort"), "Explication du refus d'un hôte mort");
    }

    private static void AcceptsRole()
    {
        Check.True(DevRoleRules.AcceptsRole(senderIsHost: true, senderAlive: true, roleKnown: true, gameRunning: true), "Cas normal");
        Check.True(!DevRoleRules.AcceptsRole(senderIsHost: false, true, true, true), "Envoyé par un autre joueur que l'hôte");
        Check.True(!DevRoleRules.AcceptsRole(true, senderAlive: false, true, true), "Hôte mort");
        Check.True(!DevRoleRules.AcceptsRole(true, true, roleKnown: false, true), "Rôle inconnu");
        Check.True(!DevRoleRules.AcceptsRole(true, true, true, gameRunning: false), "Partie finie");
    }

    private static void Modifiers()
    {
        Check.Equal(DevModifierChange.Add, DevRoleRules.ModifierChange(worn: false), "Absent : ajouté");
        Check.Equal(DevModifierChange.Remove, DevRoleRules.ModifierChange(worn: true), "Porté : retiré");
        Check.Equal(DevRoleRefusal.None, DevRoleRules.CheckModifier(buttonShown: true, inMeeting: false), "Hors réunion, même mort");
        Check.Equal(DevRoleRefusal.Meeting, DevRoleRules.CheckModifier(true, inMeeting: true), "Réunion");
        Check.Equal(DevRoleRefusal.NotTestGame, DevRoleRules.CheckModifier(buttonShown: false, false), "Pas une partie de test");
    }

    private static void Uses()
    {
        Check.Equal(3, DevRoleRules.UsesAfterChange(limitedUses: true, maxUses: 3, usesLeft: 0), "Menottes de l'Adjoint : remises au réglage");
        Check.Equal(1, DevRoleRules.UsesAfterChange(true, 1, 1), "Bouclier du Médecin déjà plein");
        Check.Equal(0, DevRoleRules.UsesAfterChange(true, -2, 5), "Réglage négatif ramené à zéro");
        Check.Equal(7, DevRoleRules.UsesAfterChange(limitedUses: false, maxUses: 0, usesLeft: 7), "Bouton sans limite : compteur gardé");
    }

    private static void TopRightScale()
    {
        Check.True(Near(0.7f / 1.12f, TopRightButtonRules.Scale(mapWidth: 0.7f, iconWidth: 1.12f, cellWidth: 0.85f)), "Même largeur que la carte");
        Check.True(Near(0.85f * 0.95f, TopRightButtonRules.Scale(3f, 1f, 0.85f)), "Carte plus large que la case : bornée");
        Check.True(Near(0.85f * 0.65f, TopRightButtonRules.Scale(0.1f, 1f, 0.85f)), "Carte minuscule : reste touchable");
        Check.True(Near(0.85f * 0.95f, TopRightButtonRules.Scale(0f, 1f, 0.85f)), "Carte introuvable : largeur maximale");
        Check.True(Near(0f, TopRightButtonRules.Scale(0.7f, 0f, 0.85f)), "Icône sans largeur : pas d'échelle");
        Check.True(Near(0f, TopRightButtonRules.Scale(0.7f, 1f, 0f)), "Case sans largeur : pas d'échelle");
    }

    private static void TopRightOrder()
    {
        Check.True(TopRightButtonRules.MustMove(inRow: false, index: 5, guideIndex: 2), "Pas encore dans la rangée");
        Check.True(TopRightButtonRules.MustMove(inRow: true, index: 3, guideIndex: 5), "Guide remis après le bouton");
        Check.True(!TopRightButtonRules.MustMove(inRow: true, index: 5, guideIndex: 2), "Déjà en place");
        Check.True(!TopRightButtonRules.MustMove(inRow: true, index: 3, guideIndex: -1), "Guide dans une autre rangée");
    }

    private static bool Near(float expected, float actual) => Math.Abs(expected - actual) < 0.001f;

    private static void RoleListOrder()
    {
        Sorted("Aléatoire, Adjoint, Devin gentil, Devin maléfique, Échangeur, Éclaireur, Équipier, Farceur, Médecin, Médium, Morphling, Voleur",
            "Aléatoire", "Imposteur", "français");
        Sorted("Random, Arsonist, Bounty Hunter, Crewmate, Deputy, Impostor, Sheriff, Thief", "Random", "Swapper", "anglais");

        // Le même choix épinglé reste premier quand la liste déjà triée repasse dans une autre langue.
        Check.Equal("0,2,1", string.Join(",", RoleListRules.Order(new[] { "Random", "Thief", "Crewmate" }, pinned: 0)), "Places rendues");
        Check.Equal("equipier", RoleListRules.SortKey("Équipier"), "Accent et majuscule ignorés");

        // Mélange la liste attendue (plus un nom), la trie, et compare ; le nom ajouté doit tomber à sa place.
        static void Sorted(string expected, string pinned, string added, string language)
        {
            var names = new List<string>(expected.Split(", ")) { added };
            names.Reverse();
            var sorted = new List<string>();
            foreach (var index in RoleListRules.Order(names, names.IndexOf(pinned))) sorted.Add(names[index]);

            Check.Equal(pinned, sorted[0], $"Épinglé en premier ({language})");
            var place = sorted.IndexOf(added);
            Check.True(string.CompareOrdinal(RoleListRules.SortKey(sorted[place - 1]), RoleListRules.SortKey(added)) < 0, $"{added} après {sorted[place - 1]} ({language})");
            sorted.Remove(added);
            Check.Equal(expected, string.Join(", ", sorted), $"Ordre {language}");
        }
    }

    private static void MapFileName()
    {
        Check.Equal("ProjetMogus-carte-Fungle.txt", MapDumpRules.FileName("Fungle", "FungleShip(Clone)"), "The Fungle");
        Check.Equal("ProjetMogus-carte-MiraHQ.txt", MapDumpRules.FileName("MiraHQ", null), "Mira HQ");
        Check.Equal("ProjetMogus-carte-FungleShip_Clone.txt", MapDumpRules.FileName(null, "FungleShip(Clone)"), "Sans nom de carte : objet de la carte");
        Check.Equal("ProjetMogus-carte-Ma_carte.txt", MapDumpRules.FileName("Ma carte/\\:*?", "x"), "Caractères interdits retirés");
        Check.Equal("ProjetMogus-carte-inconnue.txt", MapDumpRules.FileName("  ", "///"), "Rien d'utilisable");
    }
}
