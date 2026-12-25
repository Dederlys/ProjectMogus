using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Tasks;
using ProjetMogus.Journal;

namespace ProjetMogus.Features.Maps;

public enum MapFamily
{
    Vision,
    Kill,
    Tasks,
    Meetings,
}

/// <summary>
/// Chaque fois que l'hôte coche une famille de réglages pour une carte, ses valeurs partent des
/// réglages de base du moment (demande de l'utilisateur, 8 décembre 2026). Décocher puis recocher
/// revient donc aux réglages de base. Un preset chargé garde ses propres valeurs.
/// </summary>
public static class MapSettingsDefaults
{
    /// <summary>Vrai pendant la lecture d'un preset (<see cref="MapPresetPatches"/>).</summary>
    internal static bool LoadingPreset { get; set; }

    public static void OnFamilyToggled(IMapSettings settings, MapFamily family, bool enabled)
    {
        // Les clients reçoivent aussi le changement : seul l'hôte copie, puis synchronise.
        var isHost = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
        if (!MapSettingsCopyRule.ShouldCopy(enabled, isHost, LoadingPreset)) return;

        var options = GameOptionsManager.Instance?.CurrentGameOptions;
        if (options == null) return;

        var before = Describe(settings, family);
        switch (family)
        {
            case MapFamily.Vision:
                settings.CrewVision = options.GetFloat(FloatOptionNames.CrewLightMod);
                settings.ImpostorVision = options.GetFloat(FloatOptionNames.ImpostorLightMod);
                settings.PlayerSpeed = options.GetFloat(FloatOptionNames.PlayerSpeedMod);
                break;

            case MapFamily.Kill:
                settings.KillCooldown = options.GetFloat(FloatOptionNames.KillCooldown);
                settings.KillDistance = (KillDistanceChoice)options.GetInt(Int32OptionNames.KillDistance);
                break;

            case MapFamily.Tasks:
                // « Global » pour les tâches : le groupe « toutes les cartes » s'il est actif,
                // sinon les réglages du jeu de base.
                var globalTasks = OptionGroupSingleton<TaskOptions>.Instance;
                var useGlobal = globalTasks.Enabled;
                settings.CommonTasks = useGlobal ? globalTasks.CommonTasks : options.GetInt(Int32OptionNames.NumCommonTasks);
                settings.LongTasks = useGlobal ? globalTasks.LongTasks : options.GetInt(Int32OptionNames.NumLongTasks);
                settings.ShortTasks = useGlobal ? globalTasks.ShortTasks : options.GetInt(Int32OptionNames.NumShortTasks);
                settings.VisualTasks = options.GetBool(BoolOptionNames.VisualTasks);
                settings.TaskBar = (TaskBarMode)options.GetInt(Int32OptionNames.TaskBarMode);
                break;

            case MapFamily.Meetings:
                settings.EmergencyMeetings = options.GetInt(Int32OptionNames.NumEmergencyMeetings);
                settings.EmergencyCooldown = options.GetInt(Int32OptionNames.EmergencyCooldown);
                settings.DiscussionTime = options.GetInt(Int32OptionNames.DiscussionTime);
                settings.VotingTime = options.GetInt(Int32OptionNames.VotingTime);
                settings.AnonymousVotes = options.GetBool(BoolOptionNames.AnonymousVotes);
                settings.ConfirmEjects = options.GetBool(BoolOptionNames.ConfirmImpostor);
                break;
        }

        DecisionJournal.Record(
            $"{settings.Map} : famille {family} cochée, valeurs reprises des réglages de base : " +
            $"{before} -> {Describe(settings, family)}.");
    }

    private static string Describe(IMapSettings settings, MapFamily family) => family switch
    {
        MapFamily.Vision =>
            $"vision {VisionSteps.Show(settings.CrewVision)} / {VisionSteps.Show(settings.ImpostorVision)}, vitesse {settings.PlayerSpeed:0.##}",
        MapFamily.Kill => $"délai {settings.KillCooldown:0.#} s, distance {settings.KillDistance}",
        MapFamily.Tasks =>
            $"{settings.CommonTasks:0} communes, {settings.LongTasks:0} longues, {settings.ShortTasks:0} courtes, " +
            $"visuelles {settings.VisualTasks}, barre {settings.TaskBar}",
        MapFamily.Meetings =>
            $"{settings.EmergencyMeetings:0} réunion(s), délai {settings.EmergencyCooldown:0} s, " +
            $"discussion {settings.DiscussionTime:0} s, vote {settings.VotingTime:0} s, " +
            $"anonyme {settings.AnonymousVotes}, confirmation {settings.ConfirmEjects}",
        _ => family.ToString(),
    };
}
