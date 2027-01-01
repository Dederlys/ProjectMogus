using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Networking;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.GameSummary;
using ProjetMogus.Features.Roles.Guesser;
using ProjetMogus.Features.Roles.Medic;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Bomber;

/// <summary>
/// La bombe du Poseur, chez tous les joueurs. La pose est annoncée à tous (message Reactor) et
/// chacun compte le temps depuis la réception, avec sa propre horloge : la bombe se montre,
/// clignote, puis explose chez chacun à peu près au même moment. À l'explosion, chaque joueur
/// décide pour lui-même s'il est touché (l'hôte décide pour les joueurs de test) et l'annonce ;
/// chez tous, le joueur touché meurt alors, en laissant un corps (sans corps si une réunion a
/// commencé entre-temps). Un désamorçage réussi ou une réunion retirent la bombe chez tous, sans
/// explosion. La réunion compte dès que le jeu l'annonce (PlayerControl.StartMeeting, chez tous
/// dans le même ordre que nos messages) et pas seulement quand son écran s'ouvre : ainsi chaque
/// joueur classe pareil un message arrivé juste avant ou juste après elle.
/// Les décisions suivent <see cref="BomberRules"/>.
/// </summary>
[HarmonyPatch]
public static class BomberState
{
    // Bombes posées dans cette partie (numéro -> Poseur), et joueurs déjà tués par chacune
    // (notés avant le meurtre : c'est la marque lue par l'Appât et le Sanglant).
    private static readonly Dictionary<int, byte> Known = new();
    private static readonly Dictionary<int, HashSet<byte>> Victims = new();

    private static Bomb? _bomb;
    private static int _lastId;
    private static bool _failed;
    private static bool _defuseShownLogged;

    // Vrai de l'annonce d'une réunion par le jeu jusqu'à la reprise de la manche.
    private static bool _meetingCalled;

    private static BomberOptions Options => OptionGroupSingleton<BomberOptions>.Instance;

    /// <summary>Vrai si une réunion est annoncée, ouverte, ou si l'éjection qui la suit est en cours.</summary>
    public static bool InMeeting => _meetingCalled || MeetingHud.Instance != null || ExileController.Instance != null;

    /// <summary>Vrai si une bombe est en place chez ce joueur.</summary>
    public static bool HasBomb => _bomb != null;

    /// <summary>Numéro de la bombe en place, ou nul.</summary>
    public static int? ActiveBombId => _bomb?.Id;

    /// <summary>
    /// Secondes de mèche qui restent à la bombe en place, ou nul s'il n'y en a pas. Comptées sur
    /// l'horloge de ce joueur : celle qui fait exploser la bombe chez lui. Écrites sur le bouton
    /// « Bombe » du Poseur (<see cref="BomberBombButton"/>).
    /// </summary>
    public static float? FuseSecondsLeft =>
        _bomb != null ? BomberRules.FuseSecondsLeft(Time.time - _bomb.PlacedAt, Options.FuseTime) : null;

    /// <summary>Numéro à donner à la prochaine bombe : le plus grand vu dans la partie, plus un.</summary>
    public static int NextBombId => _lastId + 1;

    /// <summary>
    /// Vrai si ce joueur est mort (ou en train de mourir) par une bombe dans cette partie. La
    /// marque est posée chez chaque joueur avant le meurtre (voir <see cref="RpcBomberHit"/>) et
    /// lue par l'Appât et le Sanglant, que la mort par la bombe ne déclenche pas. Un mort ne
    /// meurt pas deux fois : la marque reste jusqu'à la partie suivante.
    /// </summary>
    public static bool KilledByBomb(byte playerId)
    {
        foreach (var victims in Victims.Values)
        {
            if (victims.Contains(playerId)) return true;
        }

        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Forget();
        _failed = false;
        _defuseShownLogged = false;
    }

