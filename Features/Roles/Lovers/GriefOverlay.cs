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
/// l'utilisateur le 13 décembre 2026, aperçu validé le même jour : 3,0 s, chute sur le ventre).
/// Son personnage entre sur un bandeau rose, pleure, une bulle montre un cœur qui se fêle puis
/// se brise, il tombe à plat ventre, tout s'efface. Le déroulé est dans <see cref="GriefRules"/>.
/// </summary>
/// <remarks>
/// Le personnage est une copie du modèle de l'écran d'introduction du jeu
/// (<c>HudManager.IntroPrefab.PlayerPrefab</c>), habillé comme le joueur, comme pour le bandeau
/// du Pyromane. L'ensemble est posé à la place de l'animation de meurtre du jeu
/// (<c>HudManager.KillOverlay</c>), qui se dessine par-dessus le jeu et les réunions.
/// Les tailles et places ci-dessous viennent de l'aperçu (1 point de l'aperçu = 0,02 unité) ;
/// la taille du personnage est une estimation, à régler au premier essai en jeu.
/// </remarks>
public static class GriefOverlay
{
    // Hauteur estimée du modèle de personnage à l'échelle 1, et échelle pour qu'il fasse 2,7 de haut.
    private const float ModelHeight = 1.35f;
    private const float CharacterHeight = 2.7f;

    // Sol, place du personnage, distance d'où il entre, amplitude des sanglots.
    private const float GroundY = -1.76f;
    private const float CharacterX = -0.65f;
    private const float EnterDistance = 5.2f;
    private const float ShakeWidth = 0.044f;
    private const float SobDepth = 0.06f;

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

    // Bandeau penché comme dans l'aperçu, voile sombre derrière.
    private const float BandY = -0.2f;
    private const float BandHeight = 3.4f;
    private const float BandBorder = 0.25f;
    private const float BandAngle = 3.4f;
    private const float VeilAlpha = 0.6f;
    private const float FallbackDepth = -50f;

    private const float SoundVolume = 0.8f;
    private const string SoundResource = "ProjetMogus.Resources.Chagrin.wav";

    private static readonly Color BandColor = new Color32(107, 26, 78, 255);
    private static readonly Color BandEdgeColor = new Color32(74, 18, 56, 255);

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
        // Le partenaire vient d'être éjecté : on ne cache pas l'élimination.
        if (GriefRules.Waits(ExileController.Instance != null))
        {
            ProjetMogusPlugin.Logger.LogInfo("Amoureux : animation de chagrin en attente, une élimination est à l'écran.");
            var waited = 0f;
            while (GriefRules.Waits(ExileController.Instance != null) && waited < 20f)
            {
                yield return null;
                waited += Time.deltaTime;
            }
        }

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
        public SpriteRenderer Veil = null!;
        public SpriteRenderer BandEdge = null!;
        public SpriteRenderer Band = null!;
        public Transform Feet = null!;
        public SpriteRenderer[] Body = Array.Empty<SpriteRenderer>();
        public float[] BodyAlpha = Array.Empty<float>();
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
            scene.Veil = Box(root.transform, "Voile", new Vector3(0f, 0f, 0f), new Vector2(width, (2f * half) + 2f), Color.black);
            scene.BandEdge = Box(root.transform, "BandeauBord", new Vector3(0f, BandY, -0.1f), new Vector2(width * 1.2f, BandHeight + (2f * BandBorder)), BandEdgeColor);
            scene.Band = Box(root.transform, "Bandeau", new Vector3(0f, BandY, -0.2f), new Vector2(width * 1.2f, BandHeight), BandColor);
            scene.BandEdge.transform.localRotation = scene.Band.transform.localRotation = Quaternion.Euler(0f, 0f, BandAngle);

            // Le personnage tourne autour de ses pieds pour tomber.
            var feet = new GameObject("Pieds") { layer = root.layer };
            feet.transform.SetParent(root.transform, false);
            scene.Feet = feet.transform;

            var scale = CharacterHeight / ModelHeight;
            var icon = Object.Instantiate(hud.IntroPrefab.PlayerPrefab, feet.transform);
            icon.gameObject.name = "Personnage";
            icon.UpdateFromPlayerOutfit(player.DefaultOutfit, PlayerMaterial.MaskType.None, false, false, null, true);
            icon.ToggleName(false);
            icon.SetFlipX(false);
            icon.transform.localScale = Vector3.one * scale;
            icon.transform.localPosition = new Vector3(0f, CharacterHeight / 2f, 0f);
            scene.Body = icon.GetComponentsInChildren<SpriteRenderer>(true).ToArray();
            scene.BodyAlpha = scene.Body.Select(renderer => renderer != null ? renderer.color.a : 1f).ToArray();

            scene.Tears = new SpriteRenderer[GriefRules.TearCount];
            for (var i = 0; i < scene.Tears.Length; i++)
            {
                scene.Tears[i] = Picture(root.transform, $"Larme{i}", TearImage.LoadAsset(), new Vector3(0f, 0f, -2f), TearScale);
            }

