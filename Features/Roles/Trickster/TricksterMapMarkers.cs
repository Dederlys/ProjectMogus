using System;
using HarmonyLib;
using ProjetMogus.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Trickster;

/// <summary>
/// Les boîtes du Farceur sur sa propre carte (demande de l'utilisateur du 9 décembre 2026) :
/// une petite image de la boîte à chaque endroit de pose (<see cref="Visuals.BoxOnPlayerMap"/>),
/// refaite à chaque ouverture de la carte. Rien n'est envoyé par le réseau : chaque joueur connaît déjà les boîtes, seul le
/// Farceur les voit sur sa carte (<see cref="TricksterRules.ShowsBoxesOnMap"/>).
/// </summary>
[HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Show))]
public static class TricksterMapMarkers
{
    // Même hauteur que les symboles d'évent (VentMapMarkers), par rapport au repère « vous êtes
    // ici ». Choisie sans voir l'écran : à ajuster après essai.
    private const float SizeComparedToHerePoint = 0.98f;
    private const float FallbackSize = 0.2f;
    // Devant les symboles d'évent (-0,9), derrière le repère du joueur (-1).
    private const float Depth = -0.95f;

    private static GameObject? _container;
    private static string _lastJournal = string.Empty;

    public static void Postfix(MapBehaviour __instance, MapOptions opts)
    {
        try
        {
            // Refait à chaque ouverture : une boîte a pu être posée, le rôle a pu changer.
            if (_container != null) Object.Destroy(_container);
            _container = null;

            var ship = ShipStatus.Instance;
            var local = PlayerControl.LocalPlayer;
            if (ship == null || local == null || local.Data == null || !__instance.IsOpen) return;
            if (!TricksterRules.ShowsBoxesOnMap(TricksterRole.Is(local.Data), TricksterState.Placed)) return;

            // La table d'administration et les autres cartes spéciales gardent leur affichage.
            var mode = opts != null ? opts.Mode : MapOptions.Modes.Normal;
            if (mode != MapOptions.Modes.Normal && mode != MapOptions.Modes.Sabotage) return;

            var here = __instance.HerePoint;
            var sprite = Visuals.BoxOnPlayerMap.LoadAsset();
            if (here == null || sprite == null) return;

            var height = here.sprite != null
                ? here.sprite.bounds.size.y * here.transform.localScale.y * SizeComparedToHerePoint
                : FallbackSize;
            var scale = height / sprite.bounds.size.y;

            _container = new GameObject("ProjetMogusBoitesCarte") { layer = here.gameObject.layer };
            _container.transform.SetParent(here.transform.parent, false);

            // Même conversion que le jeu pour le repère « vous êtes ici » (MapBehaviour.FixedUpdate).
            var mirror = Mathf.Sign(ship.transform.localScale.x);
            var count = TricksterState.Placed;
            for (var index = 0; index < count; index++)
            {
                var position = TricksterState.BoxPosition(index) / ship.MapScale;
                var marker = new GameObject("Boite " + (index + 1)) { layer = here.gameObject.layer };
                marker.transform.SetParent(_container.transform, false);
                marker.transform.localPosition = new Vector3(position.x * mirror, position.y, Depth);
                marker.transform.localScale = new Vector3(scale, scale, 1f);
                marker.AddComponent<SpriteRenderer>().sprite = sprite;
            }

            Journal($"Farceur : {count} boîte(s) montrée(s) sur sa carte (carte en mode {mode}, hauteur {height:0.00}).");
        }
        catch (Exception exception)
        {
            Journal($"Farceur : boîtes non montrées sur la carte : {exception}", error: true);
        }
    }

    /// <summary>N'écrit que si quelque chose a changé depuis la dernière ouverture de la carte.</summary>
    private static void Journal(string text, bool error = false)
    {
        if (text == _lastJournal) return;
        _lastJournal = text;
        if (error) ProjetMogusPlugin.Logger.LogError(text);
        else ProjetMogusPlugin.Logger.LogInfo(text);
    }
}