    // Les bombes ne vivent que le temps d'une partie. Une bombe encore en place à la fin de la
    // partie restait en mémoire jusqu'au départ de la carte suivante : pendant la première image
    // de cette carte, sa mèche était écoulée depuis longtemps et elle explosait à son ancien
    // emplacement, avec un mort possible chez un joueur et pas chez les autres (revue du
    // 26 décembre 2026, après le contour du Médecin resté d'une partie à l'autre). Oubliées dès
    // le salon, sans explosion.
    private static void Forget()
    {
        var had = _bomb != null;
        _bomb?.Destroy();
        _bomb = null;
        Known.Clear();
        Victims.Clear();
        _lastId = 0;
        _meetingCalled = false;
        if (had) ProjetMogusPlugin.Logger.LogInfo("Poseur de bombe : bombe encore en place à la fin de la partie oubliée, sans explosion.");
    }

    /// <summary>Distance entre ce joueur et la bombe en place ; très grande s'il n'y en a pas.</summary>
    public static float DistanceToBomb(PlayerControl? player) =>
        player != null && _bomb != null ? Vector2.Distance(player.GetTruePosition(), _bomb.Position) : float.MaxValue;

    /// <summary>Vrai si le bouton Désamorcer doit s'afficher chez ce joueur.</summary>
    public static bool ShowsDefuse(PlayerControl? player, bool defusing)
    {
        if (player == null || player.Data == null) return false;

        var alive = !player.Data.IsDead && !player.Data.Disconnected;
        return BomberRules.ShowsDefuse(alive, VisibleTo(player), DistanceToBomb(player), defusing);
    }

    /// <summary>Vrai si ce joueur peut commencer à désamorcer la bombe en place.</summary>
    public static bool CanDefuse(PlayerControl player)
    {
        var alive = player.Data != null && !player.Data.IsDead && !player.Data.Disconnected;
        return BomberRules.CanDefuse(alive, VisibleTo(player), DistanceToBomb(player), player.CanMove);
    }

    private static bool VisibleTo(PlayerControl player) =>
        _bomb != null && BomberRules.VisibleFor(_bomb.BomberId == player.PlayerId, Time.time - _bomb.PlacedAt, Options.VisibleAfter);

    // ---- Messages ----------------------------------------------------------------------------

    /// <summary>Le Poseur pose la bombe de ce numéro à cet endroit, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.BomberPlace)]
    public static void RpcBomberPlace(this PlayerControl bomber, Vector2 position, int bombId)
    {
        try
        {
            var alive = bomber.Data != null && !bomber.Data.IsDead && !bomber.Data.Disconnected;
            if (!BomberRules.AcceptsPlace(BomberRole.Is(bomber.Data), alive, InMeeting))
            {
                ProjetMogusPlugin.Logger.LogWarning($"Poseur de bombe : bombe de {NameOf(bomber.PlayerId)} refusée (pas le Poseur de bombe vivant, ou réunion en cours).");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("bomb_placed", bomber, null, ("bomb", bombId), ("x", position.x), ("y", position.y));

            if (BomberRules.ExplodesOnReplace(_bomb != null))
            {
                // Chez le Poseur, elle a déjà explosé : l'horloge de ce joueur est un peu en retard.
                var old = _bomb!;
                _bomb = null;
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Poseur de bombe : la bombe n° {old.Id} était encore là chez ce joueur alors qu'une nouvelle arrive ; elle a déjà explosé chez le Poseur, elle explose donc ici maintenant.");
                var local = PlayerControl.LocalPlayer;
                if (local != null && local.Data != null) Explode(old, local, Options.Radius);
                else old.Destroy();
            }

            _bomb = new Bomb(bombId, bomber.PlayerId, position, Time.time);
            Known[bombId] = bomber.PlayerId;
            if (bombId > _lastId) _lastId = bombId;
            _defuseShownLogged = false;

            var options = Options;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Poseur de bombe : bombe n° {bombId} posée par {NameOf(bomber.PlayerId)} en ({position.x:0.0} ; {position.y:0.0}) ; " +
                $"visible de tous dans {options.VisibleAfter:0.#} s, explosion dans {options.FuseTime:0.#} s (horloge de ce joueur), rayon {options.Radius:0.0#}.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : bombe non posée : {exception}");
        }
    }

