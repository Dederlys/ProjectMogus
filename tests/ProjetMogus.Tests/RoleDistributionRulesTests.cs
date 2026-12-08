using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Features.Roles.Distribution;

namespace ProjetMogus.Tests;

/// <summary>Tirage des rôles par camp : garantis, poids, sans remise, bornes, cas vides, rôles forcés.</summary>
public static class RoleDistributionRulesTests
{
    private const int Crewmate = 0;
    private const int Impostor = 1;
    // Rôles du mod, de numéros quelconques hors de ceux du jeu.
    private const int Sheriff = 100;
    private const int Mayor = 101;
    private const int Medic = 102;
    private const int Jester = 110;
    private const int Arsonist = 111;
    private const int Ninja = 120;
    private const int Bomber = 121;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Tirage par camp : les rôles à 100 % passent d'abord, quel que soit le hasard", GuaranteedFirst));
        tests.Add(("Tirage par camp : plus de rôles à 100 % que de places, tirés au sort entre eux", TooManyGuaranteed));
        tests.Add(("Tirage par camp : un rôle à 50 sort deux fois plus souvent qu'un rôle à 25", Weights));
        tests.Add(("Tirage par camp : sans remise, un rôle de nombre 2 compte pour deux exemplaires", WithoutReplacement));
        tests.Add(("Tirage par camp : nombre 0 ou chance 0, jamais tiré", ZeroNeverDrawn));
        tests.Add(("Tirage par camp : le hasard fixé désigne le rôle attendu, et le journal le dit", FixedRandomAndJournal));
        tests.Add(("Tirage par camp : bornes (au moins un équipier, rôles pas plus nombreux que les joueurs du camp)", Bounds));
        tests.Add(("Tirage par camp : nombre exact de neutres, imposteurs du jeu respectés, un rôle par joueur", ExactCounts));
        tests.Add(("Tirage par camp : chaque joueur, hôte compris, a la même chance d'être imposteur ou neutre", FairBetweenPlayers));
        tests.Add(("Tirage par camp : pas assez de rôles neutres, les places manquantes restent dans l'équipage", MissingNeutrals));
        tests.Add(("Tirage par camp : cas vides (aucun joueur, aucun rôle, tout à 0)", EmptyCases));
        tests.Add(("Tirage par camp : rôle forcé, il passe avant et occupe une place de son camp", ForcedExactRole));
        tests.Add(("Tirage par camp : neutre forcé avec 0 neutre réglé, il l'est quand même", ForcedNeutralBeyondSetting));
        tests.Add(("Tirage par camp : camp forcé, et deux imposteurs voulus pour une place", ForcedCamps));
        tests.Add(("Répartition, signalement : rien à signaler quand tout peut être tenu", CheckNothing));
        tests.Add(("Répartition, signalement : neutres impossibles à ce nombre de joueurs", CheckNeutralPlayers));
        tests.Add(("Répartition, signalement : plus de rôles d'équipier ou d'imposteur que de joueurs du camp", CheckTooFewPlayers));
        tests.Add(("Répartition, signalement : pas assez de rôles réglés dans un camp", CheckTooFewRoles));
        tests.Add(("Répartition, signalement : d'accord avec le tirage sur toutes les combinaisons", CheckAgreesWithDraw));
        tests.Add(("Plafond des rôles d'imposteur : jamais plus que d'imposteurs, rien si le nombre est inconnu", CapValue));
        tests.Add(("Plafond des rôles d'imposteur : avertissement à la réduction, retiré quand la valeur redevient permise", CapNotices));
    }

    private static readonly DrawableRole[] Plenty =
    {
        Role(Sheriff, RoleCamp.Crewmate, 1, 50), Role(Mayor, RoleCamp.Crewmate, 1, 50), Role(Medic, RoleCamp.Crewmate, 2, 50),
        Role(Jester, RoleCamp.Neutral, 1, 50), Role(Arsonist, RoleCamp.Neutral, 1, 50),
        Role(Ninja, RoleCamp.Impostor, 1, 50), Role(Bomber, RoleCamp.Impostor, 1, 50),
    };

    private static void CheckNothing()
    {
        Check.Equal(0, RoleDistributionRules.Check(10, 2, new DistributionSettings(4, 2, 2), Plenty).Count, "10 joueurs, 4/2/2, rôles en nombre");
        Check.Equal(0, RoleDistributionRules.Check(10, 2, new DistributionSettings(0, 0, 0), Array.Empty<DrawableRole>()).Count, "Tout à 0 : rien à signaler");
    }

    private static void CheckNeutralPlayers()
    {
        // 4 joueurs, 1 imposteur : 3 non-imposteurs, au plus 2 neutres.
        var gaps = RoleDistributionRules.Check(4, 1, new DistributionSettings(0, 3, 0), new[] { Role(Jester, RoleCamp.Neutral, 3, 50) });
        Check.True(gaps.SequenceEqual(new[] { new DistributionGap(GapKind.NeutralPlayers, 3, 2) }), $"3 neutres demandés, 2 possibles ; obtenu {string.Join(", ", gaps)}");
        Check.True(RoleDistributionRules.Describe(gaps[0], 4).Contains("3 rôle(s) neutre(s) demandé(s), 2 possible(s) à 4 joueurs"), "Texte du journal");
    }

    private static void CheckTooFewPlayers()
    {
        // 5 joueurs, 1 imposteur, 1 neutre : 3 équipiers.
        var gaps = RoleDistributionRules.Check(5, 1, new DistributionSettings(4, 1, 3), Plenty);
        Check.True(gaps.Contains(new DistributionGap(GapKind.CrewmatePlayers, 4, 3)), "4 rôles d'équipier, 3 équipiers");
        Check.True(gaps.Contains(new DistributionGap(GapKind.ImpostorPlayers, 3, 1)), "3 rôles d'imposteur, 1 imposteur");
        Check.Equal(2, gaps.Count, "Pas d'autre écart (assez de rôles réglés pour les places possibles)");
    }

    private static void CheckTooFewRoles()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 50), Role(Mayor, RoleCamp.Crewmate, 1, 0), Role(Ninja, RoleCamp.Impostor, 0, 100), Role(Bomber, RoleCamp.Impostor, 1, 100), Role(Jester, RoleCamp.Neutral, 1, 50) };
        var gaps = RoleDistributionRules.Check(10, 3, new DistributionSettings(3, 2, 3), roles);
        Check.True(gaps.Contains(new DistributionGap(GapKind.CrewmateRoles, 3, 1)), "3 rôles d'équipier, 1 réglé (le Maire est à chance 0)");
        Check.True(gaps.Contains(new DistributionGap(GapKind.ImpostorRoles, 3, 1)), "3 rôles d'imposteur, 1 réglé (le Ninja est à nombre 0)");
        Check.True(gaps.Contains(new DistributionGap(GapKind.NeutralRoles, 2, 1)), "2 neutres, 1 rôle neutre réglé");
        Check.Equal(3, gaps.Count, "Trois écarts");
    }

    // Pour toute combinaison, le signalement dit « rien » exactement quand le tirage donne les
    // nombres demandés, et ses « possibles » sont ce que le tirage donne.
    private static void CheckAgreesWithDraw()
    {
        var random = new Random(18);
        for (var players = 1; players <= 12; players++)
        for (var impostors = 0; impostors <= 3; impostors++)
        for (var crew = 0; crew <= 5; crew += 2)
        for (var neutral = 0; neutral <= 3; neutral++)
        for (var imp = 0; imp <= 3; imp++)
        {
            var settings = new DistributionSettings(crew, neutral, imp);
            var gaps = RoleDistributionRules.Check(players, impostors, settings, Plenty);
            var result = Run(players, impostors, settings, Plenty, random.Next);
            var roles = result.Assignments.Select(a => a.Role).ToList();
            var neutralsDrawn = result.Camps.Count(c => c.Value == RoleCamp.Neutral);
            var crewDrawn = roles.Count(r => r == Sheriff || r == Mayor || r == Medic);
            var impDrawn = roles.Count(r => r == Ninja || r == Bomber);
            var where = $"{players} joueurs, {impostors} imp., réglages {crew}/{neutral}/{imp}";

            Check.Equal(gaps.Count == 0, neutralsDrawn == neutral && crewDrawn == crew && impDrawn == imp, $"Signalement et tirage d'accord ({where})");
            Check.Equal(Possible(GapKind.NeutralPlayers, GapKind.NeutralRoles, neutral), neutralsDrawn, $"Neutres possibles = neutres tirés ({where})");
            Check.Equal(Possible(GapKind.CrewmatePlayers, GapKind.CrewmateRoles, crew), crewDrawn, $"Rôles d'équipier possibles = tirés ({where})");
            Check.Equal(Possible(GapKind.ImpostorPlayers, GapKind.ImpostorRoles, imp), impDrawn, $"Rôles d'imposteur possibles = tirés ({where})");

            int Possible(GapKind players, GapKind rolesKind, int wanted)
            {
                var value = wanted;
                foreach (var gap in gaps)
                {
                    if (gap.Kind == players || gap.Kind == rolesKind) value = Math.Min(value, gap.Possible);
                }

                return value;
            }
        }
    }

    private static void CapValue()
    {
        Check.Equal<int?>(1, ImpostorRoleCapRules.Cap(1, 3), "1 imposteur");
        Check.Equal<int?>(3, ImpostorRoleCapRules.Cap(3, 3), "3 imposteurs");
        Check.Equal<int?>(3, ImpostorRoleCapRules.Cap(5, 3), "Pas au-delà de la borne du réglage");
        Check.Equal<int?>(null, ImpostorRoleCapRules.Cap(0, 3), "Nombre inconnu : pas de plafond");
    }

    private static void CapNotices()
    {
        Check.Equal<CapNotice?>(null, ImpostorRoleCapRules.NextNotice(null, 1, 1), "Au plafond : rien à signaler");
        var first = ImpostorRoleCapRules.NextNotice(null, 3, 2);
        Check.Equal<CapNotice?>(new CapNotice(3, 2), first, "3 demandés, 2 imposteurs");
        Check.Equal(first, ImpostorRoleCapRules.NextNotice(first, 2, 2), "Il reste affiché au contrôle suivant");
        var second = ImpostorRoleCapRules.NextNotice(first, 2, 1);
        Check.Equal<CapNotice?>(new CapNotice(3, 1), second, "Deux baisses de suite : une seule, depuis 3");
        Check.Equal(second, ImpostorRoleCapRules.NextNotice(second, 1, 2), "2 imposteurs : la valeur de départ (3) n'est toujours pas permise");
        Check.Equal<CapNotice?>(null, ImpostorRoleCapRules.NextNotice(second, 1, 3), "3 imposteurs : plus rien à signaler");
    }

    private static DrawableRole Role(int role, RoleCamp camp, int count, int chance) =>
        new(role, $"R{role}", camp, count, chance);

    private static DistributionResult Run(
        int players, int impostors, DistributionSettings settings, IReadOnlyList<DrawableRole> roles,
        Func<int, int> next, IReadOnlyList<ForcedPlacement>? forced = null) =>
        RoleDistributionRules.Distribute(
            Enumerable.Range(0, players).ToList(), impostors, settings, roles, forced ?? Array.Empty<ForcedPlacement>(),
            Crewmate, Impostor, next, id => $"J{id}", role => $"R{role}");

    private static void GuaranteedFirst()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 50), Role(Mayor, RoleCamp.Crewmate, 1, 100), Role(Medic, RoleCamp.Crewmate, 1, 100) };
        var random = new Random(1);
        for (var i = 0; i < 200; i++)
        {
            var drawn = RoleDistributionRules.DrawCamp("Équipier", roles, 2, random.Next, new List<string>());
            Check.True(drawn.Contains(Mayor) && drawn.Contains(Medic) && drawn.Count == 2, "Les deux rôles à 100 % prennent les deux places");
        }
    }

    private static void TooManyGuaranteed()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 100), Role(Mayor, RoleCamp.Crewmate, 1, 100), Role(Medic, RoleCamp.Crewmate, 1, 100), Role(10, RoleCamp.Crewmate, 1, 90) };
        var random = new Random(2);
        var seen = new HashSet<int>();
        for (var i = 0; i < 300; i++)
        {
            var drawn = RoleDistributionRules.DrawCamp("Équipier", roles, 2, random.Next, new List<string>());
            Check.Equal(2, drawn.Distinct().Count(), "Deux rôles différents");
            Check.True(!drawn.Contains(10), "Le rôle à 90 % ne passe pas devant ceux à 100 %");
            seen.UnionWith(drawn);
        }

        Check.Equal(3, seen.Count, "Chacun des trois rôles à 100 % sort au moins une fois");
    }

    private static void Weights()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 50), Role(Mayor, RoleCamp.Crewmate, 1, 25) };
        var random = new Random(3);
        var sheriff = 0;
        const int Draws = 30000;
        for (var i = 0; i < Draws; i++)
        {
            if (RoleDistributionRules.DrawCamp("Équipier", roles, 1, random.Next, new List<string>())[0] == Sheriff) sheriff++;
        }

        Check.Near(2.0 / 3.0, sheriff / (double)Draws, 0.015, "Part du rôle à 50 face au rôle à 25");
    }

    private static void WithoutReplacement()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 10), Role(Mayor, RoleCamp.Crewmate, 2, 10), Role(Medic, RoleCamp.Crewmate, 1, 10) };
        var random = new Random(4);
        for (var i = 0; i < 200; i++)
        {
            var drawn = RoleDistributionRules.DrawCamp("Équipier", roles, 10, random.Next, new List<string>());
            Check.Equal(4, drawn.Count, "Quatre exemplaires en tout, pas plus");
            Check.Equal(1, drawn.Count(r => r == Sheriff), "Le Shérif une seule fois");
            Check.Equal(2, drawn.Count(r => r == Mayor), "Le Maire deux fois (nombre 2)");
        }
    }

    private static void ZeroNeverDrawn()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 0, 100), Role(Mayor, RoleCamp.Crewmate, 3, 0), Role(Medic, RoleCamp.Crewmate, 1, 1) };
        var random = new Random(5);
        for (var i = 0; i < 200; i++)
        {
            var drawn = RoleDistributionRules.DrawCamp("Équipier", roles, 5, random.Next, new List<string>());
            Check.True(drawn.SequenceEqual(new[] { Medic }), "Seul le rôle de nombre et de chance non nuls sort");
        }
    }

    private static void FixedRandomAndJournal()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 50), Role(Mayor, RoleCamp.Crewmate, 1, 25), Role(Medic, RoleCamp.Crewmate, 1, 100) };
        // Tirages successifs : 60 sur 75 désigne le Maire (0-49 Shérif, 50-74 Maire).
        var rolls = new Queue<int>(new[] { 60 });
        var journal = new List<string>();
        var drawn = RoleDistributionRules.DrawCamp("Équipier", roles, 2, _ => rolls.Dequeue(), journal);
        Check.True(drawn.SequenceEqual(new[] { Medic, Mayor }), $"Médecin garanti puis Maire, obtenu {string.Join(",", drawn)}");
        Check.True(journal.Any(line => line.Contains("R102 garanti à 100 %")), "Le journal note le rôle garanti");
        Check.True(journal.Any(line => line.Contains("R101 tiré au poids 25 parmi R100 50, R101 25 (total 75)")), "Le journal note le tirage au poids");
    }

    private static void Bounds()
    {
        Check.Equal((1, 3, 1), RoleDistributionRules.Bounds(5, 1, 5), "5 joueurs, 1 imposteur, 5 neutres voulus");
        Check.Equal((2, 0, 0), RoleDistributionRules.Bounds(2, 3, 1), "Imposteurs bornés au nombre de joueurs");
        Check.Equal((0, 0, 0), RoleDistributionRules.Bounds(0, 1, 2), "Aucun joueur");
        Check.Equal((1, 0, 1), RoleDistributionRules.Bounds(2, 1, 1), "Un seul non-imposteur : il reste équipier");

        var roles = new[] { Role(Ninja, RoleCamp.Impostor, 1, 100), Role(Bomber, RoleCamp.Impostor, 1, 100), Role(Sheriff, RoleCamp.Crewmate, 1, 100), Role(Mayor, RoleCamp.Crewmate, 1, 100) };
        var result = Run(3, 1, new DistributionSettings(15, 0, 3), roles, new Random(6).Next);
        var assigned = result.Assignments.Select(a => a.Role).ToList();
        Check.Equal(1, assigned.Count(r => r == Ninja || r == Bomber), "Un seul rôle d'imposteur pour un seul imposteur");
        Check.Equal(2, assigned.Count(r => r == Sheriff || r == Mayor), "Deux rôles d'équipier pour deux équipiers");
    }

    private static void ExactCounts()
    {
        var roles = new[]
        {
            Role(Sheriff, RoleCamp.Crewmate, 1, 40), Role(Mayor, RoleCamp.Crewmate, 1, 40), Role(Medic, RoleCamp.Crewmate, 1, 40),
            Role(Jester, RoleCamp.Neutral, 1, 30), Role(Arsonist, RoleCamp.Neutral, 1, 30),
            Role(Ninja, RoleCamp.Impostor, 1, 50), Role(Bomber, RoleCamp.Impostor, 1, 50),
        };
        var random = new Random(7);
        for (var i = 0; i < 300; i++)
        {
            var result = Run(10, 2, new DistributionSettings(2, 2, 1), roles, random.Next);
            Check.Equal(10, result.Assignments.Count, "Un rôle par joueur");
            Check.Equal(10, result.Assignments.Select(a => a.PlayerId).Distinct().Count(), "Chaque joueur une seule fois");
            Check.Equal(2, result.Camps.Count(c => c.Value == RoleCamp.Impostor), "Deux imposteurs, comme le jeu");
            Check.Equal(2, result.Camps.Count(c => c.Value == RoleCamp.Neutral), "Exactement deux neutres");
            var assigned = result.Assignments.Select(a => a.Role).ToList();
            Check.Equal(1, assigned.Count(r => r == Ninja || r == Bomber), "Un rôle d'imposteur");
            Check.Equal(1, assigned.Count(r => r == Impostor), "L'autre imposteur reste simple Imposteur");
            Check.Equal(2, assigned.Count(r => r == Jester || r == Arsonist), "Deux rôles neutres");
            Check.Equal(2, assigned.Count(r => r == Sheriff || r == Mayor || r == Medic), "Deux rôles d'équipier");
            Check.Equal(4, assigned.Count(r => r == Crewmate), "Les autres équipiers restent simples Équipiers");
            foreach (var (player, role) in result.Assignments)
            {
                var camp = result.Camps[player];
                if (role == Jester || role == Arsonist) Check.Equal(RoleCamp.Neutral, camp, "Un rôle neutre va à un joueur neutre");
                if (role == Ninja || role == Bomber || role == Impostor) Check.Equal(RoleCamp.Impostor, camp, "Un rôle d'imposteur va à un imposteur");
            }
        }
    }

    // Réglages de la soirée du 7 décembre 2026, où l'hôte (joueur 0) a été imposteur quatre fois
    // de suite : 4 joueurs, 1 imposteur, 1 neutre.
    private static void FairBetweenPlayers()
    {
        const int Players = 4;
        const int Draws = 40000;
        var random = new Random(19);
        var impostor = new int[Players];
        var neutral = new int[Players];
        for (var i = 0; i < Draws; i++)
        {
            var result = Run(Players, 1, new DistributionSettings(2, 1, 1), Plenty, random.Next);
            foreach (var (player, camp) in result.Camps)
            {
                if (camp == RoleCamp.Impostor) impostor[player]++;
                if (camp == RoleCamp.Neutral) neutral[player]++;
            }

            if (i > 0) continue;
            var first = result.Camps.Single(c => c.Value == RoleCamp.Impostor).Key;
            Check.True(result.Journal.Any(line => line.StartsWith($"Ordre des joueurs tiré au sort, à chances égales : J{first}, ")),
                "Le journal donne l'ordre tiré, l'imposteur en premier");
        }

        for (var player = 0; player < Players; player++)
        {
            Check.Near(0.25, impostor[player] / (double)Draws, 0.01, $"Part des parties où le joueur {player} est imposteur");
            Check.Near(0.25, neutral[player] / (double)Draws, 0.01, $"Part des parties où le joueur {player} est neutre");
        }
    }

    private static void MissingNeutrals()
    {
        var roles = new[] { Role(Jester, RoleCamp.Neutral, 1, 100), Role(Arsonist, RoleCamp.Neutral, 0, 100) };
        var result = Run(8, 1, new DistributionSettings(0, 2, 0), roles, new Random(8).Next);
        Check.Equal(1, result.Camps.Count(c => c.Value == RoleCamp.Neutral), "Un seul neutre : un seul rôle neutre réglé");
        Check.Equal(6, result.Camps.Count(c => c.Value == RoleCamp.Crewmate), "La place manquante reste dans l'équipage");
        Check.True(result.Journal.Any(line => line.StartsWith("Seulement 1 joueur(s) neutre(s) pour 2 demandé(s)")), "Le journal dit pourquoi");
    }

    private static void EmptyCases()
    {
        var none = Run(0, 1, new DistributionSettings(4, 1, 1), Array.Empty<DrawableRole>(), _ => 0);
        Check.Equal(0, none.Assignments.Count, "Aucun joueur, aucune attribution");

        var plain = Run(6, 1, new DistributionSettings(4, 1, 1), Array.Empty<DrawableRole>(), new Random(9).Next);
        Check.Equal(5, plain.Assignments.Count(a => a.Role == Crewmate), "Sans rôle réglé : cinq simples Équipiers");
        Check.Equal(1, plain.Assignments.Count(a => a.Role == Impostor), "et un simple Imposteur");

        var zero = Run(6, 1, new DistributionSettings(0, 0, 0), new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 100), Role(Ninja, RoleCamp.Impostor, 1, 100), Role(Jester, RoleCamp.Neutral, 1, 100) }, new Random(10).Next);
        Check.True(zero.Assignments.All(a => a.Role == Crewmate || a.Role == Impostor), "Réglages à 0 : même un rôle à 100 % ne sort pas");

        var noImpostor = Run(4, 0, new DistributionSettings(1, 0, 1), new[] { Role(Ninja, RoleCamp.Impostor, 1, 100) }, new Random(11).Next);
        Check.True(noImpostor.Assignments.All(a => a.Role != Ninja && a.Role != Impostor), "Aucun imposteur : aucun rôle d'imposteur");
    }

    private static void ForcedExactRole()
    {
        var roles = new[] { Role(Sheriff, RoleCamp.Crewmate, 1, 100), Role(Mayor, RoleCamp.Crewmate, 1, 100), Role(Ninja, RoleCamp.Impostor, 1, 100) };
        var forced = new[] { new ForcedPlacement(3, RoleCamp.Crewmate, Sheriff, "l'hôte") };
        var random = new Random(12);
        for (var i = 0; i < 100; i++)
        {
            var result = Run(6, 1, new DistributionSettings(1, 0, 1), roles, random.Next, forced);
            var assigned = result.Assignments.ToDictionary(a => a.PlayerId, a => a.Role);
            Check.Equal(Sheriff, assigned[3], "L'hôte a son rôle forcé");
            Check.Equal(1, assigned.Values.Count(r => r == Sheriff), "Le Shérif (nombre 1) n'est pas donné une seconde fois");
            Check.Equal(0, assigned.Values.Count(r => r == Mayor), "Le rôle forcé a pris la seule place d'équipier : pas de Maire");
            Check.Equal(1, assigned.Values.Count(r => r == Ninja), "Le camp des imposteurs n'est pas touché");
        }

        // Rôle réglé à 0 : donné quand même, et toujours une place prise.
        var zero = Run(6, 1, new DistributionSettings(2, 0, 0), new[] { Role(Sheriff, RoleCamp.Crewmate, 0, 0), Role(Mayor, RoleCamp.Crewmate, 1, 100), Role(Medic, RoleCamp.Crewmate, 1, 100) }, new Random(13).Next, forced);
        var zeroRoles = zero.Assignments.Select(a => a.Role).ToList();
        Check.Equal(Sheriff, zero.Assignments.Single(a => a.PlayerId == 3).Role, "Rôle à 0 forcé : donné");
        Check.Equal(1, zeroRoles.Count(r => r == Mayor || r == Medic), "Une seule autre place d'équipier sur deux");

        // Imposteur précis forcé.
        var ninja = Run(6, 2, new DistributionSettings(0, 0, 1), new[] { Role(Ninja, RoleCamp.Impostor, 1, 100), Role(Bomber, RoleCamp.Impostor, 1, 100) }, new Random(14).Next,
            new[] { new ForcedPlacement(0, RoleCamp.Impostor, Ninja, "l'hôte") });
        Check.Equal(Ninja, ninja.Assignments.Single(a => a.PlayerId == 0).Role, "L'hôte est Ninja");
        Check.Equal(0, ninja.Assignments.Count(a => a.Role == Bomber), "La seule place de rôle d'imposteur est prise par le Ninja");
        Check.Equal(2, ninja.Camps.Count(c => c.Value == RoleCamp.Impostor), "Toujours deux imposteurs");
    }

    private static void ForcedNeutralBeyondSetting()
    {
        var forced = new[] { new ForcedPlacement(0, RoleCamp.Neutral, Jester, "l'hôte") };
        var result = Run(5, 1, new DistributionSettings(0, 0, 0), new[] { Role(Arsonist, RoleCamp.Neutral, 1, 100) }, new Random(15).Next, forced);
        Check.Equal(Jester, result.Assignments.Single(a => a.PlayerId == 0).Role, "L'hôte est Bouffon");
        Check.Equal(1, result.Camps.Count(c => c.Value == RoleCamp.Neutral), "Un seul neutre : lui");
        Check.Equal(0, result.Assignments.Count(a => a.Role == Arsonist), "Pas d'autre neutre tiré");
    }

    private static void ForcedCamps()
    {
        var random = new Random(16);
        for (var i = 0; i < 100; i++)
        {
            var result = Run(5, 1, new DistributionSettings(0, 1, 0), new[] { Role(Jester, RoleCamp.Neutral, 1, 100) }, random.Next,
                new[] { new ForcedPlacement(4, RoleCamp.Impostor, null, "l'hôte"), new ForcedPlacement(2, RoleCamp.Crewmate, null, "Test 1") });
            Check.Equal(RoleCamp.Impostor, result.Camps[4], "L'hôte est imposteur");
            Check.Equal(RoleCamp.Crewmate, result.Camps[2], "Test 1 reste équipier (pas neutre)");
            Check.Equal(1, result.Camps.Count(c => c.Value == RoleCamp.Impostor), "Un seul imposteur");
        }

        var two = Run(5, 1, new DistributionSettings(0, 0, 0), Array.Empty<DrawableRole>(), new Random(17).Next,
            new[] { new ForcedPlacement(0, RoleCamp.Impostor, null, "l'hôte"), new ForcedPlacement(1, RoleCamp.Impostor, null, "Test 1") });
        Check.Equal(RoleCamp.Impostor, two.Camps[0], "L'hôte passe d'abord");
        Check.Equal(RoleCamp.Crewmate, two.Camps[1], "Plus de place d'imposteur pour Test 1");
        Check.True(two.Journal.Any(line => line.StartsWith("Test 1 : aucune place libre")), "Le journal dit pourquoi");
    }
}
