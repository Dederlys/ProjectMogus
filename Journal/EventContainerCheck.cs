using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MiraAPI.Events;

namespace ProjetMogus.Journal;

/// <summary>
/// Au chargement du mod : relit ses propres classes d'évènements et écrit au journal combien
/// MiraAPI en trouvera, ou ce qui l'en empêchera (<see cref="EventContainerRules"/>). Un
/// évènement non enregistré ne laisse aucune trace : le rôle cesse seulement de réagir.
/// </summary>
public static class EventContainerCheck
{
    private const BindingFlags DeclaredStatic =
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static void Run(Assembly assembly)
    {
        try
        {
            // Mêmes questions que MiraAPI à l'enregistrement : attribut sur la classe elle-même
            // (classes imbriquées comprises), méthodes statiques déclarées dans la classe.
            var types = AccessTools.GetTypesFromAssembly(assembly).Select(type => (
                Name: type.FullName ?? type.Name,
                IsContainer: Attribute.IsDefined(type, typeof(RegisterEventContainerAttribute)),
                HasHarmony: Attribute.IsDefined(type, typeof(HarmonyAttribute)),
                Handlers: type.GetMethods(DeclaredStatic).Count(method => Attribute.IsDefined(method, typeof(RegisterEventAttribute)))));

            var (containers, handlers, problems) = EventContainerRules.Check(types);

            foreach (var problem in problems)
            {
                ProjetMogusPlugin.Logger.LogError($"Évènements : {problem}");
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Évènements : {containers} classe(s), {handlers} gestionnaire(s) que MiraAPI peut enregistrer" +
                (problems.Count == 0 ? "." : $" ; {problems.Count} classe(s) en défaut, voir les erreurs ci-dessus."));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Évènements : contrôle des classes d'évènements impossible : {exception}");
        }
    }
}
