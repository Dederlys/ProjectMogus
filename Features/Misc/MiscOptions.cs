using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Règles diverses qui ne dépendent ni d'une carte ni des tâches.
/// Les titres sont des clés de traduction (voir Localization/TextKeys.cs).
/// </summary>
public class MiscOptions : AbstractOptionGroup
{
    public override string GroupName => TextKeys.Misc;
    public override uint GroupPriority => 3;

    /// <summary>
    /// « Surprise » : tout le monde est imposteur, chacun peut tuer n'importe qui, le dernier
    /// survivant gagne (voir Features/Surprise). Le titre ne dit rien de plus, exprès : c'est
    /// une surprise pour les joueurs. Coché, il annule les autres réglages du mod, sauf ceux des
    /// cartes.
    /// </summary>
    [ModdedToggleOption(TextKeys.MiscSurprise)]
    public bool Surprise { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>
    /// Le familier d'un joueur mort n'est plus affiché chez les joueurs vivants ; les fantômes
    /// continuent de le voir (voir DeadPetPatches).
    /// </summary>
    [ModdedToggleOption(TextKeys.MiscHideDeadPets)]
    public bool HideDeadPets { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>
    /// Les équipiers et les neutres morts peuvent éloigner la vue jusqu'à la carte entière, par
    /// deux boutons « − » et « + » ; pas les imposteurs, qui sabotent encore (voir GhostZoomRules).
    /// </summary>
    [ModdedToggleOption(TextKeys.MiscGhostZoom)]
    public bool GhostZoom { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    /// <summary>Qui est protégé de tout meurtre au début de la partie (voir FirstShieldRules).</summary>
    [ModdedEnumOption<FirstShieldMode>(
        TextKeys.MiscFirstShield,
        new[] { TextKeys.MiscFirstShieldNobody, TextKeys.MiscFirstShieldFirstDead, TextKeys.MiscFirstShieldRandom })]
    public FirstShieldMode FirstShield { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = FirstShieldMode.Nobody;

    /// <summary>Durée du bouclier de début de partie, en secondes de manche.</summary>
    [ModdedNumberOption(TextKeys.MiscFirstShieldDuration, 10, 180, 5, MiraNumberSuffixes.Seconds)]
    public float FirstShieldDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 80f;

    /// <summary>
    /// Chaque jeu rapporte à l'hôte, pour son journal de partie, ce que son joueur est seul à
    /// savoir (console ou tâche ouverte, portes fermées, ce que son rôle fait ou apprend ; voir
    /// Journal/JournalFacts). Décoché, plus aucun joueur n'envoie rien, même en pleine partie ; le
    /// reste du journal, écrit par l'hôte seul, continue.
    /// </summary>
    [ModdedToggleOption(TextKeys.MiscJournalFacts)]
    public bool JournalFacts { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
