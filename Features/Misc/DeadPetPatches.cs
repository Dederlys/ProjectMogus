using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MiraAPI.GameOptions;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Option « Familiers des morts cachés aux vivants » : dans le jeu, le familier d'un joueur
/// tué reste sur place jusqu'à la fin de la partie. Avec l'option, il n'est plus affiché chez
/// les joueurs vivants à partir de la réunion qui suit la mort ; un joueur qui meurt à son
/// tour le revoit (voir <see cref="DeadPetRule"/>). S'applique chez chaque joueur, pour son
/// propre écran.
/// </summary>
[HarmonyPatch]
public static class DeadPetPatches
{
    // Joueurs morts pour lesquels une réunion a eu lieu depuis leur mort.
    private static readonly HashSet<byte> DeadSinceMeeting = new();

    // Familiers cachés par le mod (identifiant de l'objet), pour ne réafficher que ceux-là.
    private static readonly HashSet<int> Hidden = new();

    /// <summary>Nouvelle partie : personne n'est mort.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        DeadSinceMeeting.Clear();
    }

    /// <summary>Une réunion commence : les joueurs déjà morts perdent leur familier.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterMeetingStart()
    {
        if (GameData.Instance == null) return;

        var added = new List<string>();
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info != null && info.IsDead && DeadSinceMeeting.Add(info.PlayerId)) added.Add(info.PlayerName);
        }

        if (added.Count > 0 && OptionGroupSingleton<MiscOptions>.Instance.HideDeadPets)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Familiers : une réunion commence, ceux des morts seront cachés aux vivants ({string.Join(", ", added)}).");
        }
    }

    /// <summary>Un joueur éliminé par vote meurt pendant la réunion : son familier disparaît aussi.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Exiled))]
    public static void AfterExiled(PlayerControl __instance)
    {
        DeadSinceMeeting.Add(__instance.PlayerId);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PetBehaviour), nameof(PetBehaviour.LateUpdate))]
    public static void AfterPetUpdate(PetBehaviour __instance)
    {
        var id = __instance.GetInstanceID();
        var hide = ShouldHide(__instance);

        if (hide)
        {
            // Le jeu peut le réafficher de lui-même : on le recache tant que la règle tient.
            if (__instance.Visible) __instance.Visible = false;
            if (Hidden.Add(id)) Report(__instance, "caché : son joueur est mort avant la dernière réunion et vous êtes vivant");
        }
        else if (Hidden.Remove(id))
        {
            __instance.Visible = true;
            Report(__instance, "réaffiché : la règle ne s'applique plus (vous êtes mort, option coupée ou nouvelle partie)");
        }
    }

    private static bool ShouldHide(PetBehaviour pet)
    {
        var viewer = PlayerControl.LocalPlayer;
        var owner = pet.TargetPlayer;
        if (viewer == null || viewer.Data == null || owner == null || owner.Data == null) return false;

        return DeadPetRule.IsHidden(
            OptionGroupSingleton<MiscOptions>.Instance.HideDeadPets,
            viewer.Data.IsDead,
            owner.Data.IsDead,
            DeadSinceMeeting.Contains(owner.PlayerId));
    }

    private static void Report(PetBehaviour pet, string what)
    {
        var owner = pet.TargetPlayer;
        var name = owner != null && owner.Data != null ? owner.Data.PlayerName : "joueur inconnu";
        ProjetMogusPlugin.Logger.LogInfo($"Familier de {name} {what}.");
    }
}
