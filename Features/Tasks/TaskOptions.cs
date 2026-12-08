using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Features.Maps;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Tasks;

/// <summary>
/// Nombre de tâches pour toutes les cartes, au-delà des limites vanilla
/// (2 communes, 3 longues, 5 courtes). Une carte dont la famille « Tâches propres »
/// est activée (voir Maps/Settings) passe avant ces valeurs.
/// </summary>
public class TaskOptions : AbstractOptionGroup
{
    // Plafond de sécurité par catégorie, pas une limite du jeu.
    private const float MaxPerCategory = 30;

    // Les titres sont des clés de traduction ; les trois catégories partagent leur texte
    // avec les réglages par carte.
    public override string GroupName => TextKeys.Tasks;
    public override uint GroupPriority => 1;

    [ModdedToggleOption(TextKeys.TasksEnabled)]
    public bool Enabled { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedNumberOption(MapSettingsText.CommonTasks, min: 0, max: MaxPerCategory)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float CommonTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;

    [ModdedNumberOption(MapSettingsText.LongTasks, min: 0, max: MaxPerCategory)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float LongTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;

    [ModdedNumberOption(MapSettingsText.ShortTasks, min: 0, max: MaxPerCategory)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float ShortTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;

    /// <summary>Scan de l'infirmerie sans file d'attente : plusieurs joueurs à la fois (voir ScanPatches).</summary>
    [ModdedToggleOption(TextKeys.TasksScanTogether)]
    public bool ScanTogether { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>Scan de l'infirmerie : le joueur se place à un endroit aléatoire du scanner (voir ScanPatches).</summary>
    [ModdedToggleOption(TextKeys.TasksScanRandomSpot)]
    public bool ScanRandomSpot { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;
}
