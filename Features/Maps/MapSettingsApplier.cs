using System;
using AmongUs.GameOptions;

namespace ProjetMogus.Features.Maps;

public static class MapSettingsApplier
{
    /// <summary>
    /// Écrit dans les options vanilla les familles de réglages activées pour la carte.
    /// Le nombre de tâches n'est pas écrit ici : il peut dépasser les bornes vanilla,
    /// il est donc appliqué au moment de la distribution (voir Tasks/TaskLimitPatch).
    /// </summary>
    public static void Apply(IMapSettings settings, IGameOptions options, OptionsSnapshot snapshot)
    {
        if (settings.OwnVision)
        {
            snapshot.SetFloat(options, FloatOptionNames.CrewLightMod, settings.CrewVision);
            snapshot.SetFloat(options, FloatOptionNames.ImpostorLightMod, settings.ImpostorVision);
            snapshot.SetFloat(options, FloatOptionNames.PlayerSpeedMod, settings.PlayerSpeed);
        }

        if (settings.OwnKill)
        {
            snapshot.SetFloat(options, FloatOptionNames.KillCooldown, settings.KillCooldown);
            snapshot.SetInt(options, Int32OptionNames.KillDistance, (int)settings.KillDistance);
        }

        if (settings.OwnTasks)
        {
            snapshot.SetBool(options, BoolOptionNames.VisualTasks, settings.VisualTasks);
            snapshot.SetInt(options, Int32OptionNames.TaskBarMode, (int)settings.TaskBar);
        }

        if (settings.OwnMeetings)
        {
            snapshot.SetInt(options, Int32OptionNames.NumEmergencyMeetings, ToInt(settings.EmergencyMeetings));
            snapshot.SetInt(options, Int32OptionNames.EmergencyCooldown, ToInt(settings.EmergencyCooldown));
            snapshot.SetInt(options, Int32OptionNames.DiscussionTime, ToInt(settings.DiscussionTime));
            snapshot.SetInt(options, Int32OptionNames.VotingTime, ToInt(settings.VotingTime));
            snapshot.SetBool(options, BoolOptionNames.AnonymousVotes, settings.AnonymousVotes);
            snapshot.SetBool(options, BoolOptionNames.ConfirmImpostor, settings.ConfirmEjects);
        }
    }

    public static int ToInt(float value) => (int)MathF.Round(value);
}
