using System;
using System.Collections.Generic;

namespace ProjetMogus.Tests;

/// <summary>Lance tous les tests et sort avec le nombre d'échecs comme code de retour.</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        // Contrôle des ressources d'une DLL, pour outils\fabriquer-versions.ps1 :
        //   dotnet run ... -- --controle-version <IA|Artistes> [chemin de la DLL]
        if (args.Length >= 2 && args[0] == "--controle-version")
        {
            return EditionCheck.Run(args[1], args.Length >= 3 ? args[2] : null);
        }

        var tests = new List<(string Name, Action Run)>();
        MapPickerTests.Register(tests);
        KeyLabelsTests.Register(tests);
        LocalizationTests.Register(tests);
        ForcedRolesTests.Register(tests);
        VentGroupsTests.Register(tests);
        VentMapRulesTests.Register(tests);
        VisionStepsTests.Register(tests);
        ScanAndPetTests.Register(tests);
        SheriffShotTests.Register(tests);
        TestVoteRuleTests.Register(tests);
        JesterRulesTests.Register(tests);
        MayorVoteRuleTests.Register(tests);
        MeetingInfoRuleTests.Register(tests);
        BaitRuleTests.Register(tests);
        NinjaRulesTests.Register(tests);
        EngineerRulesTests.Register(tests);
        BountyRulesTests.Register(tests);
        MedicRulesTests.Register(tests);
        ArsonistRulesTests.Register(tests);
        GuesserRulesTests.Register(tests);
        LoversRulesTests.Register(tests);
        TieBreakerRuleTests.Register(tests);
        TrackerRulesTests.Register(tests);
        VultureRulesTests.Register(tests);
        PendingWinRulesTests.Register(tests);
        DetectiveRulesTests.Register(tests);
        SwapperRulesTests.Register(tests);
        MorphlingRulesTests.Register(tests);
        NeutralGhostRulesTests.Register(tests);
        ChameleonRulesTests.Register(tests);
        OptionReadTests.Register(tests);
        MediumRulesTests.Register(tests);
        TrapperRulesTests.Register(tests);
        ThiefRulesTests.Register(tests);
        PortalRulesTests.Register(tests);
        TricksterRulesTests.Register(tests);
        ButtonStartRulesTests.Register(tests);
        BloodyRulesTests.Register(tests);
        LighterRulesTests.Register(tests);
        DeputyRulesTests.Register(tests);
        GameSummaryRulesTests.Register(tests);
        UndertakerRulesTests.Register(tests);
        BomberRulesTests.Register(tests);
        DevToolsRulesTests.Register(tests);
        RoleDistributionRulesTests.Register(tests);
        FungleBinocularRulesTests.Register(tests);
        ModRegistrationRulesTests.Register(tests);
        MinPlayersRulesTests.Register(tests);
        ModdedRegionRulesTests.Register(tests);
        OneModifierRuleTests.Register(tests);
        TargetOutlineRulesTests.Register(tests);
        FairDrawTests.Register(tests);
        ModifierVisibilityRuleTests.Register(tests);
        ModifierTabRulesTests.Register(tests);
        MenuIconsTests.Register(tests);
        RoleTabTests.Register(tests);
        ScanLimitRuleTests.Register(tests);
        MapSettingsCopyRuleTests.Register(tests);
        GhostZoomAndFirstShieldTests.Register(tests);
        EventContainerRulesTests.Register(tests);
        ImageFitRulesTests.Register(tests);
        LeafHeapRulesTests.Register(tests);
        GroundMarkRulesTests.Register(tests);
        KillButtonSlotRulesTests.Register(tests);
        MiraAdminRulesTests.Register(tests);
        SurpriseRulesTests.Register(tests);
        HarmonyNamesTests.Register(tests);
        RoleLineColorRulesTests.Register(tests);
        VisualsTests.Register(tests);
        EditionsDllTests.Register(tests);
        GameJournalRulesTests.Register(tests);
        JournalFactRulesTests.Register(tests);

        var failures = 0;
        foreach (var (name, run) in tests)
        {
            try
            {
                run();
                Console.WriteLine($"  OK     {name}");
            }
            catch (Exception exception)
            {
                failures++;
                Console.WriteLine($"  ECHEC  {name}\n         {exception.Message}");
            }
        }

        Console.WriteLine($"\n{tests.Count - failures} réussis, {failures} en échec sur {tests.Count}.");
        return failures;
    }
}

public static class Check
{
    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"{what} : attendu {expected}, obtenu {actual}.");
        }
    }

    public static void Near(double expected, double actual, double tolerance, string what)
    {
        if (Math.Abs(expected - actual) > tolerance)
        {
            throw new InvalidOperationException(
                $"{what} : attendu {expected:0.000} (± {tolerance:0.000}), obtenu {actual:0.000}.");
        }
    }

    public static void True(bool condition, string what)
    {
        if (!condition) throw new InvalidOperationException(what);
    }
}
