using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>Camp d'un rôle ou d'un joueur au tirage.</summary>
public enum RoleCamp
{
    Crewmate,
    Neutral,
    Impostor,
}

/// <summary>Rôle qui peut sortir au tirage, avec ses réglages de l'onglet Rôles.</summary>
/// <param name="Role">Numéro du rôle (valeur de RoleTypes côté jeu).</param>
/// <param name="Name">Nom lisible, pour le journal.</param>
/// <param name="Camp">Camp du rôle.</param>
/// <param name="Count">Nombre réglé : autant d'exemplaires possibles dans la partie.</param>
/// <param name="Chance">Probabilité réglée, de 0 à 100.</param>
public readonly record struct DrawableRole(int Role, string Name, RoleCamp Camp, int Count, int Chance);

/// <summary>Joueur placé d'avance par l'outil de test : un camp, et au besoin un rôle précis.</summary>
/// <param name="PlayerId">Joueur visé.</param>
/// <param name="Camp">Camp voulu (celui du rôle précis s'il y en a un).</param>
/// <param name="ExactRole">Rôle précis voulu, ou nul pour le camp seul.</param>
/// <param name="Label">Nom du joueur dans le journal (« l'hôte », « Test 1 »).</param>
public readonly record struct ForcedPlacement(int PlayerId, RoleCamp Camp, int? ExactRole, string Label);

/// <summary>Réglages « Répartition des rôles » de l'hôte.</summary>
/// <param name="CrewmateRoles">Nombre d'équipiers qui reçoivent un rôle spécial.</param>
/// <param name="NeutralRoles">Nombre de joueurs neutres.</param>
/// <param name="ImpostorRoles">Nombre d'imposteurs qui reçoivent un rôle spécial.</param>
public readonly record struct DistributionSettings(int CrewmateRoles, int NeutralRoles, int ImpostorRoles);

/// <summary>Sorte d'écart entre les réglages de répartition et ce que le tirage peut donner.</summary>
public enum GapKind
{
    /// <summary>Plus de neutres demandés que possible (il faut garder au moins un équipier).</summary>
    NeutralPlayers,

    /// <summary>Pas assez de rôles neutres réglés pour les places neutres.</summary>
    NeutralRoles,

    /// <summary>Plus de rôles d'équipier demandés que d'équipiers.</summary>
    CrewmatePlayers,

    /// <summary>Pas assez de rôles d'équipier réglés pour les places.</summary>
    CrewmateRoles,

    /// <summary>Plus de rôles d'imposteur demandés que d'imposteurs.</summary>
    ImpostorPlayers,

    /// <summary>Pas assez de rôles d'imposteur réglés pour les places.</summary>
    ImpostorRoles,
}

/// <summary>Un écart : ce qui est demandé, ce qui est possible.</summary>
public readonly record struct DistributionGap(GapKind Kind, int Requested, int Possible);

/// <summary>Résultat d'un tirage : un rôle par joueur et le détail de chaque étape.</summary>
public sealed class DistributionResult
{
    /// <summary>Un rôle par joueur : imposteurs d'abord, puis neutres, puis équipiers.</summary>
    public List<(int PlayerId, int Role)> Assignments { get; } = new();

    /// <summary>Camp final de chaque joueur.</summary>
    public Dictionary<int, RoleCamp> Camps { get; } = new();

    /// <summary>Ce qui a été décidé, étape par étape, et pourquoi.</summary>
    public List<string> Journal { get; } = new();
}

/// <summary>
/// Tirage des rôles par camp, voulu par l'utilisateur le 4 décembre 2026 : l'hôte fixe le
/// nombre exact de rôles d'équipier, de joueurs neutres et de rôles d'imposteur ; dans chaque
/// camp, les rôles à 100 % passent d'abord, puis les places restantes sont tirées sans remise,
/// avec un poids égal à la probabilité de chaque rôle. S'il y a plus d'exemplaires à 100 % que de
/// places, ils sont servis par tours (<see cref="FairRounds"/>, demande du 8 décembre 2026) : un
/// rôle réglé sur 15 ne prend pas la place des autres.
/// </summary>
/// <remarks>
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests. Le hasard est
/// donné par <c>next(n)</c>, qui rend un entier de 0 à n exclu.
/// </remarks>
public static class RoleDistributionRules
{
    /// <summary>Probabilité à partir de laquelle un rôle est garanti.</summary>
    public const int GuaranteedChance = 100;

