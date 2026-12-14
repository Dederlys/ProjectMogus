using System;
using System.Collections;
using System.Linq;
using MiraAPI.Utilities.Assets;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>
/// Animation de l'amoureux qui meurt de chagrin, par-dessus le jeu, chez lui seul (demande de
/// l'utilisateur le 13 décembre 2026 : 3,0 s, chute sur le ventre ; reprise le 14 décembre à la
/// manière des animations de meurtre du jeu). Éclair blanc, la bande du jeu s'ouvre, son
/// personnage apparaît, pleure, une bulle montre un cœur qui se fêle puis se brise, il tombe à
/// plat ventre, la bande se referme. Le déroulé est dans <see cref="GriefRules"/>.
/// Elle ne se joue que pour une mort en pleine manche : après un vote, la seconde éjection la
/// montre déjà (<see cref="LoversFarewell"/>), et en réunion elle était en partie cachée par les
/// cases de vote (décision de l'utilisateur, 14 décembre 2026).
/// </summary>
/// <remarks>
/// Le personnage est une copie du modèle de l'écran d'introduction du jeu
/// (<c>HudManager.IntroPrefab.PlayerPrefab</c>), habillé comme le joueur, comme pour le bandeau
/// du Pyromane. L'ensemble est posé à la place de l'animation de meurtre du jeu
/// (<c>HudManager.KillOverlay</c>), qui se dessine par-dessus le jeu et les réunions.
/// La bande est une copie de celle de cette animation (<c>KillOverlay.flameParent</c>, rose
/// pâle striée aux bords rouges), prise dans le jeu au moment de jouer ; si elle manque, deux
/// rectangles de mêmes teintes la remplacent.
/// Les tailles et places ci-dessous viennent de l'aperçu (1 point de l'aperçu = 0,02 unité) ;
/// la taille du personnage est une estimation, à régler au premier essai en jeu.
/// </remarks>
public static class GriefOverlay
{
    // Hauteur estimée du modèle de personnage à l'échelle 1. Les places ci-dessous ont été
    // dessinées pour un personnage haut de 2,7 (aperçu du 13 décembre) : toute la scène est
    // ensuite réduite d'un bloc à la taille des victimes du jeu (GriefRules.CharacterHeight).
    private const float ModelHeight = 1.35f;
    private const float DesignHeight = 2.7f;

    // Sol et place du personnage du dessin d'origine : la bulle se place par rapport à eux.
    private const float GroundY = -1.76f;
    private const float CharacterX = -0.65f;
    // Où se tiennent les pieds sur la bande du jeu : un peu à gauche du centre, vers le bas de la
    // bande (mesuré sur les animations de meurtre du jeu, pieds à 12 % du bas de la bande).
    private const float StageX = -0.9f;
    private const float StageGroundY = -1.4f;
    private const float ShakeWidth = 0.044f;

    // Départ des larmes (bord de la visière), depuis les pieds du personnage ; taille d'une larme.
    private const float TearsX = 0.56f;
    private const float TearsY = 1.76f;
    private const float TearScale = 0.75f;

    // Bulle : place de son centre ; le cœur est au milieu du corps de la bulle, à 80 %.
    private const float BubbleX = 2.0f;
    private const float BubbleY = 1.08f;
    private const float HeartUp = 0.26f;
    private const float HeartScale = 0.8f;
    // Pointe du bas du cœur sous le centre de son image ; écart des moitiés brisées.
    private const float HeartTipDown = 0.55f;
    private const float SplitAside = 0.16f;
    private const float SplitDown = 0.08f;
    private const float SplitAngle = 14f;

    // Rebond à l'atterrissage, et grossissement du tremblement des sanglots (poses franches).
    private const float BounceHeight = 0.12f;
    private const float ShakeBoost = 1.5f;

    // Bande de secours, si celle du jeu manque : derrière le personnage, aux teintes de celle du jeu.
    private const float BandY = -0.2f;
    private const float BandHeight = 3.4f;
    private const float BandBorder = 0.25f;
    private const float BandBehind = 1f;
    private const float FallbackDepth = -50f;

    private const float SoundVolume = 0.8f;
    private const string SoundResource = "ProjetMogus.Resources.Chagrin.wav";

    private static readonly Color BandColor = new Color32(242, 184, 192, 255);
    private static readonly Color BandEdgeColor = new Color32(179, 20, 27, 255);

