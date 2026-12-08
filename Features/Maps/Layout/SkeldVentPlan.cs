namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Liens d'évents ajoutés sur The Skeld par l'option « Réseau d'évents étendu ». Les liens
/// d'origine du jeu sont tous gardés ; ces sept liens réunissent ses six petits réseaux en
/// deux : celui de gauche (réacteur, moteurs, sécurité, infirmerie, électricité) et celui de
/// droite (administration, cafétéria, armement, couloir, boucliers, navigation).
/// Données pures, sans dépendance au jeu : vérifiées par tests/ProjetMogus.Tests, qui
/// s'assure qu'aucun évent ne dépasse ses trois sorties.
/// </summary>
/// <remarks>
/// Numéros du schéma validé par l'utilisateur le 3 décembre : 1 UpperReactorVent,
/// 2 ReactorVent, 3 LEngineVent, 4 REngineVent, 5 SecurityVent, 6 MedVent, 7 ElecVent,
/// 8 AdminVent, 9 CafeVent, 10 WeaponsVent, 11 BigYVent, 12 ShieldsVent, 13 NavVentNorth,
/// 14 NavVentSouth.
/// </remarks>
public static class SkeldVentPlan
{
    /// <summary>Liens d'origine du jeu, par nom d'évent (sert aux tests et au contrôle du journal).</summary>
    public static readonly (string A, string B)[] Original =
    {
        ("UpperReactorVent", "LEngineVent"),  // 1-3
        ("ReactorVent", "REngineVent"),       // 2-4
        ("SecurityVent", "MedVent"),          // 5-6
        ("MedVent", "ElecVent"),              // 6-7
        ("SecurityVent", "ElecVent"),         // 5-7
        ("AdminVent", "CafeVent"),            // 8-9
        ("CafeVent", "BigYVent"),             // 9-11
        ("AdminVent", "BigYVent"),            // 8-11
        ("WeaponsVent", "NavVentNorth"),      // 10-13
        ("ShieldsVent", "NavVentSouth"),      // 12-14
    };

    /// <summary>Liens ajoutés par l'option, par nom d'évent.</summary>
    public static readonly (string A, string B)[] Added =
    {
        ("UpperReactorVent", "ReactorVent"),  // 1-2
        ("LEngineVent", "MedVent"),           // 3-6
        ("REngineVent", "SecurityVent"),      // 4-5
        ("CafeVent", "WeaponsVent"),          // 9-10
        ("AdminVent", "ShieldsVent"),         // 8-12
        ("BigYVent", "NavVentSouth"),         // 11-14
        ("NavVentNorth", "NavVentSouth"),     // 13-14
    };
}
