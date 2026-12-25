using AmongUs.GameOptions;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Réglages propres à une carte. Chaque famille a son interrupteur : éteinte, la carte
/// garde les valeurs du lobby pour cette famille. Le nombre d'imposteurs n'y est pas (décision
/// de l'utilisateur, 7 décembre 2026) : il dépend des joueurs, pas de la carte.
/// </summary>
/// <remarks>
/// MiraAPI n'enregistre que les propriétés déclarées dans la classe du groupe elle-même
/// (pas celles héritées) : chaque carte de Settings/ redéclare donc toutes ces propriétés.
/// Seul Settings/SkeldSettings.cs s'écrit à la main ; les quatre autres cartes sont
/// régénérées à partir de lui par outils/generer-cartes.ps1.
/// Pour ajouter un réglage : l'ajouter ici, dans <see cref="MapSettingsText"/>,
/// <see cref="MapSettingsApplier"/>, <see cref="MapSettingsDefaults"/> et SkeldSettings,
/// puis relancer le script.
/// </remarks>
public interface IMapSettings
{
    MapNames Map { get; }

    bool OwnVision { get; set; }
    float CrewVision { get; set; }
    float ImpostorVision { get; set; }
    float PlayerSpeed { get; set; }

    bool OwnKill { get; set; }
    float KillCooldown { get; set; }
    KillDistanceChoice KillDistance { get; set; }

    bool OwnTasks { get; set; }
    float CommonTasks { get; set; }
    float LongTasks { get; set; }
    float ShortTasks { get; set; }
    bool VisualTasks { get; set; }
    TaskBarMode TaskBar { get; set; }

    bool OwnMeetings { get; set; }
    float EmergencyMeetings { get; set; }
    float EmergencyCooldown { get; set; }
    float DiscussionTime { get; set; }
    float VotingTime { get; set; }
    bool AnonymousVotes { get; set; }
    bool ConfirmEjects { get; set; }
}

/// <summary>Distance de meurtre ; la valeur numérique est celle attendue par le jeu.</summary>
public enum KillDistanceChoice
{
    Short = 0,
    Medium = 1,
    Long = 2,
}

/// <summary>
/// Titres et bornes partagés par les cinq cartes. Les bornes sont celles du jeu de base
/// (sauf les tâches) : ces valeurs partent dans les options vanilla synchronisées,
/// elles doivent donc rester acceptables pour les serveurs officiels.
/// </summary>
/// <remarks>
/// Les titres sont des clés de traduction : le texte affiché est dans
/// Resources/Locale/en_US.xml et fr_FR.xml (voir Localization/TextKeys.cs).
/// </remarks>
public static class MapSettingsText
{
    public const string OwnVision = "ProjetMogus.Map.OwnVision";
    public const string CrewVision = "ProjetMogus.Map.CrewVision";
    public const string ImpostorVision = "ProjetMogus.Map.ImpostorVision";
    public const string PlayerSpeed = "ProjetMogus.Map.PlayerSpeed";
    public const float VisionMin = 0.25f;
    public const float VisionMax = 5f;
    public const float SpeedMin = 0.5f;
    public const float SpeedMax = 3f;
    public const float QuarterStep = 0.25f;
    public const string MultiplierFormat = "0.00";

    // Vision par crans de 0,125 (demande du 25 décembre 2026), voir VisionSteps.
    public const float VisionStep = VisionSteps.Step;
    public const string VisionFormat = VisionSteps.Format;

    public const string OwnKill = "ProjetMogus.Map.OwnKill";
    public const string KillCooldown = "ProjetMogus.Map.KillCooldown";
    public const string KillDistance = "ProjetMogus.Map.KillDistance";
    public const string KillDistanceShort = "ProjetMogus.Map.KillDistance.Short";
    public const string KillDistanceMedium = "ProjetMogus.Map.KillDistance.Medium";
    public const string KillDistanceLong = "ProjetMogus.Map.KillDistance.Long";
    public const float KillCooldownMin = 10f;
    public const float KillCooldownMax = 60f;
    public const float KillCooldownStep = 2.5f;
    public const string KillCooldownFormat = "0.0";

    public const string OwnTasks = "ProjetMogus.Map.OwnTasks";
    public const string CommonTasks = "ProjetMogus.Map.CommonTasks";
    public const string LongTasks = "ProjetMogus.Map.LongTasks";
    public const string ShortTasks = "ProjetMogus.Map.ShortTasks";
    public const string VisualTasks = "ProjetMogus.Map.VisualTasks";
    public const string TaskBar = "ProjetMogus.Map.TaskBar";
    public const string TaskBarAlways = "ProjetMogus.Map.TaskBar.Always";
    public const string TaskBarMeetings = "ProjetMogus.Map.TaskBar.Meetings";
    public const string TaskBarNever = "ProjetMogus.Map.TaskBar.Never";
    // Plafond de sécurité par catégorie, pas une limite du jeu.
    public const float TasksMax = 30f;

    public const string OwnMeetings = "ProjetMogus.Map.OwnMeetings";
    public const string EmergencyMeetings = "ProjetMogus.Map.EmergencyMeetings";
    public const string EmergencyCooldown = "ProjetMogus.Map.EmergencyCooldown";
    public const string DiscussionTime = "ProjetMogus.Map.DiscussionTime";
    public const string VotingTime = "ProjetMogus.Map.VotingTime";
    public const string AnonymousVotes = "ProjetMogus.Map.AnonymousVotes";
    public const string ConfirmEjects = "ProjetMogus.Map.ConfirmEjects";
    public const float EmergencyMeetingsMax = 9f;
    public const float EmergencyCooldownMax = 60f;
    public const float EmergencyCooldownStep = 5f;
    public const float DiscussionTimeMax = 120f;
    public const float VotingTimeMax = 300f;
    public const float MeetingTimeStep = 15f;
}
