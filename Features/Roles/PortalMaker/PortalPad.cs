using System;
using System.Collections;
using HarmonyLib;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Maps.Layout;
using ProjetMogus.Ui;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Roles.PortalMaker;

/// <summary>
/// Socle des portails : le scanner de l'infirmerie de Polus passé au violet, à sa taille d'origine,
/// le même sur toutes les cartes (choix de l'utilisateur, 7 décembre 2026 ; celui de The Skeld est
/// trop gros). L'image n'est pas dans le mod : elle est prise dans le jeu au menu principal, en
/// chargeant le modèle de Polus le temps d'en faire une copie (demande de l'utilisateur, 8 décembre
/// 2026 : ne pas distribuer de fichier du jeu).
/// </summary>
[HarmonyPatch]
public static class PortalPad
{
    /// <summary>Objet du scanner de Polus, relevé au journal du 7 décembre 2026.</summary>
    private const string PadObjectName = "panel_medplatform";

    private const float ClientTimeoutSeconds = 10f;

    // Gardée jusqu'à la fermeture du jeu : c'est une copie, elle ne dépend d'aucune carte.
    private static Sprite? _image;
    private static bool _running;

    /// <summary>
    /// L'image des portails ; tant que celle du jeu n'est pas prête, le dessin du bouton
    /// « Portail » du mod : mieux qu'un portail invisible si le jeu ne donne rien.
    /// </summary>
    public static Sprite? Image => _image != null ? _image : Visuals.Portal.LoadAsset();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    public static void AfterMainMenuStart() => Prepare();

    // Seconde chance si le menu n'a rien donné.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart() => Prepare();

    private static void Prepare()
    {
        if (_image != null || _running) return;

        _running = true;
        Coroutines.Start(CoPrepare());
    }

    private static IEnumerator CoPrepare()
    {
        // La liste des cartes est portée par AmongUsClient, qui peut arriver un peu après le menu.
        var started = Time.realtimeSinceStartup;
        while (AmongUsClient.Instance == null && Time.realtimeSinceStartup - started < ClientTimeoutSeconds) yield return null;

        yield return PolusAssets.CoLoad();

        try
        {
            Take(PolusAssets.Prefab);

            // En partie, la console de signes vitaux de The Skeld peut se servir du même modèle : on le garde.
            if (ShipStatus.Instance == null) PolusAssets.Release();
        }
        finally
        {
            // Même après une erreur : la partie suivante refera un essai.
            _running = false;
        }
    }

    private static void Take(GameObject? polus)
    {
        try
        {
            var source = polus != null ? FindPad(polus) : null;
            if (source == null)
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Portails : {(polus == null ? "modèle de Polus indisponible" : "scanner introuvable dans le modèle de Polus")} ; dessin de secours du mod.");
                return;
            }

            _image = ScannerSkin.Recolor(source, PortalRules.PadLastGreenHue, out var changed);
            if (_image == null)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Portails : image « {source.name} » de Polus illisible ; dessin de secours du mod.");
                return;
            }

            var size = _image.rect.size;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Portails : socle pris dans le jeu, image « {source.name} » de Polus ({size.x:0} x {size.y:0} points, " +
                $"{source.pixelsPerUnit:0} par unité), {changed} points passés au violet.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Portails : socle de Polus non repris, dessin de secours du mod : {exception}");
        }
    }

    private static Sprite? FindPad(GameObject polus)
    {
        var ship = polus.GetComponent<ShipStatus>();
        var scanner = ship != null ? ship.MedScanner : null;
        var own = scanner != null ? scanner.GetComponent<SpriteRenderer>() : null;
        if (own != null && own.sprite != null) return own.sprite;

        foreach (var renderer in polus.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.name == PadObjectName && renderer.sprite != null) return renderer.sprite;
        }

        return null;
    }
}
