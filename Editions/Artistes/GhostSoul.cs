using System;
using System.Collections.Generic;
using PowerTools;
using ProjetMogus.Features.Roles.Medium;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Editions.Artistes;

/// <summary>
/// Âme du Médium de la version artistes : le fantôme du jeu, animé comme celui d'un joueur mort
/// (choix de l'utilisateur, 20 décembre 2026). Rien n'est embarqué : c'est une copie, faite
/// pendant la partie, du corps du modèle de joueur du jeu, à qui on fait jouer l'animation des
/// fantômes.
/// </summary>
/// <remarks>
/// Le fantôme est pâle et le même pour toutes les âmes : à la couleur de la victime, il dirait
/// au Médium qui est mort là avant qu'il n'interroge l'âme, ce que l'âme de la version IA ne dit
/// pas. Taille, opacité et envol restent ceux de l'appelant (<c>MediumState</c>) : le fantôme est
/// posé dans l'objet de l'âme, haut comme le corps de l'âme d'origine et à sa place.
/// Si la copie animée échoue, le fantôme est montré en image fixe ; si elle manque aussi, l'âme
/// n'a pas d'image, une ligne d'erreur le dit, et le bouton « Interroger » s'allume quand même
/// à sa portée.
/// </remarks>
internal static class GhostSoul
{
    // Teintes de l'âme d'origine : corps bleu très pâle, ombre bleu gris, visière presque blanche.
    private static readonly Color BodyColor = new(0.91f, 0.93f, 1f);
    private static readonly Color ShadeColor = new(0.66f, 0.71f, 0.91f);
    private static readonly Color VisorColor = new(0.85f, 0.93f, 1f);

    private static bool _logged;
    private static bool _animatedFailed;
    private static int _ship;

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
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médium : image fixe du fantôme du jeu non posée : {exception}");
        }

        if (_logged) return;

        _logged = true;
        ProjetMogusPlugin.Logger.LogError(
            "Médium : aucun fantôme du jeu disponible, les âmes n'ont pas d'image dans cette partie ; le bouton « Interroger » s'allume quand même à leur portée.");
    }

    // Le corps du modèle de joueur porte l'animateur et l'image : on le copie seul, sans rien de ce
    // qui fait un joueur, et on lui fait jouer l'animation des fantômes.
    private static bool AddAnimated(GameObject soul, float alpha)
    {
        var model = Model();
        var physics = model != null ? model.MyPhysics : null;
        var animations = physics != null ? physics.Animations : null;
        if (animations == null) return false;

        var group = animations.group;
        if (group == null && animations.animationGroups != null && animations.animationGroups.Count > 0) group = animations.animationGroups[0];
        var animator = group != null ? group.SpriteAnimator : null;
        var clip = group != null ? group.GhostIdleAnim : null;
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

        var still = StillSprite(model!);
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
                $"Médium : âme montrée par le fantôme animé du jeu (copie du corps « {source.name} » du modèle de joueur, animation « {clip.name} »), " +
                $"pâle et le même pour toutes les âmes ; image de référence de {size.x:0.00} x {size.y:0.00}, échelle {holder.transform.localScale.y:0.00} dans l'âme" +
                (removed.Count > 0 ? $" ; retiré de la copie : {string.Join(", ", removed)}." : "."));
        }

        return true;
    }

    // Secours : le fantôme en image fixe, avec la matière du corps des joueurs (c'est elle qui colore).
    private static bool AddStill(GameObject soul, float alpha)
    {
        var model = Model();
        var still = model != null ? StillSprite(model) : null;
        var body = model != null && model.cosmetics != null ? Body(model.cosmetics) : null;
        if (still == null) return false;

        var holder = new GameObject("Fantome") { layer = soul.layer };
        holder.transform.SetParent(soul.transform, false);
        var renderer = holder.AddComponent<SpriteRenderer>();
        renderer.sprite = still;
        if (body != null && body.BodySprite != null && body.BodySprite.sharedMaterial != null)
        {
            renderer.sharedMaterial = body.BodySprite.sharedMaterial;
        }

        Dress(renderer, alpha);
        Place(holder.transform, still);

        if (!_logged)
        {
            _logged = true;
            ProjetMogusPlugin.Logger.LogInfo($"Médium : âme montrée par le fantôme du jeu en image fixe (« {still.name} »), pâle et le même pour toutes les âmes.");
        }

        return true;
    }

    // Le modèle de joueur du jeu ; à défaut, le joueur local.
    private static PlayerControl? Model()
    {
        var client = AmongUsClient.Instance;
        var prefab = client != null ? client.PlayerPrefab : null;
        return prefab != null ? prefab : PlayerControl.LocalPlayer;
    }

    private static PlayerBodySprite? Body(CosmeticsLayer cosmetics) =>
        cosmetics.normalBodySprite ?? cosmetics.currentBodySprite;

    private static Sprite? StillSprite(PlayerControl model)
    {
        var body = model.cosmetics != null ? Body(model.cosmetics) : null;
        return body != null ? body.GhostSprite : null;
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
    // milieu était SoulBodyBelowCenter sous le centre : le fantôme prend cette hauteur et cette place.
    private static void Place(Transform holder, Sprite? reference)
    {
        var bounds = reference != null ? reference.bounds : new Bounds(Vector3.zero, Vector3.one);
        var scale = bounds.size.y > 0f ? MediumRules.SoulDrawnHeight / bounds.size.y : 1f;
        holder.localScale = new Vector3(scale, scale, 1f);
        // L'image est retournée (Dress) : son centre est de l'autre côté de son point d'attache.
        holder.localPosition = new Vector3(bounds.center.x * scale, -MediumRules.SoulBodyBelowCenter - (bounds.center.y * scale), 0f);
    }
}