    /// <summary>
    /// Nombre de joueurs de chaque camp : imposteurs comme le jeu les a comptés (borné au nombre
    /// de joueurs), neutres pris parmi les autres en laissant au moins un équipier.
    /// </summary>
    public static (int Impostors, int Neutrals, int Crewmates) Bounds(int players, int impostorsFromGame, int neutralsWanted)
    {
        players = Math.Max(0, players);
        var impostors = Math.Clamp(impostorsFromGame, 0, players);
        var others = players - impostors;
        var neutrals = Math.Clamp(neutralsWanted, 0, Math.Max(0, others - 1));
        return (impostors, neutrals, others - neutrals);
    }

    /// <summary>
    /// Tirage des rôles d'un camp pour un nombre de places donné. Un rôle de nombre ou de
    /// probabilité nuls ne sort jamais ; un rôle de nombre 2 compte pour deux exemplaires.
    /// </summary>
    /// <returns>Les rôles tirés, au plus autant que de places.</returns>
    public static List<int> DrawCamp(
        string campName,
        IEnumerable<DrawableRole> roles,
        int slots,
        Func<int, int> next,
        List<string> journal)
    {
        var drawn = new List<int>();
        var copies = new List<DrawableRole>();
        var listed = new List<string>();
        foreach (var role in roles)
        {
            if (role.Count <= 0) listed.Add($"{role.Name} (nombre 0 : jamais tiré)");
            else if (role.Chance <= 0) listed.Add($"{role.Name} (chance 0 % : jamais tiré)");
            else
            {
                listed.Add($"{role.Name} (nombre {role.Count}, chance {Math.Min(role.Chance, GuaranteedChance)} %)");
                for (var i = 0; i < role.Count; i++) copies.Add(role);
            }
        }

        journal.Add($"{campName} : {Math.Max(0, slots)} place(s) ; rôles réglés : " +
            (listed.Count == 0 ? "aucun" : string.Join(", ", listed)));
        if (slots <= 0)
        {
            journal.Add($"  aucune place de rôle {campName.ToLowerInvariant()} : rien n'est tiré");
            return drawn;
        }

        // 1. Les rôles à 100 % d'abord ; s'il y en a plus que de places, un exemplaire de chacun par tour.
        var guaranteed = copies.Where(role => role.Chance >= GuaranteedChance).ToList();
        if (guaranteed.Count > slots)
        {
            journal.Add($"  {guaranteed.Count} exemplaire(s) à 100 % pour {slots} place(s) ({Describe(guaranteed, withWeight: false)}) : " +
                "un de chaque rôle par tour, dans un ordre tiré au sort");
            var options = guaranteed.GroupBy(role => role.Role).Select(group => (Role: group.First(), Copies: group.Count())).ToList();
            foreach (var index in FairRounds.Order(options.ConvertAll(option => option.Copies), _ => true, next).Take(slots))
            {
                journal.Add($"  {options[index].Role.Name} garanti à 100 %");
                drawn.Add(options[index].Role.Role);
            }

            return drawn;
        }

        foreach (var role in guaranteed)
        {
            journal.Add($"  {role.Name} garanti à 100 %");
            drawn.Add(role.Role);
        }

        // 2. Les places restantes, sans remise, au poids de la probabilité.
        var others = copies.Where(role => role.Chance < GuaranteedChance).ToList();
        while (drawn.Count < slots && others.Count > 0)
        {
            var total = others.Sum(role => role.Chance);
            var roll = next(total);
            var index = 0;
            for (var cumulated = others[0].Chance; roll >= cumulated; cumulated += others[index].Chance) index++;

            journal.Add($"  {others[index].Name} tiré au poids {others[index].Chance} parmi {Describe(others, withWeight: true)} (total {total})");
            drawn.Add(others[index].Role);
            others.RemoveAt(index);
        }

        if (drawn.Count < slots)
        {
            journal.Add($"  seulement {drawn.Count} rôle(s) {campName.ToLowerInvariant()} réglé(s) pour {slots} place(s) : " +
                "plus aucun rôle de ce camp n'a un nombre et une chance au-dessus de 0");
        }

        return drawn;
    }

