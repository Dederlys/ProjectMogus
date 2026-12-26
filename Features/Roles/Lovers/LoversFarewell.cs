using System;
using System.Collections;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using ProjetMogus.Localization;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>
/// Mort de chagrin montrée à tous après un vote (demande de l'utilisateur, 14 décembre 2026).
/// Avec « les deux meurent », quand un amoureux est éjecté, son partenaire meurt aussitôt en
/// réunion, sans corps (<see cref="LoversState.Events.OnPlayerDeath"/>), et les autres joueurs ne
/// voyaient rien. Juste après l'éjection, chaque joueur rejoue chez lui une seconde éjection,
/// celle du partenaire, avec le texte « %name% n'a pas supporté de perdre %partner%. ».
/// Pas de réglage pour la cacher (décision de l'utilisateur le même jour : « ne pas afficher
/// quelque chose qui est réellement en train de se passer n'est pas une bonne idée »).
/// </summary>
/// <remarks>
/// La seconde éjection est purement visuelle : elle n'exile personne (pas de joueur lié,
/// seulement sa tenue, comme le jeu le fait pour un éjecté déconnecté) ; la mort a déjà eu lieu.
/// Sur The Airship, l'éjection finit par le choix du point d'apparition : une seconde scène
/// passerait par-dessus, on ajoute plutôt la phrase au texte de l'éjection (voir
/// <see cref="LoversRules.Farewell"/>). MiraAPI annonce un début de manche à la fin de chaque
/// éjection : un seul part par réunion (voir <see cref="LoversRoundStarts"/>).
/// Supposition à vérifier en jeu : <c>PlayerControl.CanMove</c> est faux tant
/// qu'<c>ExileController.Instance</c> existe, donc personne ne bouge pendant la seconde éjection
/// (notre scène devient l'instance du jeu en s'éveillant) ; seule une image ou deux entre les
/// deux scènes laisse la main aux joueurs.
/// </remarks>
[HarmonyPatch]
public static class LoversFarewell
{
    /// <summary>Délai de garde pour la fin de la première éjection, en secondes, avant abandon.</summary>
    private const float GiveUpSeconds = 10f;

    /// <summary>Profondeur de la scène d'éjection sous l'interface, celle qu'utilise le jeu.</summary>
    private const float ExileDepth = -60f;

    /// <summary>Images pendant lesquelles la ligne d'adieu de The Airship est relue et remise si effacée.</summary>
    private const int AirshipLinePasses = 30;

    private static readonly LoversRoundStarts RoundStarts = new();

    // Notre seconde éjection, tant qu'elle existe ; et le numéro de réunion, pour qu'une
    // attente d'une réunion passée n'agisse pas sur la suivante.
    private static ExileController? _scene;
    private static int _generation;

    private static LoversOptions Options => OptionGroupSingleton<LoversOptions>.Instance;

    /// <summary>
    /// Vrai pendant que la seconde éjection attend la fin de la première, et tant qu'elle est à
    /// l'écran : l'animation de chagrin attend (<see cref="GriefOverlay"/>).
    /// </summary>
    public static bool Busy => RoundStarts.Busy;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart() => Reset();

    private static void Reset()
    {
        _generation++;
        _scene = null;
        RoundStarts.Reset();
    }

