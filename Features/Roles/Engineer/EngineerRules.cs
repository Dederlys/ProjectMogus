using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Engineer;

/// <summary>Sabotages que l'Ingénieur sait réparer à distance.</summary>
public enum Sabotage
{
    Lights,
    Oxygen,
    Reactor,
    Seismic,
    Comms,
    Helicopter,
}

/// <summary>
/// Règles de l'Ingénieur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il
/// emprunte les évents et répare les sabotages à distance, un nombre limité de fois par
/// partie ; un usage répare tous les sabotages en cours.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class EngineerRules
{
    /// <summary>Vrai si le bouton Réparer est utilisable.</summary>
    public static bool CanRepair(int fixesLeft, int activeSabotages, bool canMove) =>
        fixesLeft > 0 && activeSabotages > 0 && canMove;

    /// <summary>
    /// Valeurs à envoyer au système du jeu pour réparer ce sabotage, comme si un joueur l'avait
    /// réparé à la console. Les lumières passent par <see cref="SwitchesToFlip"/>.
    /// </summary>
    public static IReadOnlyList<byte> RepairAmounts(Sabotage sabotage) => sabotage switch
    {
        // Oxygène : les deux codes sont saisis (consoles 0 et 1).
        Sabotage.Oxygen => new byte[] { 0 | 64, 1 | 64 },
        Sabotage.Reactor => new byte[] { 16 },
        Sabotage.Seismic => new byte[] { 16 },
        // Communications : les deux consoles de MIRA HQ ; sur les autres cartes la première suffit.
        Sabotage.Comms => new byte[] { 16 | 0, 16 | 1 },
        // Hélicoptère de The Airship : les deux consoles.
        Sabotage.Helicopter => new byte[] { 0 | 16, 1 | 16 },
        _ => Array.Empty<byte>(),
    };

    /// <summary>
    /// Interrupteurs des lumières à basculer pour que l'état réel rejoigne l'état attendu :
    /// un bit par interrupteur, cinq interrupteurs.
    /// </summary>
    public static List<byte> SwitchesToFlip(byte actual, byte expected, int count = 5)
    {
        var flips = new List<byte>();
        for (byte index = 0; index < count; index++)
        {
            var mask = 1 << index;
            if ((actual & mask) != (expected & mask)) flips.Add(index);
        }

        return flips;
    }

    /// <summary>
    /// Vrai si ce joueur voit les évents surlignés : un imposteur vivant, pendant que
    /// l'Ingénieur est dans un évent, si le réglage l'autorise.
    /// </summary>
    public static bool SeesVentHighlight(bool optionOn, bool viewerIsImpostor, bool viewerIsAlive, bool engineerInVent) =>
        optionOn && viewerIsImpostor && viewerIsAlive && engineerInVent;
}
