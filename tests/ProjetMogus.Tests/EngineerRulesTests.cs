using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Engineer;

namespace ProjetMogus.Tests;

/// <summary>Ingénieur : quand il peut réparer, ce qu'il envoie au jeu, qui voit les évents surlignés.</summary>
public static class EngineerRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Ingénieur : répare s'il lui reste un usage, pendant un sabotage, et s'il peut bouger", CanRepair));
        tests.Add(("Ingénieur : valeurs envoyées au jeu pour chaque sabotage", RepairAmounts));
        tests.Add(("Ingénieur : lumières, seuls les interrupteurs mal placés sont basculés", LightSwitches));
        tests.Add(("Ingénieur : évents surlignés pour un imposteur vivant, quand il est dans un évent", VentHighlight));
    }

    private static void CanRepair()
    {
        Check.True(EngineerRules.CanRepair(fixesLeft: 1, activeSabotages: 1, canMove: true), "Cas normal");
        Check.True(EngineerRules.CanRepair(fixesLeft: 2, activeSabotages: 2, canMove: true), "Deux sabotages en cours");
        Check.True(!EngineerRules.CanRepair(fixesLeft: 0, activeSabotages: 1, canMove: true), "Plus de réparation");
        Check.True(!EngineerRules.CanRepair(fixesLeft: 1, activeSabotages: 0, canMove: true), "Aucun sabotage");
        Check.True(!EngineerRules.CanRepair(fixesLeft: 1, activeSabotages: 1, canMove: false), "Ne peut pas bouger");
    }

    private static void RepairAmounts()
    {
        Check.Equal("64, 65", string.Join(", ", EngineerRules.RepairAmounts(Sabotage.Oxygen)), "Oxygène : les deux codes");
        Check.Equal("16", string.Join(", ", EngineerRules.RepairAmounts(Sabotage.Reactor)), "Réacteur");
        Check.Equal("16", string.Join(", ", EngineerRules.RepairAmounts(Sabotage.Seismic)), "Sismique");
        Check.Equal("16, 17", string.Join(", ", EngineerRules.RepairAmounts(Sabotage.Comms)), "Communications : les deux consoles");
        Check.Equal("16, 17", string.Join(", ", EngineerRules.RepairAmounts(Sabotage.Helicopter)), "Hélicoptère : les deux consoles");
        Check.Equal(0, EngineerRules.RepairAmounts(Sabotage.Lights).Count, "Lumières : par les interrupteurs");
    }

    private static void LightSwitches()
    {
        // Attendu 10101, réel 00111 : les interrupteurs 1 et 4 diffèrent.
        Check.Equal("1, 4", string.Join(", ", EngineerRules.SwitchesToFlip(0b00111, 0b10101)), "Deux interrupteurs mal placés");
        Check.Equal(0, EngineerRules.SwitchesToFlip(0b10101, 0b10101).Count, "Tout est en place");
        Check.Equal("0, 1, 2, 3, 4", string.Join(", ", EngineerRules.SwitchesToFlip(0b00000, 0b11111)), "Tous à basculer");
        Check.Equal(0, EngineerRules.SwitchesToFlip(0b100000, 0b000000).Count, "Bits au-delà des cinq interrupteurs ignorés");
    }

    private static void VentHighlight()
    {
        Check.True(EngineerRules.SeesVentHighlight(optionOn: true, viewerIsImpostor: true, viewerIsAlive: true, engineerInVent: true), "Imposteur vivant, Ingénieur dans un évent");
        Check.True(!EngineerRules.SeesVentHighlight(optionOn: false, viewerIsImpostor: true, viewerIsAlive: true, engineerInVent: true), "Réglage coupé");
        Check.True(!EngineerRules.SeesVentHighlight(optionOn: true, viewerIsImpostor: false, viewerIsAlive: true, engineerInVent: true), "Équipier");
        Check.True(!EngineerRules.SeesVentHighlight(optionOn: true, viewerIsImpostor: true, viewerIsAlive: false, engineerInVent: true), "Imposteur mort");
        Check.True(!EngineerRules.SeesVentHighlight(optionOn: true, viewerIsImpostor: true, viewerIsAlive: true, engineerInVent: false), "Ingénieur hors d'un évent");
    }
}
