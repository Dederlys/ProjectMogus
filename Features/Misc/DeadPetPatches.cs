using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using UnityEngine;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Option « Familiers des morts cachés aux vivants » : dans le jeu, le familier d'un joueur
/// tué reste sur place jusqu'à la fin de la partie. Avec l'option, il n'est plus affiché chez
/// les joueurs vivants à partir de la réunion qui suit la mort ; un joueur qui meurt à son
/// tour le revoit (voir <see cref="DeadPetRule"/>). S'applique chez chaque joueur, pour son
/// propre écran.
/// </summary>
/// <remarks>
/// Le familier resté sur place n'est plus relié à son joueur : séance du 19 décembre 2026,
/// 26 réunions chez six joueurs, aucun familier caché tant que le mod attendait de le retrouver
/// par son propriétaire. Le mod relève donc, à chaque reprise de manche après une réunion, les
/// familiers de la carte qui n'ont plus de joueur vivant, et cache ceux-là.
/// </remarks>
[HarmonyPatch]
public static class DeadPetPatches
{
    // Couche de l'interface : les familiers des aperçus (menus, écrans) n'y sont pas touchés.
    private const int UiLayer = 5;

    // Familiers cachés par le mod, par identifiant d'objet, pour ne réafficher que ceux-là.
    private static readonly Dictionary<int, PetBehaviour> Hidden = new();

    private static bool _failed;

    /// <summary>Nouvelle partie : les familiers de la partie d'avant n'existent plus.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Hidden.Clear();
        _failed = false;
    }

    /// <summary>Retour au salon : les familiers de la partie finie n'existent plus.</summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
    public static void AfterLobbyStart() => Hidden.Clear();

    // Le jeu peut réafficher un familier de lui-même : on le recache tant qu'il est dans la liste.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PetBehaviour), nameof(PetBehaviour.LateUpdate))]
    public static void AfterPetUpdate(PetBehaviour __instance)
    {
        // Appelé pour chaque familier à chaque image : rien à lire tant qu'aucun n'est caché.
        if (_failed || Hidden.Count == 0) return;

        try
        {
            if (Hidden.ContainsKey(__instance.GetInstanceID()) && __instance.Visible) __instance.Visible = false;
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Familiers des morts : affichage laissé au jeu pour cette partie : {exception}");
        }
    }

    // Une fois par reprise de manche, jamais à chaque image : cherche les familiers dans la scène.
    private static void Sweep()
    {
        var viewer = PlayerControl.LocalPlayer;
        if (viewer == null || viewer.Data == null || ShipStatus.Instance == null) return;

        // Réglage « Surprise » : il annule celui-ci, les familiers restent montrés comme dans le jeu.
        var option = OptionGroupSingleton<MiscOptions>.Instance.HideDeadPets && !Surprise.SurpriseMode.IsOn();
        var viewerDead = viewer.Data.IsDead;
        var hidden = new List<string>();
        var shown = new List<string>();
        var living = 0;
        foreach (var pet in UnityEngine.Object.FindObjectsOfType<PetBehaviour>())
        {
            if (pet == null || pet.gameObject.layer == UiLayer) continue;

            var owner = pet.TargetPlayer;
            var hasOwner = owner != null && owner.Data != null;
            var ofDead = DeadPetRule.BelongsToDead(hasOwner, hasOwner && owner!.Data!.IsDead);
            var id = pet.GetInstanceID();

            // Une réunion vient de finir : tout joueur mort l'est depuis une réunion.
            if (DeadPetRule.IsHidden(option, viewerDead, ofDead, true))
            {
                if (pet.Visible) pet.Visible = false;
                if (Hidden.TryAdd(id, pet)) hidden.Add(Describe(pet, owner, hasOwner));
            }
            else
            {
                if (!ofDead) living++;
                if (!Hidden.Remove(id)) continue;

                // Caché à un relevé précédent, mais son joueur est vivant ou la règle ne tient plus.
                pet.Visible = true;
                shown.Add(Describe(pet, owner, hasOwner));
            }
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Familiers des morts : reprise de la manche, réglage {(option ? "actif" : "coupé")}, vous êtes {(viewerDead ? "mort (un fantôme voit tout)" : "vivant")} ; " +
            $"{hidden.Count} familier(s) caché(s) à ce relevé" + (hidden.Count > 0 ? $" ({string.Join(" ; ", hidden)})" : string.Empty) +
            $", {Hidden.Count} caché(s) en tout, {living} familier(s) de joueur vivant laissé(s)" +
            (shown.Count > 0 ? $", {shown.Count} réaffiché(s) ({string.Join(" ; ", shown)})" : string.Empty) + ".");
    }

    private static string Describe(PetBehaviour pet, PlayerControl? owner, bool hasOwner)
    {
        Vector3 position = pet.transform.position;
        var who = hasOwner ? $"de {owner!.Data!.PlayerName} (mort)" : "sans joueur relié";
        return $"« {pet.name} » {who}, en ({position.x:0.0} ; {position.y:0.0})";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Chez chaque joueur, à la reprise de la manche après une réunion ou une élimination : tous
        // les morts de la carte le sont depuis une réunion, leurs familiers disparaissent.
        [RegisterEvent]
        public static void OnRoundStart(RoundStartEvent e)
        {
            if (e.TriggeredByIntro) return;

            try
            {
                Sweep();
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Familiers des morts : relevé impossible à la reprise de la manche : {exception}");
            }
        }

        // Le joueur local meurt : un fantôme voit tout, les familiers cachés reviennent.
        [RegisterEvent]
        public static void OnPlayerDeath(PlayerDeathEvent e)
        {
            try
            {
                if (Hidden.Count == 0 || e.Player == null || !e.Player.AmOwner) return;

                var shown = 0;
                foreach (var pet in Hidden.Values)
                {
                    if (pet == null) continue;

                    pet.Visible = true;
                    shown++;
                }

                Hidden.Clear();
                ProjetMogusPlugin.Logger.LogInfo($"Familiers des morts : vous êtes mort, {shown} familier(s) caché(s) de nouveau affiché(s).");
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Familiers des morts : familiers non réaffichés à la mort du joueur local : {exception}");
            }
        }
    }
}