            var bubble = new GameObject("Bulle") { layer = root.layer };
            bubble.transform.SetParent(root.transform, false);
            bubble.transform.localPosition = new Vector3(BubbleX, BubbleY, -2f);
            scene.BubbleRoot = bubble.transform;
            scene.Bubble = Picture(bubble.transform, "Fond", BubbleImage.LoadAsset(), Vector3.zero, 1f);
            scene.Heart = Picture(bubble.transform, "Coeur", HeartImage.LoadAsset(), new Vector3(0f, HeartUp, -0.1f), HeartScale);
            scene.LeftTip = Tip(bubble.transform, "PointeGauche");
            scene.RightTip = Tip(bubble.transform, "PointeDroite");
            scene.HeartLeft = Picture(scene.LeftTip, "MoitieGauche", HeartLeftImage.LoadAsset(), new Vector3(0f, HeartTipDown, 0f), 1f);
            scene.HeartRight = Picture(scene.RightTip, "MoitieDroite", HeartRightImage.LoadAsset(), new Vector3(0f, HeartTipDown, 0f), 1f);

            Apply(scene, 0f);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Amoureux : {player.PlayerName} meurt de chagrin après {partnerName} ; animation lancée ici seulement ({GriefRules.Seconds:0.0} s, chute sur le ventre). " +
                $"Posée à la profondeur {depth:0.0} ({(overlay != null ? "celle de l'animation de meurtre du jeu" : "valeur de secours")}), " +
                $"écran de {2f * half * aspect:0.0} x {2f * half:0.0}, personnage à l'échelle {scale:0.00} ({scene.Body.Length} image(s)), " +
                (MeetingHud.Instance != null ? "pendant une réunion." : "pendant la manche."));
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

    // Met chaque élément à sa place pour ce moment. Faux si l'affichage a échoué.
    private static bool Apply(Scene scene, float elapsed)
    {
        try
        {
            var frame = GriefRules.At(elapsed);
            var alpha = frame.Alpha;

            scene.Veil.color = new Color(0f, 0f, 0f, VeilAlpha * frame.Enter * alpha);
            scene.Band.color = WithAlpha(BandColor, frame.Enter * alpha);
            scene.BandEdge.color = WithAlpha(BandEdgeColor, frame.Enter * alpha);

            var x = CharacterX - ((1f - frame.Enter) * EnterDistance) + (frame.Shake * ShakeWidth);
            scene.Feet.localPosition = new Vector3(x, GroundY - (frame.Sob * SobDepth), -1f);
            // Le personnage regarde à droite : tomber sur le ventre, c'est basculer vers la droite.
            scene.Feet.localRotation = Quaternion.Euler(0f, 0f, -frame.FallAngle);
            for (var i = 0; i < scene.Body.Length; i++)
            {
                var renderer = scene.Body[i];
                if (renderer == null) continue;

                var color = renderer.color;
                color.a = scene.BodyAlpha[i] * alpha;
                renderer.color = color;
            }

            for (var i = 0; i < scene.Tears.Length; i++)
            {
                var tear = GriefRules.Tear(i, elapsed, frame.Crying);
                scene.Tears[i].transform.localPosition = new Vector3(
                    x + TearsX + (tear.X * CharacterHeight),
                    GroundY + TearsY + (tear.Y * CharacterHeight),
                    -2f);
                scene.Tears[i].color = new Color(1f, 1f, 1f, tear.Alpha * alpha);
            }

            var bubbleAlpha = frame.BubbleAlpha * alpha;
            scene.BubbleRoot.localScale = Vector3.one * frame.BubbleScale;
            scene.Bubble.color = new Color(1f, 1f, 1f, bubbleAlpha);

            var whole = frame.Heart == GriefHeart.Whole;
            scene.Heart.color = new Color(1f, 1f, 1f, whole ? bubbleAlpha : 0f);
            scene.HeartLeft.color = scene.HeartRight.color = new Color(1f, 1f, 1f, whole ? 0f : bubbleAlpha);

            var tipY = HeartUp - (HeartTipDown * HeartScale) - (SplitDown * frame.HeartSplit);
            scene.LeftTip.localPosition = new Vector3(-SplitAside * frame.HeartSplit, tipY, -0.1f);
            scene.RightTip.localPosition = new Vector3(SplitAside * frame.HeartSplit, tipY, -0.1f);
            scene.LeftTip.localRotation = Quaternion.Euler(0f, 0f, SplitAngle * frame.HeartSplit);
            scene.RightTip.localRotation = Quaternion.Euler(0f, 0f, -SplitAngle * frame.HeartSplit);
            return true;
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Amoureux : animation de chagrin arrêtée à {elapsed:0.00} s, plus d'essai dans cette séance de jeu : {exception}");
            return false;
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
        GriefStep.Enter => "le personnage entre",
        GriefStep.Cry => "il pleure, la bulle apparaît",
        GriefStep.Break => "le cœur se fêle puis se brise",
        GriefStep.Fall => "il tombe sur le ventre",
        _ => "fondu",
    };

    private static LoadableAsset<Sprite> Image(string name) =>
        new LoadableResourceAsset($"ProjetMogus.Resources.{name}.png", typeof(GriefOverlay).Assembly);

    private static Color WithAlpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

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