    /// <summary>
    /// Chez chaque joueur, quand <paramref name="partner"/> vient de mourir de chagrin en réunion
    /// ou pendant une élimination, après <paramref name="dead"/>. Prévoit la seconde éjection si
    /// c'est un vote qui a éjecté <paramref name="dead"/>.
    /// </summary>
    internal static void OnPartnerDied(PlayerControl dead, PlayerControl partner)
    {
        try
        {
            var deadName = LoversState.NameOf(dead.PlayerId);
            var partnerName = LoversState.NameOf(partner.PlayerId);
            var first = ExileController.Instance;
            var exiled = first != null && first.initData != null ? first.initData.networkedPlayer : null;
            var byVote = exiled != null && exiled.PlayerId == dead.PlayerId;
            var airship = first != null && first.TryCast<AirshipExileController>() != null;

            var kind = LoversRules.Farewell(partnerDiesToo: true, byVote, airship);
            switch (kind)
            {
                case LoversFarewellKind.None:
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Amoureux : pas de seconde éjection pour {partnerName} ({deadName} n'a pas été éjecté par un vote, il est mort en réunion : la case barrée le montre déjà à tous).");
                    return;

                case LoversFarewellKind.LineOnFirstEjection:
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Amoureux : The Airship, pas de seconde éjection pour {partnerName} (le choix du point d'apparition suit l'éjection) ; la phrase d'adieu est sur l'éjection de {deadName}.");
                    return;
            }

            if (Busy)
            {
                ProjetMogusPlugin.Logger.LogInfo($"Amoureux : seconde éjection déjà prévue dans cette réunion ; pas une autre pour {partnerName}.");
                return;
            }

            // Un vote : la première éjection est à l'écran.
            var shown = first!;
            var text = Texts.Get(TextKeys.LoversFarewell).Replace("%name%", partnerName).Replace("%partner%", deadName);
            RoundStarts.Schedule();
            ProjetMogusPlugin.Logger.LogInfo(
                $"Amoureux : seconde éjection prévue pour {partnerName} après celle de {deadName} (éjecté par le vote ; toujours montrée, sans réglage) ; elle attend la fin de la première ({shown.GetIl2CppType().Name}).");
            Coroutines.Start(CoSecondEjection(_generation, shown, partner.Data, text));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : seconde éjection non prévue : {exception}");
            Finish("prévision ratée");
        }
    }

    private static IEnumerator CoSecondEjection(int generation, ExileController first, NetworkedPlayerInfo partner, string text)
    {
        // Jamais dans l'image de la mort : la première éjection est encore en train de finir.
        yield return null;

        var waited = 0f;
        while (generation == _generation && FirstStillShown(first) && waited < GiveUpSeconds)
        {
            yield return null;
            waited += Time.deltaTime;
        }

        if (generation != _generation) yield break;

        if (waited >= GiveUpSeconds)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Amoureux : seconde éjection abandonnée, la première est encore à l'écran au bout de {GiveUpSeconds:0} s.");
            Finish("abandon");
            yield break;
        }

        if (!Create(partner, text))
        {
            Finish("création ratée");
            yield break;
        }

        while (generation == _generation && SceneStillShown()) yield return null;

        if (generation == _generation) Finish("finie");
    }

    // Vrai tant que la première éjection est l'éjection à l'écran du jeu.
    private static bool FirstStillShown(ExileController first)
    {
        try
        {
            var current = ExileController.Instance;
            return current != null && current == first;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : fin de la première éjection illisible, on la tient pour finie : {exception.Message}");
            return false;
        }
    }

    // Vrai tant que notre seconde éjection existe (le jeu la détruit à sa fin).
    private static bool SceneStillShown()
    {
        try
        {
            return _scene != null;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : seconde éjection illisible, on la tient pour finie : {exception.Message}");
            return false;
        }
    }

    // Crée la scène comme le jeu à la fin d'un vote, mais sans joueur à exiler.
    private static bool Create(NetworkedPlayerInfo partner, string text)
    {
        ExileController? scene = null;
        try
        {
            var ship = ShipStatus.Instance;
            var hud = HudManager.Instance;
            if (ship == null || hud == null || ship.ExileCutscenePrefab == null || partner == null)
            {
                ProjetMogusPlugin.Logger.LogWarning("Amoureux : seconde éjection non créée, la partie n'est plus là (vaisseau, interface ou joueur absent).");
                return false;
            }

            scene = Object.Instantiate(ship.ExileCutscenePrefab);
            scene.transform.SetParent(hud.transform, false);
            scene.transform.localPosition = new Vector3(0f, 0f, ExileDepth);

            var init = new ExileController.InitProperties
            {
                outfit = partner.DefaultOutfit,
                networkedPlayer = null,
                voteTie = false,
                wasOverruled = false,
                isImpostor = false,
                confirmImpostor = false,
            };
            scene.Begin(init);

            scene.completeString = text;
            if (scene.ImpostorText != null) scene.ImpostorText.text = string.Empty;

            _scene = scene;
            RoundStarts.Show();
            ProjetMogusPlugin.Logger.LogInfo(
                $"Amoureux : seconde éjection créée ({scene.GetIl2CppType().Name}, sans joueur à exiler, tenue de {partner.PlayerName}) avec le texte « {text} ».");
            return true;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : seconde éjection non créée, la partie continue sans : {exception}");
            try
            {
                if (scene != null) Object.Destroy(scene.gameObject);
            }
            catch (Exception destroyError)
            {
                ProjetMogusPlugin.Logger.LogError($"Amoureux : scène ratée non détruite : {destroyError.Message}");
            }

            _scene = null;
            return false;
        }
    }

    // Seconde éjection finie, ratée ou abandonnée : si le début de manche a été retenu et
    // qu'aucun n'est parti, on le lance soi-même, pour que la manche commence quand même.
    private static void Finish(string why)
    {
        _scene = null;
        if (!RoundStarts.End())
        {
            ProjetMogusPlugin.Logger.LogInfo($"Amoureux : seconde éjection terminée ({why}) ; aucun début de manche à relancer.");
            return;
        }

        // La partie a pu finir pendant l'éjection : aucune manche ne commence après la fin.
        var client = AmongUsClient.Instance;
        if (ShipStatus.Instance == null || client == null || client.IsGameOver)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Amoureux : seconde éjection terminée ({why}) ; la partie est finie, le début de manche retenu n'est pas relancé.");
            return;
        }

