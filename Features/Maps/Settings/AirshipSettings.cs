// Fichier genere par outils/generer-cartes.ps1 a partir de SkeldSettings.cs : ne pas modifier a la main.
using System.Runtime.CompilerServices;
using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using T = ProjetMogus.Features.Maps.MapSettingsText;

namespace ProjetMogus.Features.Maps.Settings;

/// <summary>Réglages propres à The Airship. Voir <see cref="IMapSettings"/>.</summary>
public sealed partial class AirshipSettings : AbstractOptionGroup, IMapSettings
{
    // Clé de traduction ; outils/generer-cartes.ps1 en dérive celle des autres cartes.
    public override string GroupName => "ProjetMogus.Map.Airship";
    public override uint GroupPriority => 13;
    public MapNames Map => MapNames.Airship;

    // [ModdedOptionChanged] appelle la méthode « <Propriété>Changed » de cette classe.
    [ModdedToggleOption(T.OwnVision)]
    [ModdedOptionChanged]
    public bool OwnVision { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedNumberOption(T.CrewVision, T.VisionMin, T.VisionMax, T.QuarterStep, MiraNumberSuffixes.Multiplier, T.MultiplierFormat)]
    [ModdedOptionVisibility(nameof(OwnVision))]
    public float CrewVision { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1f;

    [ModdedNumberOption(T.ImpostorVision, T.VisionMin, T.VisionMax, T.QuarterStep, MiraNumberSuffixes.Multiplier, T.MultiplierFormat)]
    [ModdedOptionVisibility(nameof(OwnVision))]
    public float ImpostorVision { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1.5f;

    [ModdedNumberOption(T.PlayerSpeed, T.SpeedMin, T.SpeedMax, T.QuarterStep, MiraNumberSuffixes.Multiplier, T.MultiplierFormat)]
    [ModdedOptionVisibility(nameof(OwnVision))]
    public float PlayerSpeed { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1f;

    [ModdedToggleOption(T.OwnKill)]
    [ModdedOptionChanged]
    public bool OwnKill { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedNumberOption(T.KillCooldown, T.KillCooldownMin, T.KillCooldownMax, T.KillCooldownStep, MiraNumberSuffixes.Seconds, T.KillCooldownFormat)]
    [ModdedOptionVisibility(nameof(OwnKill))]
    public float KillCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30f;

    [ModdedEnumOption<KillDistanceChoice>(T.KillDistance, new[] { T.KillDistanceShort, T.KillDistanceMedium, T.KillDistanceLong })]
    [ModdedOptionVisibility(nameof(OwnKill))]
    public KillDistanceChoice KillDistance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = KillDistanceChoice.Medium;

    [ModdedToggleOption(T.OwnTasks)]
    [ModdedOptionChanged]
    public bool OwnTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedNumberOption(T.CommonTasks, 0, T.TasksMax)]
    [ModdedOptionVisibility(nameof(OwnTasks))]
    public float CommonTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1f;

    [ModdedNumberOption(T.LongTasks, 0, T.TasksMax)]
    [ModdedOptionVisibility(nameof(OwnTasks))]
    public float LongTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1f;

    [ModdedNumberOption(T.ShortTasks, 0, T.TasksMax)]
    [ModdedOptionVisibility(nameof(OwnTasks))]
    public float ShortTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2f;

    [ModdedToggleOption(T.VisualTasks)]
    [ModdedOptionVisibility(nameof(OwnTasks))]
    public bool VisualTasks { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedEnumOption<TaskBarMode>(T.TaskBar, new[] { T.TaskBarAlways, T.TaskBarMeetings, T.TaskBarNever })]
    [ModdedOptionVisibility(nameof(OwnTasks))]
    public TaskBarMode TaskBar { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = TaskBarMode.Normal;

    [ModdedToggleOption(T.OwnMeetings)]
    [ModdedOptionChanged]
    public bool OwnMeetings { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedNumberOption(T.EmergencyMeetings, 0, T.EmergencyMeetingsMax)]
    [ModdedOptionVisibility(nameof(OwnMeetings))]
    public float EmergencyMeetings { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1f;

    [ModdedNumberOption(T.EmergencyCooldown, 0, T.EmergencyCooldownMax, T.EmergencyCooldownStep, MiraNumberSuffixes.Seconds)]
    [ModdedOptionVisibility(nameof(OwnMeetings))]
    public float EmergencyCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 15f;

    [ModdedNumberOption(T.DiscussionTime, 0, T.DiscussionTimeMax, T.MeetingTimeStep, MiraNumberSuffixes.Seconds)]
    [ModdedOptionVisibility(nameof(OwnMeetings))]
    public float DiscussionTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 15f;

    // 0 = temps de vote illimité, comme dans le jeu de base.
    [ModdedNumberOption(T.VotingTime, 0, T.VotingTimeMax, T.MeetingTimeStep, MiraNumberSuffixes.Seconds, zeroInfinity: true)]
    [ModdedOptionVisibility(nameof(OwnMeetings))]
    public float VotingTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 120f;

    [ModdedToggleOption(T.AnonymousVotes)]
    [ModdedOptionVisibility(nameof(OwnMeetings))]
    public bool AnonymousVotes { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(T.ConfirmEjects)]
    [ModdedOptionVisibility(nameof(OwnMeetings))]
    public bool ConfirmEjects { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    public void OwnVisionChanged(bool enabled) => MapSettingsDefaults.OnFamilyToggled(this, MapFamily.Vision, enabled);

    public void OwnKillChanged(bool enabled) => MapSettingsDefaults.OnFamilyToggled(this, MapFamily.Kill, enabled);

    public void OwnTasksChanged(bool enabled) => MapSettingsDefaults.OnFamilyToggled(this, MapFamily.Tasks, enabled);

    public void OwnMeetingsChanged(bool enabled) => MapSettingsDefaults.OnFamilyToggled(this, MapFamily.Meetings, enabled);
}
