using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Bait;
using ProjetMogus.Features.Roles.Jester;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Vulture;

/// <summary>
/// Bouton « Manger » du Vautour : vise le corps le plus proche, à la distance de signalement
/// et sans mur entre eux.
/// Le corps disparaît chez tous les joueurs (<see cref="VultureState"/>). Le compteur du bouton
/// donne les corps qui restent à manger avant de gagner.
/// </summary>
public sealed class VultureEatButton : CustomActionButton<DeadBody>
{
    public override string Name => TextKeys.VultureEat;
    public override float Cooldown => OptionGroupSingleton<VultureOptions>.Instance.Cooldown;

    // Le compteur du bouton : les corps qui restent à manger. À zéro, il a gagné.
    public override int MaxUses => (int)OptionGroupSingleton<VultureOptions>.Instance.NumberToWin;
    public override LoadableAsset<Sprite> Sprite => Visuals.Eat;

    // Distance de signalement d'un corps.
    public override float Distance => PlayerControl.LocalPlayer != null ? PlayerControl.LocalPlayer.MaxReportDistance : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is VultureRole;

    public override DeadBody? GetTarget() => VultureState.NearestBody(PlayerControl.LocalPlayer, Distance);

    public override bool IsTargetValid(DeadBody? target) =>
        VultureRules.CanEat(target != null, PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.CanMove);

    // Pas de contour sur un corps.
    public override void SetOutline(bool active)
    {
    }

    protected override void OnClick()
    {
        var vulture = PlayerControl.LocalPlayer;
        var body = Target;
        if (vulture == null || body == null) return;

        vulture.RpcVultureEat(body.ParentId);
    }
}

/// <summary>
/// Ce que tous les joueurs savent du Vautour : chaque corps mangé disparaît chez tous (message
/// Reactor) et le compte monte ; l'hôte annonce la victoire quand le nombre est atteint. Chez
/// le Vautour seul : flèches vers les corps, compteur du bouton tenu à jour, tâches fausses.
/// </summary>
[HarmonyPatch]
public static class VultureState
{
    private static readonly List<GuideArrow> Arrows = new();

    // Joueurs dont le corps a été mangé dans la partie en cours.
    private static readonly HashSet<byte> EatenBodies = new();

    private static int _eaten;
    private static int _arrowsShown;
    private static bool _failed;
    private static bool _taskLockLogged;

    private static VultureOptions Options => OptionGroupSingleton<VultureOptions>.Instance;

    // Le corps de ce joueur peut ne pas encore exister chez un joueur en retard sur le meurtre :
    // on le retire dès qu'il apparaît, pendant quelques secondes.
    private static IEnumerator CoRemoveLater(byte bodyOwnerId)
    {
        for (var tries = 0; tries < 12; tries++)
        {
            yield return new WaitForSeconds(0.25f);
            foreach (var body in Object.FindObjectsOfType<DeadBody>())
            {
                if (body == null || body.ParentId != bodyOwnerId) continue;

                Object.Destroy(body.gameObject);
                Corpses.Forget();
                ProjetMogusPlugin.Logger.LogInfo($"Vautour : le corps de {NameOf(bodyOwnerId)} est apparu après coup ; retiré.");
                yield break;
            }
        }
    }

    /// <summary>
    /// Vrai si le corps de ce joueur a été mangé dans la partie en cours. Lu par l'Appât : un
    /// corps mangé pendant le délai n'est plus signalé par le tueur.
    /// </summary>
    public static bool HasEaten(byte bodyOwnerId) => EatenBodies.Contains(bodyOwnerId);