    /// <summary>Ce joueur a désamorcé la bombe de ce numéro : elle est retirée chez tous, sans explosion.</summary>
    [MethodRpc((uint)ModRpc.BomberDefuse)]
    public static void RpcBomberDefuse(this PlayerControl defuser, int bombId)
    {
        try
        {
            var alive = defuser.Data != null && !defuser.Data.IsDead && !defuser.Data.Disconnected;
            var same = _bomb != null && _bomb.Id == bombId;
            if (!BomberRules.AcceptsDefuse(same, alive, InMeeting))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Poseur de bombe : désamorçage de la bombe n° {bombId} par {NameOf(defuser.PlayerId)} ignoré ici " +
                    $"({(same ? "joueur mort ou réunion en cours" : "cette bombe n'est plus là chez ce joueur : déjà explosée ou retirée")}).");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("bomb_defused", defuser, null, ("bomb", bombId));

            _bomb!.Destroy();
            _bomb = null;
            ProjetMogusPlugin.Logger.LogInfo($"Poseur de bombe : {NameOf(defuser.PlayerId)} désamorce la bombe n° {bombId} ; elle est retirée sans explosion.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : désamorçage non appliqué : {exception}");
        }
    }

    /// <summary>Ce joueur se sait touché par l'explosion de la bombe de ce numéro : il meurt chez tous.</summary>
    [MethodRpc((uint)ModRpc.BomberHit)]
    public static void RpcBomberHit(this PlayerControl victim, int bombId)
    {
        try
        {
            var known = Known.TryGetValue(bombId, out var bomberId);
            var alive = victim.Data != null && !victim.Data.IsDead && !victim.Data.Disconnected;
            var gameOver = ShipStatus.Instance == null || AmongUsClient.Instance == null || AmongUsClient.Instance.IsGameOver;
            var inMeeting = InMeeting;
            var outcome = BomberRules.HitOutcome(known, alive, gameOver, inMeeting);
            ProjetMogus.Journal.GameJournal.Action("bomb_hit", victim, null, ("bomb", bombId), ("bomber", known ? bomberId : null), ("outcome", outcome.ToString()));
            if (outcome == BombHit.Refused)
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Poseur de bombe : {NameOf(victim.PlayerId)} se dit touché par la bombe n° {bombId}, refusé ici " +
                    $"({(!known ? "bombe inconnue" : !alive ? "déjà mort" : "partie finie")}).");
                return;
            }

            if (!Victims.TryGetValue(bombId, out var victims))
            {
                victims = new HashSet<byte>();
                Victims[bombId] = victims;
            }

            victims.Add(victim.PlayerId);

            var bomber = PlayerById(bomberId);
            var present = bomber != null && bomber.Data != null && !bomber.Data.Disconnected;
            var bomberDead = present && bomber!.Data!.IsDead;
            var bomberKills = BomberRules.BomberIsKiller(present, bomberDead, victims.Contains(bomberId));
            var source = bomberKills ? bomber! : victim;

