using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjetMogus.Features.Online;

/// <summary>
/// Serveur moddé proposé dans la liste des régions : les serveurs officiels expulsent nos joueurs
/// (essais du 7 décembre 2026). Serveur public tenu par le mainteneur de Reactor, celui que livre
/// aussi Town of Us Mira.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class ModdedRegionRules
{
    public const string Name = "Modded EU (MEU)";
    public const string Address = "https://au-eu.duikbo.at";
    public const ushort Port = 443;

    /// <summary>
    /// Vrai si la région manque. On compare les adresses et non les noms : un autre mod a pu
    /// ajouter le même serveur sous un autre nom, et le choix du joueur ne doit pas être écrasé.
    /// </summary>
    public static bool IsMissing(IEnumerable<string?> knownAddresses) =>
        !knownAddresses.Any(address => string.Equals(Host(address), Host(Address), StringComparison.OrdinalIgnoreCase));

    private static string Host(string? address)
    {
        var text = (address ?? string.Empty).Trim();
        var scheme = text.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0) text = text[(scheme + 3)..];
        return text.Split('/', ':')[0];
    }
}
