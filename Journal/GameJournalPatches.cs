using HarmonyLib;
using Hazel;

namespace ProjetMogus.Journal;

/// <summary>
/// Les instants du journal de partie que MiraAPI n'annonce pas chez l'hôte : ses évènements de
/// système, de portes et d'évents ne sont levés que chez le joueur qui agit, avant l'envoi. Chaque
/// patch ne fait que lire, avant la fonction du jeu, et ne peut pas la faire échouer
/// (<see cref="GameJournal"/> attrape ses propres erreurs). Le reste passe par les évènements de
/// MiraAPI (<see cref="GameJournalEvents"/>).
/// </summary>
/// <remarks>
/// Fonctions à plusieurs variantes : les types des paramètres sont donnés, sans quoi Harmony
/// refuse le patch au chargement du mod. Les noms des paramètres sont ceux du jeu.
/// </remarks>
[HarmonyPatch]
public static class GameJournalPatches
{
    // Après le début de partie de l'hôte : les rôles sont tirés et les tâches distribuées.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Begin))]
    public static void AfterShipBegin() => GameJournal.Begin();

    // Le jeu annonce la réunion, chez tous : seul instant où l'on sait qui l'appelle et pour quel
    // corps pendant que les joueurs sont encore là où ils étaient. L'évènement de MiraAPI
    // (ReportBodyEvent) n'est levé que chez celui qui signale ; StartMeetingEvent arrive à
    // l'ouverture de l'écran.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    public static void BeforeStartMeeting(PlayerControl __instance, NetworkedPlayerInfo target) =>
        GameJournal.MeetingCalled(__instance, target);

    // À chaque image, chez tous : sort tout de suite si le journal n'est pas ouvert (hôte seul),
    // puis deux fois par seconde seulement.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        GameJournal.Tick();
        // Chez chaque joueur : ce qu'il a d'ouvert, rapporté à l'hôte (quatre fois par seconde).
        JournalFacts.Tick();
    }

    // Hôte : ses propres actions sur un système (sabotage, réparation, porte, caméras…).
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.UpdateSystem), typeof(SystemTypes), typeof(PlayerControl), typeof(byte))]
    public static void BeforeSystemAmount(SystemTypes systemType, PlayerControl player, byte amount) =>
        GameJournal.SystemUpdated(systemType, player, amount);

    // Hôte : les actions des autres joueurs sur un système, reçues par le réseau.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.UpdateSystem), typeof(SystemTypes), typeof(PlayerControl), typeof(MessageReader))]
    public static void BeforeSystemMessage(SystemTypes systemType, PlayerControl player, MessageReader msgReader) =>
        GameJournal.SystemUpdated(systemType, player, msgReader);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CloseDoorsOfType))]
    public static void BeforeCloseDoors(SystemTypes room) => GameJournal.DoorsClosed(room);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.CoEnterVent))]
    public static void BeforeEnterVent(PlayerPhysics __instance, int id) => GameJournal.VentUsed(__instance, id, enters: true);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.CoExitVent))]
    public static void BeforeExitVent(PlayerPhysics __instance, int id) => GameJournal.VentUsed(__instance, id, enters: false);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.ClimbLadder))]
    public static void BeforeClimbLadder(PlayerPhysics __instance, Ladder source) =>
        GameJournal.Moved("ladder", __instance != null ? __instance.myPlayer : null, source != null ? source.IsTop : null);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ZiplineBehaviour), nameof(ZiplineBehaviour.Use), typeof(PlayerControl), typeof(bool))]
    public static void BeforeZipline(PlayerControl player, bool fromTop) => GameJournal.Moved("zipline", player, fromTop);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(MovingPlatformBehaviour), nameof(MovingPlatformBehaviour.Use), typeof(PlayerControl))]
    public static void BeforePlatform(PlayerControl player) => GameJournal.Moved("platform", player, null);

    // Chez tous : une ligne arrive dans la discussion (le texte n'est pas gardé).
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
    public static void BeforeAddChat(PlayerControl sourcePlayer, string chatText, bool censor) =>
        GameJournal.ChatAdded(sourcePlayer, chatText, censor);
}