    /// <summary>Tirage complet : camp de chaque joueur, rôles de chaque camp, puis qui reçoit quoi.</summary>
    /// <param name="players">Joueurs de la partie.</param>
    /// <param name="impostorsFromGame">Nombre d'imposteurs du réglage du jeu, ajusté par le jeu au nombre de joueurs.</param>
    /// <param name="settings">Réglages « Répartition des rôles ».</param>
    /// <param name="roles">Rôles qui peuvent sortir, de tous les camps (hors rôles de base).</param>
    /// <param name="forced">Joueurs placés d'avance par l'outil de test, servis dans l'ordre.</param>
    /// <param name="baseCrewmate">Rôle de simple Équipier.</param>
    /// <param name="baseImpostor">Rôle de simple Imposteur.</param>
    /// <param name="next">Hasard : entier de 0 à n exclu.</param>
    /// <param name="playerName">Nom d'un joueur, pour le journal.</param>
    /// <param name="roleName">Nom d'un rôle, pour le journal.</param>
    public static DistributionResult Distribute(
        IReadOnlyList<int> players,
        int impostorsFromGame,
        DistributionSettings settings,
        IReadOnlyList<DrawableRole> roles,
        IReadOnlyList<ForcedPlacement> forced,
        int baseCrewmate,
        int baseImpostor,
        Func<int, int> next,
        Func<int, string> playerName,
        Func<int, string> roleName)
    {
        var result = new DistributionResult();
        var journal = result.Journal;
        var everyone = players.Distinct().ToList();
        var bounds = Bounds(everyone.Count, impostorsFromGame, settings.NeutralRoles);

        journal.Add($"Réglages : {settings.CrewmateRoles} rôle(s) d'équipier, {settings.NeutralRoles} rôle(s) neutre(s), " +
            $"{settings.ImpostorRoles} rôle(s) d'imposteur ; {everyone.Count} joueur(s), {impostorsFromGame} imposteur(s) d'après le jeu");
        if (bounds.Impostors != impostorsFromGame)
        {
            journal.Add($"Imposteurs ramenés à {bounds.Impostors} : pas plus que de joueurs");
        }

        if (bounds.Neutrals < settings.NeutralRoles)
        {
            journal.Add($"Neutres ramenés de {settings.NeutralRoles} à {bounds.Neutrals} : il faut laisser au moins un équipier " +
                $"parmi les {everyone.Count - bounds.Impostors} non-imposteur(s)");
        }

        // --- Joueurs placés d'avance par l'outil de test --------------------------------------
        var remaining = new Dictionary<int, int>();
        foreach (var role in roles) remaining[role.Role] = (remaining.TryGetValue(role.Role, out var c) ? c : 0) + Math.Max(0, role.Count);

        var camps = result.Camps;
        var exact = new Dictionary<int, int>();
        var neutralTarget = bounds.Neutrals;
        var nonImpostors = everyone.Count - bounds.Impostors;
        foreach (var request in forced)
        {
            if (!everyone.Contains(request.PlayerId))
            {
                journal.Add($"{request.Label} : n'est pas dans la partie, rien de forcé");
                continue;
            }

            if (camps.ContainsKey(request.PlayerId))
            {
                journal.Add($"{request.Label} : déjà placé par une demande précédente");
                continue;
            }

            var placed = CountCamp(RoleCamp.Impostor);
            var placedNeutral = CountCamp(RoleCamp.Neutral);
            var placedCrew = CountCamp(RoleCamp.Crewmate);
            var room = request.Camp switch
            {
                RoleCamp.Impostor => placed < bounds.Impostors,
                // Un neutre forcé passe avant le réglage, tant qu'il reste un équipier.
                RoleCamp.Neutral => placedNeutral < Math.Max(0, nonImpostors - Math.Max(1, placedCrew)),
                _ => placedCrew + placedNeutral < nonImpostors,
            };
            if (!room)
            {
                journal.Add($"{request.Label} : aucune place libre dans le camp {CampName(request.Camp)}, il passe au tirage normal");
                continue;
            }

            if (request.Camp == RoleCamp.Neutral && placedNeutral >= neutralTarget)
            {
                neutralTarget = placedNeutral + 1;
                journal.Add($"{request.Label} : une place neutre de plus que le réglage, pour son rôle forcé");
            }

            camps[request.PlayerId] = request.Camp;
            if (request.ExactRole is { } wanted)
            {
                exact[request.PlayerId] = wanted;
                if (remaining.TryGetValue(wanted, out var left) && left > 0)
                {
                    remaining[wanted] = left - 1;
                    journal.Add($"{request.Label} : rôle forcé {roleName(wanted)} ({CampName(request.Camp)}), placé avant le tirage ; il prend un exemplaire de son nombre réglé");
                }
                else
                {
                    journal.Add($"{request.Label} : rôle forcé {roleName(wanted)} ({CampName(request.Camp)}), placé avant le tirage ; donné même si son nombre réglé est épuisé ou à 0");
                }
            }
            else
            {
                journal.Add($"{request.Label} : camp forcé {CampName(request.Camp)}, placé avant le tirage ; son rôle est tiré avec ceux de son camp");
            }
        }

        // --- Rôles neutres : leur nombre fixe le nombre de joueurs neutres ----------------------
        var forcedNeutrals = CountCamp(RoleCamp.Neutral);
        // Des équipiers forcés réduisent la place laissée aux neutres (il en faut toujours un).
        var neutralRoom = Math.Max(forcedNeutrals, nonImpostors - Math.Max(1, CountCamp(RoleCamp.Crewmate)));
        if (neutralTarget > neutralRoom)
        {
            journal.Add($"Neutres ramenés de {neutralTarget} à {neutralRoom} : des joueurs sont forcés dans l'équipage");
            neutralTarget = neutralRoom;
        }

        var forcedNeutralExact = camps.Count(pair => pair.Value == RoleCamp.Neutral && exact.ContainsKey(pair.Key));
        var neutralSlots = Math.Max(0, neutralTarget - forcedNeutralExact);
        var neutralRoles = DrawCamp("Neutre", Pool(RoleCamp.Neutral), neutralSlots, next, journal);
        var neutralCount = Math.Max(forcedNeutrals, forcedNeutralExact + neutralRoles.Count);
        if (neutralCount < settings.NeutralRoles)
        {
            journal.Add($"Seulement {neutralCount} joueur(s) neutre(s) pour {settings.NeutralRoles} demandé(s) : " +
                (neutralTarget < settings.NeutralRoles
                    ? "le nombre de joueurs ne le permet pas (voir plus haut)"
                    : "pas assez de rôles neutres réglés (nombre et chance au-dessus de 0)") +
                ". Les places manquantes restent dans l'équipage.");
        }

        // --- Camp de chaque joueur : imposteurs, puis neutres, au hasard parmi les autres -------
        var free = Shuffle(everyone.Where(player => !camps.ContainsKey(player)).ToList(), next);
        if (free.Count > 0)
        {
            journal.Add($"Ordre des joueurs tiré au sort, à chances égales : {string.Join(", ", free.Select(playerName))} " +
                "(les places d'imposteur vont aux premiers, puis celles de neutre, le reste est équipier)");
        }

        Fill(RoleCamp.Impostor, bounds.Impostors);
        Fill(RoleCamp.Neutral, neutralCount);
        foreach (var player in free) camps[player] = RoleCamp.Crewmate;
        free.Clear();

        var impostors = Members(RoleCamp.Impostor);
        var neutrals = Members(RoleCamp.Neutral);
        var crewmates = Members(RoleCamp.Crewmate);
        if (impostors.Count < bounds.Impostors)
        {
            journal.Add($"Seulement {impostors.Count} imposteur(s) pour {bounds.Impostors} : trop de joueurs forcés dans les autres camps");
        }

        journal.Add($"Camps : {impostors.Count} imposteur(s), {neutrals.Count} neutre(s), {crewmates.Count} équipier(s)");

        // --- Rôles spéciaux des imposteurs et des équipiers --------------------------------------
        var impostorRoles = DrawCamp("Imposteur", Pool(RoleCamp.Impostor), Slots(impostors, settings.ImpostorRoles, "d'imposteur"), next, journal);
        var crewmateRoles = DrawCamp("Équipier", Pool(RoleCamp.Crewmate), Slots(crewmates, settings.CrewmateRoles, "d'équipier"), next, journal);

        // --- Qui reçoit quoi -----------------------------------------------------------------------
        Give(impostors, impostorRoles, baseImpostor, "simple Imposteur");
        Give(neutrals, neutralRoles, baseCrewmate, "simple Équipier, faute de rôle neutre tiré");
        Give(crewmates, crewmateRoles, baseCrewmate, "simple Équipier");

        journal.Add("Attribution :");
        foreach (var (player, role) in result.Assignments)
        {
            journal.Add($"  {playerName(player)} : {roleName(role)} ({CampName(camps[player])})");
        }

        return result;

        int CountCamp(RoleCamp camp) => camps.Count(pair => pair.Value == camp);

        List<int> Members(RoleCamp camp) => everyone.Where(player => camps.TryGetValue(player, out var c) && c == camp).ToList();

        IEnumerable<DrawableRole> Pool(RoleCamp camp) =>
            roles.Where(role => role.Camp == camp).Select(role => role with { Count = Math.Min(role.Count, remaining.TryGetValue(role.Role, out var left) ? left : 0) });

        void Fill(RoleCamp camp, int target)
        {
            while (CountCamp(camp) < target && free.Count > 0)
            {
                camps[free[0]] = camp;
                free.RemoveAt(0);
            }
        }

        // Places de rôle spécial d'un camp : le réglage, borné au nombre de joueurs du camp ; un
        // rôle forcé y occupe une place.
        int Slots(List<int> members, int wanted, string what)
        {
            var places = Math.Clamp(wanted, 0, members.Count);
            if (places < wanted) journal.Add($"Rôles {what} ramenés de {wanted} à {places} : pas plus que de joueurs du camp");

            var forcedHere = members.Count(exact.ContainsKey);
            if (forcedHere > places) journal.Add($"Rôles {what} : {forcedHere} rôle(s) forcé(s) pour {places} place(s), ils passent quand même");

            return Math.Min(Math.Max(0, places - forcedHere), members.Count - forcedHere);
        }

        void Give(List<int> members, List<int> drawn, int fallback, string fallbackText)
        {
            var open = Shuffle(members.Where(player => !exact.ContainsKey(player)).ToList(), next);
            var index = 0;
            foreach (var player in members)
            {
                if (exact.TryGetValue(player, out var wanted)) result.Assignments.Add((player, wanted));
            }

            foreach (var player in open)
            {
                if (index < drawn.Count)
                {
                    result.Assignments.Add((player, drawn[index++]));
                }
                else
                {
                    result.Assignments.Add((player, fallback));
                    if (fallback == baseCrewmate && camps[player] == RoleCamp.Neutral)
                    {
                        journal.Add($"{playerName(player)} : {fallbackText}");
                    }
                }
            }
        }
    }

