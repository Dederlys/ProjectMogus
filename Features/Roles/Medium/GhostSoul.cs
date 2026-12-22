using System;
using System.Collections.Generic;
using PowerTools;
using ProjetMogus.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Medium;

/// <summary>
/// Âme du Médium : le fantôme du jeu, animé comme celui d'un joueur mort. Rien n'est embarqué :
/// c'est une copie, faite pendant la partie, du corps d'un joueur, à qui on fait jouer
/// l'animation des fantômes. La même dans les deux versions du mod (choix de l'utilisateur,
/// 22 décembre 2026, après l'avoir vue en jeu : « une image animée semble beaucoup plus vivante
/// qu'une image fixe »), à la taille qu'avait l'âme d'origine.
/// </summary>
/// <remarks>
/// Le fantôme est pâle et le même pour toutes les âmes : à la couleur de la victime, il dirait
/// au Médium qui est mort là avant qu'il n'interroge l'âme. Taille, opacité et envol restent ceux
/// de l'appelant (<c>MediumState</c>) : le fantôme est posé dans l'objet de l'âme, son corps haut
/// comme celui de l'âme d'origine et à sa place.
/// Le corps est pris au joueur local, dont le jeu a tout préparé ; à défaut, au modèle de joueur
/// du jeu. Le modèle seul ne suffit pas : le jeu ne remplit plusieurs de ses liens (physique,
/// forme du corps en cours) qu'à l'éveil d'un joueur, et le 22 décembre 2026 l'âme ne se voyait
/// pas du tout pour cette raison.
/// Si la copie animée échoue, le fantôme est montré en image fixe ; à défaut, avec l'image de
/// secours de la version compilée (<see cref="Visuals.AddSpareSoul"/>). Si tout manque, l'âme n'a
/// pas d'image, une ligne d'erreur dit ce qui manquait, et le bouton « Interroger » s'allume
/// quand même à sa portée.
/// </remarks>
internal static class GhostSoul
{
    // Teintes de l'âme d'origine : corps bleu très pâle, ombre bleu gris, visière presque blanche.
    private static readonly Color BodyColor = new(0.91f, 0.93f, 1f);
    private static readonly Color ShadeColor = new(0.66f, 0.71f, 0.91f);
    private static readonly Color VisorColor = new(0.85f, 0.93f, 1f);

    // Part de la hauteur de l'image du fantôme que prend son corps : le reste est l'ombre dessinée
    // sous lui. Mesuré sur une capture de l'utilisateur du 22 décembre 2026 (corps de 62 points
    // dans une image de 72) : sans cela, l'âme était plus petite d'un sixième que celle d'origine.
    private const float GhostBodyShare = 0.86f;

    private static bool _logged;
    private static bool _animatedFailed;
    private static int _ship;

    // Ce qui manquait à chaque source essayée, pour le journal.
    private static readonly List<string> Missing = new();

    /// <summary>Pose le fantôme dans l'objet de l'âme, à cette opacité.</summary>
    public static void Add(GameObject soul, float alpha)
    {
        // Nouvelle carte : une copie manquée dans la partie d'avant est retentée, et redite au journal.
        var ship = ShipStatus.Instance != null ? ShipStatus.Instance.GetInstanceID() : 0;
        if (ship != _ship)
        {
            _ship = ship;
            _logged = false;
            _animatedFailed = false;
        }

        Missing.Clear();
        if (!_animatedFailed)
        {
            try
            {
                if (AddAnimated(soul, alpha)) return;
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Médium : fantôme animé du jeu non copié, image fixe à la place pour cette partie : {exception}");
            }

            _animatedFailed = true;
        }

        try
        {
            if (AddStill(soul, alpha)) return;

            var spare = Visuals.AddSpareSoul(soul, alpha);
            if (spare != null)
            {
                if (!_logged)
                {
                    _logged = true;
                    ProjetMogusPlugin.Logger.LogWarning(
                        $"Médium : fantôme du jeu indisponible, âme montrée par l'image de secours ({spare}). " +
                        $"Ce qui manquait : {(Missing.Count > 0 ? string.Join(" ; ", Missing) : "rien de noté")}.");
                }

                return;
            }

            Missing.Add("pas d'image de secours");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médium : image fixe du fantôme du jeu non posée : {exception}");
        }

        if (_logged) return;

        _logged = true;
        ProjetMogusPlugin.Logger.LogError(
            "Médium : aucun fantôme du jeu disponible, les âmes n'ont pas d'image dans cette partie ; le bouton « Interroger » s'allume quand même à leur portée. " +
            $"Ce qui manquait : {(Missing.Count > 0 ? string.Join(" ; ", Missing) : "rien de noté")}.");
    }