    private static readonly LoadableAsset<Sprite> TearImage = Image("ChagrinLarme");
    private static readonly LoadableAsset<Sprite> BubbleImage = Image("ChagrinBulle");
    private static readonly LoadableAsset<Sprite> HeartImage = Image("ChagrinCoeur");
    private static readonly LoadableAsset<Sprite> HeartLeftImage = Image("ChagrinCoeurGauche");
    private static readonly LoadableAsset<Sprite> HeartRightImage = Image("ChagrinCoeurDroit");

    private static LoadableAsset<AudioClip>? _sound;
    private static Sprite? _white;
    private static bool _playing;
    private static bool _failed;

    /// <summary>
    /// Lance l'animation chez le joueur local, qui vient de mourir de chagrin. Si une élimination
    /// est à l'écran, elle attend qu'elle soit finie. Une animation manquée ne casse rien.
    /// </summary>
    /// <param name="player">L'amoureux qui meurt (le joueur local).</param>
    /// <param name="partnerName">Son partenaire, mort juste avant, pour le journal.</param>
    public static void Play(NetworkedPlayerInfo? player, string partnerName)
    {
        if (_failed || _playing || player == null) return;

        _playing = true;
        Coroutines.Start(CoPlay(player, partnerName));
    }

    private static IEnumerator CoPlay(NetworkedPlayerInfo player, string partnerName)
    {
        var scene = Build(player, partnerName);
        if (scene == null)
        {
            _playing = false;
            yield break;
        }

        PlaySound();

        var elapsed = 0f;
        var step = GriefStep.Enter;
        while (scene.Root != null && !GriefRules.Done(elapsed))
        {
            if (!Apply(scene, elapsed)) break;

            var now = GriefRules.Step(elapsed);
            if (now != step)
            {
                step = now;
                ProjetMogusPlugin.Logger.LogInfo($"Amoureux : animation de chagrin, {Describe(step)} à {elapsed:0.00} s.");
            }

            yield return null;
            elapsed += Time.deltaTime;
        }

        if (scene.Root != null) Object.Destroy(scene.Root);
        _playing = false;
        ProjetMogusPlugin.Logger.LogInfo($"Amoureux : animation de chagrin finie au bout de {elapsed:0.00} s.");
    }

    // Tout ce que l'animation fait bouger.
    private sealed class Scene
    {
        public GameObject Root = null!;
        public SpriteRenderer Flash = null!;
        public Transform Band = null!;
        public Vector3 BandScale = Vector3.one;
        public Transform Feet = null!;
        public SpriteRenderer[] Tears = Array.Empty<SpriteRenderer>();
        public Transform BubbleRoot = null!;
        public SpriteRenderer Bubble = null!;
        public SpriteRenderer Heart = null!;
        public Transform LeftTip = null!;
        public Transform RightTip = null!;
        public SpriteRenderer HeartLeft = null!;
        public SpriteRenderer HeartRight = null!;
    }

