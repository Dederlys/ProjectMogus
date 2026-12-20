using System.Collections.Generic;

namespace ProjetMogus.Journal;

/// <summary>
/// Contrôle des classes qui reçoivent les évènements de MiraAPI (<c>[RegisterEvent]</c>).
/// </summary>
/// <remarks>
/// Deux façons de perdre un évènement sans aucune erreur :
/// <list type="bullet">
/// <item>la classe porte aussi un attribut Harmony : depuis MiraAPI 0.6.2, elle est sautée à
/// l'enregistrement (rôles, options, boutons et évènements compris) ;</item>
/// <item>la classe n'a pas <c>[RegisterEventContainer]</c> : MiraAPI ne cherche plus les
/// évènements ailleurs.</item>
/// </list>
/// Règle du projet : les évènements vivent dans une classe sans patch, en général une classe
/// imbriquée <c>Events</c>.
/// </remarks>
public static class EventContainerRules
{
    /// <summary>
    /// Compte les classes d'évènements saines et leurs gestionnaires, et dit pour chaque autre
    /// classe à gestionnaires ce qui empêchera MiraAPI de l'appeler.
    /// </summary>
    public static (int Containers, int Handlers, IReadOnlyList<string> Problems) Check(
        IEnumerable<(string Name, bool IsContainer, bool HasHarmony, int Handlers)> types)
    {
        var containers = 0;
        var handlers = 0;
        var problems = new List<string>();

        foreach (var (name, isContainer, hasHarmony, count) in types)
        {
            if (count <= 0) continue;

            if (hasHarmony)
            {
                problems.Add(
                    $"{name} : {count} évènement(s) dans une classe qui porte un attribut Harmony ; " +
                    "MiraAPI 0.6.2 saute ces classes, ils ne seraient plus appelés. Les déplacer dans une classe imbriquée sans patch.");
            }
            else if (!isContainer)
            {
                problems.Add(
                    $"{name} : {count} évènement(s) dans une classe sans [RegisterEventContainer] ; MiraAPI ne les enregistre pas.");
            }
            else
            {
                containers++;
                handlers += count;
            }
        }

        return (containers, handlers, problems);
    }
}