    /// <summary>Corps le plus proche de ce joueur dans ce rayon, ou nul.</summary>
    public static DeadBody? NearestBody(PlayerControl? from, float radius)
    {
        if (from == null) return null;

        DeadBody? best = null;
        var bestDistance = radius;
        Vector2 origin = from.GetTruePosition();
        foreach (var body in Corpses.Current())
        {
            // Un cadavre caché dans un évent avec le Croque-mort ne se mange pas.
            if (body == null || Undertaker.UndertakerState.IsHidden(body)) continue;

            var distance = Vector2.Distance(origin, body.TruePosition);
            if (distance > bestDistance) continue;

            // Même contrôle que le jeu pour signaler un corps : rien de solide entre les deux.
            // Fait seulement pour un corps déjà assez proche.
            var wall = PhysicsHelpers.AnythingBetween(origin, body.TruePosition, Constants.ShipAndObjectsMask, false);
            if (!VultureRules.InReach(distance, radius, wall)) continue;

            best = body;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>Le Vautour mange le corps de ce joueur : il disparaît chez tous.</summary>
    [MethodRpc((uint)ModRpc.VultureEat)]
    public static void RpcVultureEat(this PlayerControl vulture, byte bodyOwnerId)
    {
        try
        {
            var found = false;
            foreach (var body in Object.FindObjectsOfType<DeadBody>())
            {
                if (body == null || body.ParentId != bodyOwnerId) continue;

                Object.Destroy(body.gameObject);
                found = true;
            }

            Corpses.Forget();
            if (!found)
            {
                // Compté quand même : tous les joueurs doivent garder le même compte.
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Vautour : le corps de {NameOf(bodyOwnerId)} n'est pas (encore) là chez ce joueur ; compté quand même, retiré s'il apparaît.");
                Coroutines.Start(CoRemoveLater(bodyOwnerId));
            }

            EatenBodies.Add(bodyOwnerId);
            ProjetMogus.Journal.GameJournal.Action("body_eaten", vulture, bodyOwnerId, ("found", found));
            var owner = GameData.Instance != null ? GameData.Instance.GetPlayerById(bodyOwnerId) : null;
            if (owner != null && owner.Object != null && owner.Object.HasModifier<BaitModifier>())
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Vautour : le corps mangé est celui d'un Appât ({NameOf(bodyOwnerId)}) ; si son tueur ne l'a pas encore signalé, il ne le signalera pas.");
            }

            _eaten++;
            var needed = (int)Options.NumberToWin;
            var alive = vulture.Data != null && !vulture.Data.IsDead && VultureRole.Is(vulture.Data);
            var won = VultureRules.HasWon(_eaten, needed, alive);
            var host = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Vautour : {NameOf(vulture.PlayerId)} mange le corps de {NameOf(bodyOwnerId)}, qui disparaît ; {_eaten} corps sur {needed}" +
                (won ? (host ? " : il gagne seul, hôte, annonce de la fin de partie." : " : il gagne seul, l'hôte annonce la fin de partie.") : "."));

            // L'hôte annonce ; les autres retiennent la victoire, au cas où l'hôte tomberait à cet instant.
            if (won)
            {
                var winner = vulture.Data!;
                PendingWin.Note(
                    $"le Vautour {NameOf(vulture.PlayerId)} a mangé {_eaten} corps sur {needed}",
                    () => CustomGameOver.Trigger<VultureGameOver>(new[] { winner }));
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Vautour : corps non mangé : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _eaten = 0;
        EatenBodies.Clear();
        _arrowsShown = 0;
        _failed = false;
        Corpses.Forget();
        _taskLockLogged = false;
        VultureGameOver.WinnerIds.Clear();
    }

    // Chez le Vautour seul : compteur du bouton, flèches vers les corps.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        // Hors partie (salon, écran de fin) : les corps mangés sont oubliés tout de suite, les
        // numéros de joueur étant redistribués au salon ; même après un abandon de l'affichage.
        if (ShipStatus.Instance == null && EatenBodies.Count > 0) EatenBodies.Clear();

        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var isVulture = local != null && local.Data != null && ShipStatus.Instance != null && VultureRole.Is(local.Data);
            var alive = isVulture && !local!.Data!.IsDead;
            var inMeeting = MeetingHud.Instance != null;

            // Le compteur suit le compte commun à tous les joueurs (MiraAPI le baisse aussi au
            // clic, et un rôle repris avec l'outil de test repartirait du réglage).
            if (alive)
            {
                var button = CustomButtonSingleton<VultureEatButton>.Instance;
                var left = VultureRules.CorpsesLeft(_eaten, (int)Options.NumberToWin);
                if (button != null && button.UsesLeft != left) button.SetUses(left);
            }

            var used = 0;
            if (VultureRules.ShowsArrows(Options.ShowArrows, isVulture, alive, inMeeting))
            {
                foreach (var body in Corpses.Current())
                {
                    if (body == null) continue;

                    if (used == Arrows.Count) Arrows.Add(new GuideArrow("ProjetMogusVultureArrow", VultureRole.Color));
                    Arrows[used++].PointAt(body.transform.position);
                }
            }

            for (var index = used; index < Arrows.Count; index++) Arrows[index].Hide();

            // Une ligne à chaque changement, chez le Vautour seul : dit si une flèche a existé pour
            // un corps (séance du 19 décembre 2026 : flèche dite absente, rien dans le journal).
            if (isVulture && used != _arrowsShown)
            {
                var why = used > 0 ? "une par corps connu sur la carte"
                    : !Options.ShowArrows ? "réglage « flèches vers les corps » coupé"
                    : !alive ? "le Vautour est mort"
                    : inMeeting ? "réunion en cours"
                    : "plus aucun corps sur la carte";
                ProjetMogusPlugin.Logger.LogInfo($"Vautour : {used} flèche(s) vers les corps affichée(s), contre {_arrowsShown} avant ({why}).");
                _arrowsShown = used;
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Vautour : affichage abandonné pour cette partie : {exception}");
        }
    }

    // Tâches fausses, comme le Bouffon : il garde seulement les réparations de sabotage.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
    public static void AfterConsoleCanUse(Console __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (!couldUse && !canUse) return;
        if (JesterRules.CanUseConsole(VultureRole.Is(pc), __instance.AllowImpostor)) return;

        canUse = false;
        couldUse = false;
        __result = float.MaxValue;

        if (!_taskLockLogged)
        {
            _taskLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo("Vautour : consoles de tâche inutilisables pour lui (ses tâches sont fausses) ; les réparations de sabotage restent possibles.");
        }
    }

    // En tout dernier, après MiraAPI : la liste des gagnants est celle annoncée par l'hôte.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void AfterGameEnd(EndGameResult endGameResult)
    {
        try
        {
            if (endGameResult == null || endGameResult.GameOverReason != CustomGameOver.GameOverReason<VultureGameOver>()) return;

            var winners = EndGameResult.CachedWinners;
            var before = winners.Count;
            winners.Clear();
            var names = new List<string>();
            foreach (var id in VultureGameOver.WinnerIds)
            {
                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
                if (info == null) continue;

                winners.Add(new CachedPlayerData(info));
                names.Add(info.PlayerName);
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Vautour : écran de fin, gagnants ({before} d'après les rôles) fixés à : " +
                (names.Count > 0 ? string.Join(", ", names) : "personne (gagnant introuvable)") + ".");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Vautour : liste des gagnants non corrigée : {exception}");
        }
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }
}