    private static Scene? Build(NetworkedPlayerInfo player, string partnerName)
    {
        GameObject? root = null;
        try
        {
            var hud = HudManager.Instance;
            if (hud == null || hud.IntroPrefab == null || hud.IntroPrefab.PlayerPrefab == null)
            {
                ProjetMogusPlugin.Logger.LogWarning("Amoureux : animation de chagrin non jouée, l'interface de jeu n'est pas là.");
                return null;
            }

            var camera = Camera.main;
            var half = camera != null ? camera.orthographicSize : 3f;
            var aspect = camera != null ? camera.aspect : 16f / 9f;

            // À la place de l'animation de meurtre du jeu, qui passe devant le jeu et les réunions.
            var overlay = hud.KillOverlay != null ? hud.KillOverlay.transform : null;
            var depth = overlay != null && overlay.parent == hud.transform ? overlay.localPosition.z : FallbackDepth;

            root = new GameObject("ProjetMogusGrief") { layer = hud.gameObject.layer };
            root.transform.SetParent(hud.transform, false);
            root.transform.localPosition = new Vector3(0f, 0f, depth);

            var scene = new Scene { Root = root };
            var width = (2f * half * aspect) + 4f;
            scene.Flash = Box(root.transform, "Eclair", new Vector3(0f, 0f, -3f), new Vector2(width, (2f * half) + 2f), Color.white);
            var bandSource = BuildBand(scene, root.transform, hud, width);

            // Personnage, larmes et bulle tiennent sur une « scène » posée aux pieds du personnage,
            // réduite d'un bloc pour qu'il ait la taille des victimes des animations de meurtre du jeu.
            var victimScale = GameVictimScale(hud, overlay);
            var height = GriefRules.CharacterHeight(ModelHeight, victimScale);
            var stage = new GameObject("Scene") { layer = root.layer };
            stage.transform.SetParent(root.transform, false);
            stage.transform.localPosition = new Vector3(StageX, StageGroundY, 0f);
            stage.transform.localScale = new Vector3(height / DesignHeight, height / DesignHeight, 1f);

            // Le personnage tourne autour de ses pieds pour tomber.
            var feet = new GameObject("Pieds") { layer = root.layer };
            feet.transform.SetParent(stage.transform, false);
            scene.Feet = feet.transform;

            var scale = DesignHeight / ModelHeight;
            var icon = Object.Instantiate(hud.IntroPrefab.PlayerPrefab, feet.transform);
            icon.gameObject.name = "Personnage";
            icon.UpdateFromPlayerOutfit(player.DefaultOutfit, PlayerMaterial.MaskType.None, false, false, null, true);
            icon.ToggleName(false);
            icon.SetFlipX(false);
            icon.transform.localScale = Vector3.one * scale;
            icon.transform.localPosition = new Vector3(0f, DesignHeight / 2f, 0f);
            var bodyParts = icon.GetComponentsInChildren<SpriteRenderer>(true).Length;

            scene.Tears = new SpriteRenderer[GriefRules.TearCount];
            for (var i = 0; i < scene.Tears.Length; i++)
            {
                scene.Tears[i] = Picture(stage.transform, $"Larme{i}", TearImage.LoadAsset(), new Vector3(0f, 0f, -2f), TearScale);
            }

            var bubble = new GameObject("Bulle") { layer = root.layer };
            bubble.transform.SetParent(stage.transform, false);
            bubble.transform.localPosition = new Vector3(BubbleX - CharacterX, BubbleY - GroundY, -2f);
            scene.BubbleRoot = bubble.transform;
            scene.Bubble = Picture(bubble.transform, "Fond", BubbleImage.LoadAsset(), Vector3.zero, 1f);
            scene.Heart = Picture(bubble.transform, "Coeur", HeartImage.LoadAsset(), new Vector3(0f, HeartUp, -0.1f), HeartScale);
            scene.LeftTip = Tip(bubble.transform, "PointeGauche");
            scene.RightTip = Tip(bubble.transform, "PointeDroite");
            scene.HeartLeft = Picture(scene.LeftTip, "MoitieGauche", HeartLeftImage.LoadAsset(), new Vector3(0f, HeartTipDown, 0f), 1f);
            scene.HeartRight = Picture(scene.RightTip, "MoitieDroite", HeartRightImage.LoadAsset(), new Vector3(0f, HeartTipDown, 0f), 1f);

            Apply(scene, 0f);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Amoureux : {player.PlayerName} meurt de chagrin après {partnerName} ; animation lancée ici seulement ({GriefRules.Seconds:0.0} s à {GriefRules.FramesPerSecond} images par seconde, chute sur le ventre). " +
                $"Posée à la profondeur {depth:0.0} ({(overlay != null ? "celle de l'animation de meurtre du jeu" : "valeur de secours")}), " +
                $"bande : {bandSource} ; " +
                $"écran de {2f * half * aspect:0.0} x {2f * half:0.0}, personnage haut de {height:0.00} ({bodyParts} image(s) ; " +
                (GriefRules.UsesGameScale(ModelHeight, victimScale)
                    ? $"taille des victimes du jeu, à l'échelle {victimScale:0.00}"
                    : $"taille mesurée sur les animations du jeu, l'échelle lue dans le jeu ({victimScale:0.00}) étant absente ou hors bornes") +
                ").");
            return scene;
        }
        catch (Exception exception)
        {
            // Images absentes ou modèle du jeu changé : la mort a déjà eu lieu, on se passe d'animation.
            _failed = true;
            if (root != null) Object.Destroy(root);
            ProjetMogusPlugin.Logger.LogError($"Amoureux : animation de chagrin non créée, plus d'essai dans cette séance de jeu : {exception}");
            return null;
        }
    }

    // La bande de l'animation de meurtre du jeu, copiée telle quelle ; à défaut, deux rectangles.
    // Rend ce qui a été posé, pour le journal.
    private static string BuildBand(Scene scene, Transform root, HudManager hud, float width)
    {
        var holder = new GameObject("Bande") { layer = root.gameObject.layer };
        holder.transform.SetParent(root, false);
        holder.transform.localPosition = new Vector3(0f, 0f, BandBehind);
        scene.Band = holder.transform;

        try
        {
            var flame = hud.KillOverlay != null ? hud.KillOverlay.flameParent : null;
            if (flame != null)
            {
                var copy = Object.Instantiate(flame, holder.transform, false);
                copy.name = "BandeDuJeu";
                copy.SetActive(true);
                // Le jeu la laisse réduite et penchée entre deux animations : remise droite, à sa taille.
                copy.transform.localScale = Vector3.one;
                copy.transform.localRotation = Quaternion.identity;
                var renderers = copy.GetComponentsInChildren<SpriteRenderer>(true);
                var bounds = renderers.Length > 0 ? renderers[0].bounds : default;
                for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                return $"celle du jeu ({renderers.Length} image(s), {bounds.size.x:0.0} x {bounds.size.y:0.0}, posée en {copy.transform.localPosition.x:0.0} ; {copy.transform.localPosition.y:0.0})";
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Amoureux : bande de l'animation de meurtre du jeu non copiée, bande de secours à la place : {exception.Message}");
        }

        Box(holder.transform, "BandeBord", new Vector3(0f, BandY, 0.1f), new Vector2(width * 1.2f, BandHeight + (2f * BandBorder)), BandEdgeColor);
        Box(holder.transform, "BandeFond", new Vector3(0f, BandY, 0f), new Vector2(width * 1.2f, BandHeight), BandColor);
        return "de secours (celle du jeu est introuvable)";
    }

    // Met chaque élément à sa place pour ce moment. Faux si l'affichage a échoué.
    private static bool Apply(Scene scene, float elapsed)
    {
        try
        {
            var frame = GriefRules.At(elapsed);

            scene.Flash.enabled = frame.Flash;
            scene.Band.gameObject.SetActive(frame.BandScale > 0f);
            scene.Band.localScale = new Vector3(scene.BandScale.x, scene.BandScale.y * frame.BandScale, scene.BandScale.z);
            scene.Band.localRotation = Quaternion.Euler(0f, 0f, frame.BandAngle);

            // Places comptées depuis les pieds du personnage, dans la scène réduite.
            var x = frame.Shake * ShakeWidth * ShakeBoost;
            scene.Feet.gameObject.SetActive(frame.Character);
            scene.Feet.localPosition = new Vector3(x, frame.Lift * BounceHeight, -1f);
            // Le personnage regarde à droite : tomber sur le ventre, c'est basculer vers la droite.
            scene.Feet.localRotation = Quaternion.Euler(0f, 0f, -frame.FallAngle);
            scene.Feet.localScale = new Vector3(frame.StretchX, frame.StretchY, 1f);

            for (var i = 0; i < scene.Tears.Length; i++)
            {
                var tear = GriefRules.Tear(i, elapsed, frame.Crying);
                scene.Tears[i].transform.localPosition = new Vector3(
                    x + TearsX + (tear.X * DesignHeight),
                    TearsY + (tear.Y * DesignHeight),
                    -2f);
                scene.Tears[i].enabled = tear.Alpha > 0f;
            }

            var bubble = frame.BubbleScale > 0f;
            scene.BubbleRoot.gameObject.SetActive(bubble);
            scene.BubbleRoot.localScale = Vector3.one * frame.BubbleScale;

            var whole = frame.Heart == GriefHeart.Whole;
            scene.Heart.enabled = whole;
            scene.HeartLeft.enabled = scene.HeartRight.enabled = !whole;

            var tipY = HeartUp - (HeartTipDown * HeartScale) - (SplitDown * frame.HeartSplit);
            scene.LeftTip.localPosition = new Vector3(-SplitAside * frame.HeartSplit, tipY, -0.1f);
            scene.RightTip.localPosition = new Vector3(SplitAside * frame.HeartSplit, tipY, -0.1f);
            scene.LeftTip.localRotation = Quaternion.Euler(0f, 0f, SplitAngle * frame.HeartSplit);
            scene.RightTip.localRotation = Quaternion.Euler(0f, 0f, -SplitAngle * frame.HeartSplit);
            // À l'image où il se fêle, le cœur grossit d'un coup.
            scene.LeftTip.localScale = scene.RightTip.localScale = Vector3.one * (HeartScale * frame.HeartPop);
            return true;
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Amoureux : animation de chagrin arrêtée à {elapsed:0.00} s, plus d'essai dans cette séance de jeu : {exception}");
            return false;
        }
    }

    // Échelle des victimes dans les animations de meurtre du jeu (leur modèle de personnage est
    // le même que le nôtre) ; 0 si elle ne se lit pas.
    private static float GameVictimScale(HudManager hud, Transform? overlay)
    {
        try
        {
            var animations = hud.KillOverlay != null ? hud.KillOverlay.KillAnims : null;
            if (animations == null || animations.Length == 0 || animations[0] == null || animations[0].victimParts == null) return 0f;

            // L'animation est créée sous le bandeau de meurtre : son échelle compte aussi.
            var overlayScale = overlay != null ? Mathf.Abs(overlay.localScale.y) : 1f;
            return Mathf.Abs(animations[0].victimParts.transform.lossyScale.y) * overlayScale;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Amoureux : taille des victimes du jeu illisible, taille mesurée à la place : {exception.Message}");
            return 0f;
        }
    }

    // Le son n'est dans le mod qu'une fois choisi par l'utilisateur : sans lui, l'animation est muette.
    private static void PlaySound()
    {
        try
        {
            var assembly = typeof(GriefOverlay).Assembly;
            if (!assembly.GetManifestResourceNames().Contains(SoundResource))
            {
                ProjetMogusPlugin.Logger.LogInfo("Amoureux : animation de chagrin sans son (aucun son choisi dans cette version).");
                return;
            }

            if (!Constants.ShouldPlaySfx() || SoundManager.Instance == null) return;

            _sound ??= new LoadableAudioResourceAsset(SoundResource, assembly);
            SoundManager.Instance.PlaySound(_sound.LoadAsset(), false, SoundVolume, null);
            ProjetMogusPlugin.Logger.LogInfo("Amoureux : son du chagrin joué ici (le mourant seul l'entend).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : son du chagrin impossible à jouer, l'animation se joue sans : {exception}");
        }
    }

    private static string Describe(GriefStep step) => step switch
    {
        GriefStep.Enter => "éclair, la bande s'ouvre, le personnage apparaît",
        GriefStep.Cry => "il pleure, la bulle apparaît",
        GriefStep.Break => "le cœur se fêle puis se brise",
        GriefStep.Fall => "il tombe sur le ventre",
        _ => "la bande se referme",
    };

    private static LoadableAsset<Sprite> Image(string name) =>
        new LoadableResourceAsset($"ProjetMogus.Resources.{name}.png", typeof(GriefOverlay).Assembly);

    // Pointe du bas du cœur : chaque moitié tourne autour d'elle en se brisant.
    private static Transform Tip(Transform parent, string name)
    {
        var tip = new GameObject(name) { layer = parent.gameObject.layer };
        tip.transform.SetParent(parent, false);
        tip.transform.localScale = Vector3.one * HeartScale;
        return tip.transform;
    }

    private static SpriteRenderer Picture(Transform parent, string name, Sprite sprite, Vector3 position, float scale)
    {
        var holder = new GameObject(name) { layer = parent.gameObject.layer };
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = position;
        holder.transform.localScale = Vector3.one * scale;
        var renderer = holder.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        return renderer;
    }

    // Rectangle uni : un carré blanc d'une unité, étiré et teinté.
    private static SpriteRenderer Box(Transform parent, string name, Vector3 position, Vector2 size, Color color)
    {
        if (_white == null)
        {
            _white = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            // Sans cela, le jeu décharge l'image au changement de scène.
            _white.hideFlags = HideFlags.HideAndDontSave;
        }

        var renderer = Picture(parent, name, _white, position, 1f);
        renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
        renderer.color = color;
        return renderer;
    }
}