    // Le corps d'un joueur porte l'animateur et l'image : on le copie seul, sans rien de ce qui
    // fait un joueur, et on lui fait jouer l'animation des fantômes.
    private static bool AddAnimated(GameObject soul, float alpha)
    {
        foreach (var (name, model) in Models())
        {
            if (AddAnimatedFrom(soul, alpha, name, model)) return true;
        }

        if (Missing.Count > 0 && !_logged)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Médium : fantôme animé du jeu non copié, image fixe à la place pour cette partie. Ce qui manquait : {string.Join(" ; ", Missing)}.");
        }

        return false;
    }

    private static bool AddAnimatedFrom(GameObject soul, float alpha, string name, PlayerControl model)
    {
        var group = Group(model, name);
        var animator = group != null ? group.SpriteAnimator : null;
        var clip = group != null ? group.GhostIdleAnim : null;
        if (group != null && animator == null) Missing.Add($"{name} : pas d'animateur dans la forme du corps");
        if (group != null && clip == null) Missing.Add($"{name} : pas d'animation de fantôme dans la forme du corps");
        if (animator == null || clip == null) return false;

        // Garde-fou : si l'animateur était sur le joueur lui-même, la copie serait un joueur entier.
        var source = animator.gameObject;
        if (source.GetComponentInChildren<PlayerControl>(true) != null || source.GetComponentInChildren<PlayerPhysics>(true) != null)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Médium : l'animateur du corps (« {source.name} ») porte le joueur entier, il n'est pas copié ; image fixe à la place.");
            return false;
        }

        // Copié sous un objet éteint : rien de la copie ne s'éveille avant qu'elle soit nettoyée.
        var holder = new GameObject("Fantome") { layer = soul.layer };
        holder.SetActive(false);
        holder.transform.SetParent(soul.transform, false);
        var copy = Object.Instantiate(source, holder.transform, false);
        copy.name = "Corps";
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = Vector3.one;

        var removed = Strip(copy);
        var renderer = copy.GetComponent<SpriteRenderer>();
        var player = copy.GetComponent<SpriteAnim>();
        if (renderer == null || player == null)
        {
            Object.Destroy(holder);
            ProjetMogusPlugin.Logger.LogWarning($"Médium : la copie du corps (« {source.name} ») n'a pas d'image ou pas d'animateur ; image fixe à la place.");
            return false;
        }

        foreach (var part in copy.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = soul.layer;
        foreach (var other in copy.GetComponentsInChildren<SpriteRenderer>(true))
        {
            // Seule l'image du corps est montrée ; les autres (mains, pièces d'autres formes) restent éteintes.
            if (other.GetInstanceID() != renderer.GetInstanceID()) other.enabled = false;
        }

        var still = StillSprite(model, name);
        Dress(renderer, alpha);
        Place(holder.transform, still != null ? still : renderer.sprite);

        copy.SetActive(true);
        holder.SetActive(true);
        player.Play(clip, 1f);

        if (!_logged)
        {
            _logged = true;
            var size = still != null ? still.bounds.size : Vector3.zero;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Médium : âme montrée par le fantôme animé du jeu (copie du corps « {source.name} », pris au {name}, animation « {clip.name} »), " +
                $"pâle et le même pour toutes les âmes ; image de référence de {size.x:0.00} x {size.y:0.00} dont le corps prend {GhostBodyShare:0.00} de la hauteur, " +
                $"échelle {holder.transform.localScale.y:0.00} dans l'âme pour un corps haut comme celui de l'âme d'origine ({MediumRules.SoulDrawnHeight:0.00})" +
                (removed.Count > 0 ? $" ; retiré de la copie : {string.Join(", ", removed)}." : "."));
        }

        return true;
    }

    // Secours : le fantôme en image fixe, avec la matière du corps des joueurs (c'est elle qui colore).
    private static bool AddStill(GameObject soul, float alpha)
    {
        foreach (var (name, model) in Models())
        {
            var still = StillSprite(model, name);
            if (still == null) continue;

            var body = Body(model, name);
            var renderer = body != null ? body.BodySprite : null;
            var material = renderer != null ? renderer.sharedMaterial : null;

            var holder = new GameObject("Fantome") { layer = soul.layer };
            holder.transform.SetParent(soul.transform, false);
            var image = holder.AddComponent<SpriteRenderer>();
            image.sprite = still;
            if (material != null) image.sharedMaterial = material;

            Dress(image, alpha);
            Place(holder.transform, still);

            if (!_logged)
            {
                _logged = true;
                ProjetMogusPlugin.Logger.LogInfo($"Médium : âme montrée par le fantôme du jeu en image fixe (fantôme « {still.name} » du {name}), pâle et le même pour toutes les âmes.");
            }

            return true;
        }

        return false;
    }

    // Le joueur local d'abord : le jeu a rempli tous ses liens. Le modèle de joueur ensuite.
    private static IEnumerable<(string Name, PlayerControl Model)> Models()
    {
        var local = PlayerControl.LocalPlayer;
        if (local != null) yield return ("joueur local", local);

        var client = AmongUsClient.Instance;
        var prefab = client != null ? client.PlayerPrefab : null;
        if (prefab != null) yield return ("modèle de joueur", prefab);
    }

    // Forme du corps en cours ; sur un joueur que le jeu n'a pas éveillé, la forme ordinaire de sa liste.
    private static PlayerAnimationGroup? Group(PlayerControl model, string name)
    {
        var physics = model.MyPhysics;
        if (physics == null) physics = model.GetComponent<PlayerPhysics>();
        var animations = physics != null ? physics.Animations : null;
        if (animations == null) animations = model.GetComponentInChildren<PlayerAnimations>(true);
        if (animations == null)
        {
            Missing.Add($"{name} : pas d'animations du corps");
            return null;
        }

        if (animations.group != null) return animations.group;

        var groups = animations.animationGroups;
        PlayerAnimationGroup? first = null;
        for (var i = 0; groups != null && i < groups.Count; i++)
        {
            var group = groups[i];
            if (group == null) continue;
            if (group.BodyType == PlayerBodyTypes.Normal) return group;

            first ??= group;
        }

        if (first == null) Missing.Add($"{name} : aucune forme de corps dans ses animations");
        return first;
    }

    // Pièces du corps en cours ; sur un joueur que le jeu n'a pas éveillé, celles de la forme ordinaire.
    private static PlayerBodySprite? Body(PlayerControl model, string name)
    {
        var cosmetics = model.cosmetics;
        if (cosmetics == null) cosmetics = model.GetComponentInChildren<CosmeticsLayer>(true);
        if (cosmetics == null)
        {
            Missing.Add($"{name} : pas d'habillage");
            return null;
        }

        if (cosmetics.normalBodySprite != null) return cosmetics.normalBodySprite;
        if (cosmetics.currentBodySprite != null) return cosmetics.currentBodySprite;

        var bodies = cosmetics.bodySprites;
        PlayerBodySprite? first = null;
        for (var i = 0; bodies != null && i < bodies.Count; i++)
        {
            var body = bodies[i];
            if (body == null) continue;
            if (body.Type == PlayerBodyTypes.Normal) return body;

            first ??= body;
        }

        if (first == null) Missing.Add($"{name} : aucune forme de corps dans son habillage");
        return first;
    }

    private static Sprite? StillSprite(PlayerControl model, string name)
    {
        var body = Body(model, name);
        var still = body != null ? body.GhostSprite : null;
        if (body != null && still == null) Missing.Add($"{name} : pas d'image de fantôme dans la forme du corps");
        return still;
    }

    // Tout ce qui agit dans la copie est retiré, sauf l'animateur : elle ne fait que jouer son animation.
    private static List<string> Strip(GameObject copy)
    {
        var removed = new List<string>();
        foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (script == null || script.TryCast<SpriteAnim>() != null) continue;

            removed.Add(script.GetIl2CppType().Name);
            Object.DestroyImmediate(script);
        }

        foreach (var collider in copy.GetComponentsInChildren<Collider2D>(true))
        {
            removed.Add(collider.GetIl2CppType().Name);
            Object.DestroyImmediate(collider);
        }

        return removed;
    }

    // Pâle, tourné vers la gauche comme l'âme d'origine, visible hors de tout masque.
    private static void Dress(SpriteRenderer renderer, float alpha)
    {
        renderer.enabled = true;
        renderer.flipX = true;
        renderer.maskInteraction = SpriteMaskInteraction.None;
        renderer.color = new Color(1f, 1f, 1f, alpha);

        var material = renderer.material;
        material.SetColor(PlayerMaterial.BodyColor, BodyColor);
        material.SetColor(PlayerMaterial.BackColor, ShadeColor);
        material.SetColor(PlayerMaterial.VisorColor, VisorColor);
    }

    // Dans l'objet de l'âme, l'image d'origine avait un corps haut de SoulDrawnHeight, dont le
    // milieu était SoulBodyBelowCenter sous le centre : le corps du fantôme prend cette hauteur et
    // cette place. Son ombre, au bas de l'image, dépasse dessous comme l'auréole dépassait dessus.
    private static void Place(Transform holder, Sprite? reference)
    {
        var bounds = reference != null ? reference.bounds : new Bounds(Vector3.zero, Vector3.one);
        var body = bounds.size.y * GhostBodyShare;
        var scale = body > 0f ? MediumRules.SoulDrawnHeight / body : 1f;
        holder.localScale = new Vector3(scale, scale, 1f);
        // Milieu du corps : au-dessus du milieu de l'image, de la moitié de la place de l'ombre.
        var bodyCenter = bounds.center.y + (bounds.size.y * (1f - GhostBodyShare) / 2f);
        // L'image est retournée (Dress) : son centre est de l'autre côté de son point d'attache.
        holder.localPosition = new Vector3(bounds.center.x * scale, -MediumRules.SoulBodyBelowCenter - (bodyCenter * scale), 0f);
    }
}
