using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps.Settings;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Option « Réseau d'évents étendu » de The Skeld : ajoute les liens de
/// <see cref="SkeldVentPlan.Added"/> aux liens d'origine, dans les sorties encore libres des
/// évents (un évent n'a que trois sorties dans le jeu). Appliqué chez chaque joueur quand la
/// carte se met en place.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public static class SkeldVents
{
    public static void Postfix(ShipStatus __instance)
    {
        if (!MapKind.IsSkeld(__instance)) return;
        if (!OptionGroupSingleton<SkeldSettings>.Instance.BetterVents) return;

        var vents = __instance.GetComponentsInChildren<Vent>(true).OrderBy(vent => vent.Id).ToList();
        var rankByName = new Dictionary<string, int>();
        var rankById = new Dictionary<int, int>();
        for (var i = 0; i < vents.Count; i++)
        {
            rankByName[vents[i].name] = i;
            rankById[vents[i].Id] = i;
        }

        // Sorties actuelles, dans l'ordre gauche, droite, centre.
        int Rank(Vent? vent) => vent != null && rankById.TryGetValue(vent.Id, out var rank) ? rank : VentGroups.Free;
        var exits = vents.Select(vent => new[] { Rank(vent.Left), Rank(vent.Right), Rank(vent.Center) }).ToArray();
        var before = exits.Select(Describe).ToArray();

        int RankOf(string name) => rankByName.TryGetValue(name, out var rank) ? rank : -1;
        var links = SkeldVentPlan.Added.Select(link => (RankOf(link.A), RankOf(link.B))).ToList();
        var results = VentGroups.AddLinks(exits, links);

        for (var i = 0; i < vents.Count; i++)
        {
            Vent? At(int rank) => rank == VentGroups.Free ? null : vents[rank];
            vents[i].Left = At(exits[i][0]);
            vents[i].Right = At(exits[i][1]);
            vents[i].Center = At(exits[i][2]);
        }

        var log = new StringBuilder($"Réseau d'évents étendu de The Skeld ({vents.Count} évents) :\n");
        for (var i = 0; i < results.Length; i++)
        {
            var (a, b) = SkeldVentPlan.Added[i];
            log.Append($"  lien {a} - {b} : {Explain(results[i], a, b, rankByName)}\n");
        }

        log.Append("  sorties de chaque évent (gauche, droite, centre), avant -> après :\n");
        for (var i = 0; i < vents.Count; i++)
        {
            log.Append($"    {vents[i].name} : {before[i]} -> {Describe(exits[i])}\n");
        }

        var failed = results.Count(result => result != VentGroups.LinkResult.Added && result != VentGroups.LinkResult.AlreadyLinked);
        if (failed > 0) ProjetMogusPlugin.Logger.LogWarning(log.ToString().TrimEnd());
        else ProjetMogusPlugin.Logger.LogInfo(log.ToString().TrimEnd());

        string Describe(int[] slots) =>
            string.Join(", ", slots.Select(rank => rank == VentGroups.Free ? "aucun" : vents[rank].name));
    }

    private static string Explain(VentGroups.LinkResult result, string a, string b, Dictionary<string, int> rankByName) => result switch
    {
        VentGroups.LinkResult.Added => "posé",
        VentGroups.LinkResult.AlreadyLinked => "existait déjà",
        VentGroups.LinkResult.NoFreeExit => "REFUSÉ, un des deux évents n'a plus de sortie libre",
        _ => $"REFUSÉ, évent introuvable ({(rankByName.ContainsKey(a) ? b : a)})",
    };
}