    /// <summary>
    /// Écarts entre les réglages « Répartition des rôles » et ce que le tirage pourra donner à ce
    /// nombre de joueurs (sans les rôles forcés de l'outil de test). Mêmes bornes que le tirage
    /// (<see cref="Bounds"/>, exemplaires comptés comme dans <see cref="DrawCamp"/>) : l'avertissement
    /// et le tirage ne peuvent pas se contredire. Vide quand tout est tenu.
    /// </summary>
    /// <param name="players">Nombre de joueurs.</param>
    /// <param name="impostorsFromGame">Imposteurs que le jeu donnera à ce nombre de joueurs.</param>
    public static List<DistributionGap> Check(
        int players,
        int impostorsFromGame,
        DistributionSettings settings,
        IReadOnlyList<DrawableRole> roles)
    {
        var gaps = new List<DistributionGap>();
        var bounds = Bounds(players, impostorsFromGame, settings.NeutralRoles);

        // Neutres : places possibles, puis rôles réglés pour les remplir.
        var neutralWanted = Math.Max(0, settings.NeutralRoles);
        if (neutralWanted > bounds.Neutrals) gaps.Add(new DistributionGap(GapKind.NeutralPlayers, neutralWanted, bounds.Neutrals));
        var neutralCopies = CopiesOf(roles, RoleCamp.Neutral);
        if (neutralCopies < bounds.Neutrals) gaps.Add(new DistributionGap(GapKind.NeutralRoles, bounds.Neutrals, neutralCopies));

        // Une place neutre non remplie reste dans l'équipage, comme au tirage.
        var neutrals = Math.Min(bounds.Neutrals, neutralCopies);
        var crewmates = Math.Max(0, players) - bounds.Impostors - neutrals;
        AddCamp(GapKind.CrewmatePlayers, GapKind.CrewmateRoles, settings.CrewmateRoles, crewmates, CopiesOf(roles, RoleCamp.Crewmate));
        AddCamp(GapKind.ImpostorPlayers, GapKind.ImpostorRoles, settings.ImpostorRoles, bounds.Impostors, CopiesOf(roles, RoleCamp.Impostor));
        return gaps;

        void AddCamp(GapKind tooFewPlayers, GapKind tooFewRoles, int wanted, int members, int copies)
        {
            wanted = Math.Max(0, wanted);
            if (wanted > members) gaps.Add(new DistributionGap(tooFewPlayers, wanted, members));
            var places = Math.Min(wanted, members);
            if (copies < places) gaps.Add(new DistributionGap(tooFewRoles, places, copies));
        }
    }