            // Pour le résumé de fin de partie : noté avant la mort.
            DeathLog.Note(victim.PlayerId, DeathCause.Exploded, bomberId);
            if (outcome == BombHit.DiesWithoutBody)
            {
                // Il s'est su touché avant la réunion chez lui : il meurt aussi chez tous, sans
                // corps (ils sont retirés en réunion), comme une devinette du Devin.
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Poseur de bombe : {NameOf(victim.PlayerId)} est tué par la bombe n° {bombId} de {NameOf(bomberId)} ; " +
                    "message arrivé après le début de la réunion ici : mort sans corps, case barrée et votes contre lui rendus.");
                GuesserMeeting.KillInMeeting(victim);
                return;
            }

            // Sans téléportation du « tueur » : MiraAPI ne fige ni n'anime alors le Poseur, même
            // loin ou déjà mort (vérifié dans CoPerformCustomKill).
            ProjetMogusPlugin.Logger.LogInfo(
                $"Poseur de bombe : {NameOf(victim.PlayerId)} est tué par la bombe n° {bombId} de {NameOf(bomberId)} " +
                (bomberKills ? "(le Poseur est l'auteur du meurtre)" : "(le Poseur est mort avant ou parti : la victime est son propre « tueur »)") +
                " ; corps laissé, sans animation ni téléportation.");
            CustomMurderRpc.CustomMurder(source, victim, MurderResultFlags.Succeeded, false, true, false, false, false);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : mort par la bombe non appliquée : {exception}");
        }
    }

    // ---- Réunion -----------------------------------------------------------------------------

    // Le jeu annonce la réunion (chez tous, à son rang parmi les messages) : la bombe est
    // retirée tout de suite, sans explosion, et la réunion compte dès maintenant.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    public static void BeforeStartMeeting()
    {
        try
        {
            if (!_meetingCalled) ProjetMogusPlugin.Logger.LogInfo("Poseur de bombe : réunion annoncée par le jeu ; plus de pose, de désamorçage ni d'explosion jusqu'à la reprise de la manche.");
            _meetingCalled = true;
            RemoveForMeeting("réunion annoncée");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : annonce de réunion non traitée : {exception}");
        }
    }

    private static void RemoveForMeeting(string why)
    {
        if (!BomberRules.RemovedAtMeeting(_bomb != null)) return;

        var bomb = _bomb!;
        _bomb = null;
        ProjetMogusPlugin.Logger.LogInfo($"Poseur de bombe : {why}, la bombe n° {bomb.Id} est retirée sans explosion.");
        bomb.Destroy();
    }

    // ---- Chaque image ------------------------------------------------------------------------

    // Chez chaque joueur : la bombe se montre et clignote, puis explose ; bouton Désamorcer remontré.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        // Hors partie (salon, écran de fin) : tout est oublié tout de suite, même après un abandon.
        if (ShipStatus.Instance == null)
        {
            if (_bomb != null || Known.Count > 0 || Victims.Count > 0 || _meetingCalled) Forget();
            return;
        }

        if (_failed || _bomb == null) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || InMeeting) return;

            var options = Options;
            var elapsed = Time.time - _bomb.PlacedAt;
            if (BomberRules.ExplodesNow(elapsed, options.FuseTime))
            {
                var bomb = _bomb;
                _bomb = null;
                Explode(bomb, local, options.Radius);
                return;
            }

            var secondsLeft = options.FuseTime - elapsed;
            var opacity = BomberRules.Opacity(_bomb.BomberId == local.PlayerId, elapsed, options.VisibleAfter) * BomberRules.BlinkFactor(secondsLeft);
            _bomb.Show(opacity);

            ShowDefuseButton(local);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : suivi de la bombe abandonné pour cette partie : {exception}");
        }
    }

    // MiraAPI cache le bouton Désamorcer dès qu'il n'est plus utile, mais ne le remontre pas seul.
    // Il n'est remontré que si l'interface du jeu est elle-même visible (son bouton Utiliser est
    // affiché, comme pour l'Adjoint) : ni par-dessus une carte, un écran qui cache l'interface,
    // une réunion ou une éjection. Quand l'interface revient, MiraAPI le remontre lui-même s'il
    // le faut, ou cette fonction à l'image suivante.
    private static void ShowDefuseButton(PlayerControl local)
    {
        var role = local.Data.Role;
        var button = CustomButtonSingleton<BomberDefuseButton>.Instance;
        var hud = HudManager.Instance;
        if (role == null || button == null || button.Button == null || hud == null) return;

        var gameHudVisible = hud.UseButton != null && hud.UseButton.isActiveAndEnabled;
        if (!BomberRules.RevealsDefuseButton(button.Enabled(role), button.Button.gameObject.activeSelf, gameHudVisible, InMeeting)) return;

        button.SetActive(true, role);
        if (_defuseShownLogged) return;

        _defuseShownLogged = true;
        ProjetMogusPlugin.Logger.LogInfo($"Poseur de bombe : bouton « Désamorcer » montré à {NameOf(local.PlayerId)}, près de la bombe n° {_bomb!.Id}.");
    }

    // Explosion chez ce joueur (bombe déjà retirée de _bomb) : image, puis chacun dit s'il est
    // touché (l'hôte pour les joueurs de test).
    private static void Explode(Bomb bomb, PlayerControl local, float radius)
    {
        bomb.Destroy();
        ProjetMogusPlugin.Logger.LogInfo($"Poseur de bombe : la bombe n° {bomb.Id} de {NameOf(bomb.BomberId)} explose en ({bomb.Position.x:0.0} ; {bomb.Position.y:0.0}), rayon {radius:0.0#}.");
        Coroutines.Start(CoExplosion(bomb.Position, radius));

        CheckHit(local, bomb, radius);

        // Les joueurs de test n'ont pas de jeu à eux pour se savoir touchés : l'hôte le fait à leur place.
        if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

        // Copie d'abord : chaque mort déclenche d'autres choses (Amoureux) pendant le parcours.
        var dummies = new List<PlayerControl>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.isDummy && player.Data != null) dummies.Add(player);
        }

        foreach (var player in dummies)
        {
            if (player != null) CheckHit(player, bomb, radius);
        }
    }

    private static void CheckHit(PlayerControl player, Bomb bomb, float radius)
    {
        var alive = player.Data != null && !player.Data.IsDead && !player.Data.Disconnected;
        if (!alive) return;

        var distance = Vector2.Distance(player.GetTruePosition(), bomb.Position);

        // Bouclier de début de partie : la bombe ne le touche pas, sans éclair ni rien d'autre.
        if (Misc.FirstShieldState.Protects(player.PlayerId))
        {
            if (BomberRules.IsHit(alive, distance, radius, player.inVent, false))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Poseur de bombe : {NameOf(player.PlayerId)} était dans le rayon (distance {distance:0.00} sur {radius:0.0#}) mais le bouclier de début de partie le protège ; rien ne se passe.");
            }

            return;
        }

        var shielded = MedicShield.Protected == player.PlayerId;
        if (BomberRules.IsHit(alive, distance, radius, player.inVent, shielded))
        {
            ProjetMogusPlugin.Logger.LogInfo($"Poseur de bombe : {NameOf(player.PlayerId)} est touché (distance {distance:0.00} sur {radius:0.0#}) ; annonce à tous.");
            player.RpcBomberHit(bomb.Id);
            return;
        }

        if (BomberRules.SavedByShield(alive, distance, radius, player.inVent, shielded))
        {
            var flash = player == PlayerControl.LocalPlayer && OptionGroupSingleton<MedicOptions>.Instance.ShieldedSeesAttempt;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Poseur de bombe : {NameOf(player.PlayerId)} était dans le rayon (distance {distance:0.00}) mais le bouclier du Médecin le protège ; " +
                (flash ? "éclair du bouclier affiché ici." : "rien d'affiché (réglage du Médecin, ou joueur de test)."));
            if (flash) ScreenFlash.Show(MedicRole.ShieldColor, 0.6f);
            return;
        }

        if (player == PlayerControl.LocalPlayer)
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Poseur de bombe : {NameOf(player.PlayerId)} n'est pas touché (distance {distance:0.00} sur {radius:0.0#}" + (player.inVent ? ", dans un évent" : string.Empty) + ").");
        }
    }

    // L'image de l'explosion grandit jusqu'au rayon et s'efface, devant les joueurs.
    private static IEnumerator CoExplosion(Vector2 position, float radius)
    {
        var made = MakeExplosion(position);
        if (made == null) yield break;

        var (explosion, renderer, width) = made.Value;
        for (var elapsed = 0f; ; elapsed += Time.deltaTime)
        {
            if (!StepExplosion(explosion, renderer, width, elapsed, radius)) yield break;
            yield return null;
        }
    }

    private static (GameObject Object, SpriteRenderer Renderer, float Width)? MakeExplosion(Vector2 position)
    {
        try
        {
            var explosion = new GameObject("ProjetMogusExplosion");
            explosion.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) - 0.05f);
            var renderer = explosion.AddComponent<SpriteRenderer>();
            renderer.sprite = Visuals.Explosion.LoadAsset();
            var width = renderer.sprite != null ? renderer.sprite.bounds.size.x : 0f;
            return (explosion, renderer, width > 0.001f ? width : 2.2f);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : image de l'explosion non créée : {exception}");
            return null;
        }
    }

    // Faux quand l'image est finie (et détruite).
    private static bool StepExplosion(GameObject explosion, SpriteRenderer renderer, float width, float elapsed, float radius)
    {
        try
        {
            if (explosion == null) return false;

            var frame = BomberRules.ExplosionFrame(elapsed, radius);
            if (!frame.HasValue)
            {
                Object.Destroy(explosion);
                return false;
            }

            var scale = frame.Value.Diameter / width;
            explosion.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.color = new Color(1f, 1f, 1f, frame.Value.Alpha);
            return true;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : image de l'explosion abandonnée : {exception}");
            if (explosion != null) Object.Destroy(explosion);
            return false;
        }
    }

    private static PlayerControl? PlayerById(byte id)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return info != null ? info.Object : null;
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    private sealed class Bomb
    {
        private GameObject? _object;
        private SpriteRenderer? _renderer;

        public Bomb(int id, byte bomberId, Vector2 position, float placedAt)
        {
            Id = id;
            BomberId = bomberId;
            Position = position;
            PlacedAt = placedAt;
        }

        public int Id { get; }
        public byte BomberId { get; }
        public Vector2 Position { get; }
        public float PlacedAt { get; }

        // Posée au sol, le bas de l'image aux pieds ; créée seulement chez qui la voit.
        public void Show(float opacity)
        {
            if (opacity <= 0f)
            {
                if (_object != null && _object.activeSelf) _object.SetActive(false);
                return;
            }

            if (_object == null)
            {
                _object = new GameObject("ProjetMogusBomb");
                _renderer = _object.AddComponent<SpriteRenderer>();
                _renderer.sprite = Visuals.BombOnMap.LoadAsset();
                var bounds = _renderer.sprite != null ? _renderer.sprite.bounds : default;
                var lift = bounds.extents.y - bounds.center.y;
                _object.transform.position = new Vector3(Position.x, Position.y + lift, (Position.y / 1000f) + 0.001f);
            }

            if (!_object.activeSelf) _object.SetActive(true);
            if (_renderer != null && Mathf.Abs(_renderer.color.a - opacity) > 0.001f) _renderer.color = new Color(1f, 1f, 1f, opacity);
        }

        public void Destroy()
        {
            if (_object != null) Object.Destroy(_object);
            _object = null;
            _renderer = null;
        }
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Filet : écran de réunion ouvert (normalement la bombe est déjà retirée à l'annonce).
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e)
        {
            try
            {
                RemoveForMeeting("une réunion commence");
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Poseur de bombe : bombe non retirée à la réunion : {exception}");
            }
        }

        // Reprise de la manche (après l'éjection) : la réunion est finie.
        [RegisterEvent]
        public static void OnRoundStart(RoundStartEvent e)
        {
            if (!_meetingCalled) return;

            _meetingCalled = false;
            ProjetMogusPlugin.Logger.LogInfo("Poseur de bombe : la manche reprend, la réunion est finie.");
        }
    }
}