        ProjetMogusPlugin.Logger.LogInfo($"Amoureux : seconde éjection terminée ({why}) ; le début de manche retenu n'est jamais parti, il est lancé maintenant.");
        try
        {
            MiraEventManager.InvokeEvent(new RoundStartEvent(false));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : début de manche retenu non relancé : {exception}");
        }
    }

    // On ne sait pas si l'événement passe avant ou après que le jeu écrive son texte : la ligne
    // est relue pendant une demi-seconde environ, et remise si elle a été effacée.
    private static IEnumerator CoKeepLine(ExileController controller, string line)
    {
        for (var pass = 0; pass < AirshipLinePasses; pass++)
        {
            yield return null;
            if (!KeepLine(controller, line, pass)) yield break;
        }
    }

    // Remet la ligne si elle a été effacée. Faux si l'éjection n'est plus là ou illisible.
    private static bool KeepLine(ExileController controller, string line, int pass)
    {
        try
        {
            if (controller == null) return false;

            var text = controller.completeString;
            var withLine = LoversRules.WithFarewellLine(text, line);
            if (string.Equals(withLine, text, StringComparison.Ordinal)) return true;

            controller.completeString = withLine;
            ProjetMogusPlugin.Logger.LogInfo($"Amoureux : The Airship, phrase d'adieu effacée par le jeu, remise (image {pass + 1}).");
            return true;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : The Airship, phrase d'adieu non relue : {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e) => Reset();

        // MiraAPI annonce un début de manche à la fin de chaque éjection : un seul part par réunion,
        // de préférence après la seconde éjection. L'introduction n'est pas concernée.
        [RegisterEvent]
        public static void OnBeforeRoundStart(BeforeRoundStartEvent e)
        {
            try
            {
                if (e.TriggeredByIntro) return;

                var phase = RoundStarts.Phase;
                var passedBefore = RoundStarts.Passed;
                if (RoundStarts.OnRoundStart() == LoversRoundStart.Hold)
                {
                    e.Cancel();
                    ProjetMogusPlugin.Logger.LogInfo(
                        "Amoureux : début de manche retenu, " +
                        (passedBefore ? "un autre est déjà parti dans cette réunion." : "la seconde éjection (mort de chagrin) va suivre ; il partira à sa fin."));
                    return;
                }

                if (phase != LoversFarewellPhase.Idle)
                {
                    ProjetMogusPlugin.Logger.LogInfo("Amoureux : début de manche laissé passer à la fin de la seconde éjection (aucun n'est parti avant dans cette réunion).");
                }
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Amoureux : début de manche non examiné : {exception}");
            }
        }

        // The Airship : la phrase d'adieu s'ajoute à l'éjection de l'amoureux, au moment où elle
        // commence (son partenaire est encore vivant). Notre seconde éjection (sans joueur) est ignorée.
        [RegisterEvent]
        public static void OnEjection(EjectionEvent e)
        {
            try
            {
                var controller = e.ExileController;
                if (controller == null || (_scene != null && controller == _scene)) return;

                var exiled = controller.initData != null ? controller.initData.networkedPlayer : null;
                if (exiled == null) return;

                var partnerId = LoversState.PartnerOf(exiled.PlayerId);
                if (!partnerId.HasValue) return;

                var partner = LoversState.PlayerById(partnerId.Value);
                var alive = partner != null && partner.Data != null && !partner.Data.IsDead;
                var airship = controller.TryCast<AirshipExileController>() != null;
                var kind = LoversRules.Farewell(LoversRules.PartnerDiesToo(Options.BothDie, alive), byVote: true, airship);
                if (kind != LoversFarewellKind.LineOnFirstEjection) return;

                var line = Texts.Get(TextKeys.LoversFarewell)
                    .Replace("%name%", LoversState.NameOf(partnerId.Value))
                    .Replace("%partner%", exiled.PlayerName);
                controller.completeString = LoversRules.WithFarewellLine(controller.completeString, line);
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Amoureux : The Airship, phrase « {line} » ajoutée à l'éjection de {exiled.PlayerName} (pas de seconde éjection : le choix du point d'apparition suit).");
                Coroutines.Start(CoKeepLine(controller, line));
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Amoureux : phrase d'adieu non ajoutée à l'éjection : {exception}");
            }
        }
    }
}