    /// <summary>Exemplaires qui peuvent sortir dans un camp : somme des nombres des rôles de nombre et de chance au-dessus de 0.</summary>
    public static int CopiesOf(IEnumerable<DrawableRole> roles, RoleCamp camp) =>
        roles.Where(role => role.Camp == camp && role.Count > 0 && role.Chance > 0).Sum(role => role.Count);

    /// <summary>Un écart en clair, pour le journal (l'affichage passe par les textes traduits).</summary>
    public static string Describe(DistributionGap gap, int players) => gap.Kind switch
    {
        GapKind.NeutralPlayers => $"{gap.Requested} rôle(s) neutre(s) demandé(s), {gap.Possible} possible(s) à {players} joueurs (il faut garder au moins un équipier)",
        GapKind.NeutralRoles => $"{gap.Requested} place(s) neutre(s), {gap.Possible} rôle(s) neutre(s) réglé(s) (nombre et chance au-dessus de 0)",
        GapKind.CrewmatePlayers => $"{gap.Requested} rôle(s) d'équipier demandé(s), {gap.Possible} équipier(s) à {players} joueurs",
        GapKind.CrewmateRoles => $"{gap.Requested} place(s) de rôle d'équipier, {gap.Possible} rôle(s) d'équipier réglé(s) (nombre et chance au-dessus de 0)",
        GapKind.ImpostorPlayers => $"{gap.Requested} rôle(s) d'imposteur demandé(s), {gap.Possible} imposteur(s) à {players} joueurs",
        _ => $"{gap.Requested} place(s) de rôle d'imposteur, {gap.Possible} rôle(s) d'imposteur réglé(s) (nombre et chance au-dessus de 0)",
    };

    /// <summary>Nom d'un camp dans le journal.</summary>
    public static string CampName(RoleCamp camp) => camp switch
    {
        RoleCamp.Impostor => "imposteur",
        RoleCamp.Neutral => "neutre",
        _ => "équipier",
    };

    private static List<int> Shuffle(List<int> list, Func<int, int> next)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }

    // « Shérif 50, Maire 25 ×2 » : un rôle de nombre 2 apparaît une fois avec son nombre d'exemplaires.
    private static string Describe(List<DrawableRole> copies, bool withWeight)
    {
        var parts = new List<string>();
        foreach (var group in copies.GroupBy(role => role.Role))
        {
            var first = group.First();
            var text = withWeight ? $"{first.Name} {first.Chance}" : first.Name;
            parts.Add(group.Count() > 1 ? $"{text} ×{group.Count()}" : text);
        }

        return string.Join(", ", parts);
    }
}
