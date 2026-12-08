using MiraAPI.GameOptions;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Bait;
using ProjetMogus.Features.Roles.Bloody;
using ProjetMogus.Features.Roles.Chameleon;
using ProjetMogus.Features.Roles.Lovers;
using ProjetMogus.Features.Roles.TieBreaker;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Icône de chaque rôle et de chaque modificateur, à gauche de son nom dans les réglages du mod
/// (demande de l'utilisateur, planche validée le 8 décembre 2026 : docs/propositions/icones-roles.png).
/// </summary>
/// <remarks>
/// Pour un rôle, c'est MiraAPI qui l'affiche (<c>CustomRoleConfiguration.Icon</c>), aussi dans le
/// résumé des réglages du salon et dans le guide des rôles. Les images « Icone… » sont fabriquées par
/// docs/propositions/icones-roles.ps1 ; les autres sont celles des boutons.
/// </remarks>
public static class MenuIcons
{
    public static readonly LoadableAsset<Sprite> Sheriff = Load("IconeEtoile");
    public static readonly LoadableAsset<Sprite> Deputy = Load("Menottes");
    public static readonly LoadableAsset<Sprite> Mayor = Load("IconeUrne");
    public static readonly LoadableAsset<Sprite> Engineer = Load("Reparer");
    public static readonly LoadableAsset<Sprite> Medic = Load("Bouclier");
    public static readonly LoadableAsset<Sprite> Medium = Load("Interroger");
    public static readonly LoadableAsset<Sprite> Detective = Load("IconeLoupe");
    public static readonly LoadableAsset<Sprite> Tracker = Load("Traquer");
    public static readonly LoadableAsset<Sprite> Trapper = Load("IconePiege");
    // Image deux fois plus petite que les autres (56 pixels) : même taille à l'écran.
    public static readonly LoadableAsset<Sprite> Swapper = Load("Echanger", 50f);
    public static readonly LoadableAsset<Sprite> Lighter = Load("IconeLampe");
    public static readonly LoadableAsset<Sprite> PortalMaker = Load("Portail");
    public static readonly LoadableAsset<Sprite> NiceGuesser = Load("IconeDevinGentil");

    public static readonly LoadableAsset<Sprite> Jester = Load("IconeBonnet");
    public static readonly LoadableAsset<Sprite> Arsonist = Load("Allumer");
    public static readonly LoadableAsset<Sprite> Vulture = Load("Manger");
    public static readonly LoadableAsset<Sprite> Thief = Load("IconeVoler");

    public static readonly LoadableAsset<Sprite> Ninja = Load("Ninja");
    public static readonly LoadableAsset<Sprite> BountyHunter = Load("IconeAvis");
    public static readonly LoadableAsset<Sprite> EvilGuesser = Load("IconeDevinMal");
    public static readonly LoadableAsset<Sprite> Morphling = Load("Morph");
    public static readonly LoadableAsset<Sprite> Trickster = Load("Boite");
    public static readonly LoadableAsset<Sprite> Undertaker = Load("IconeCercueil");
    public static readonly LoadableAsset<Sprite> Bomber = Load("Bombe");

    private static readonly LoadableAsset<Sprite> BaitIcon = Load("IconeHamecon");
    private static readonly LoadableAsset<Sprite> BloodyIcon = Load("IconeGoutte");
    private static readonly LoadableAsset<Sprite> ChameleonIcon = Load("IconeFondu");
    private static readonly LoadableAsset<Sprite> TieBreakerIcon = Load("IconeBalance");
    private static readonly LoadableAsset<Sprite> LoversIcon = Load("IconeCoeur");

    /// <summary>Icône d'un modificateur d'après son groupe de réglages, ou nul s'il n'en a pas.</summary>
    public static LoadableAsset<Sprite>? OfModifier(AbstractOptionGroup group) => group switch
    {
        BaitOptions => BaitIcon,
        BloodyOptions => BloodyIcon,
        ChameleonOptions => ChameleonIcon,
        TieBreakerOptions => TieBreakerIcon,
        LoversOptions => LoversIcon,
        _ => null,
    };

    private static LoadableAsset<Sprite> Load(string image, float pixelsPerUnit = 100f) =>
        new LoadableResourceAsset($"ProjetMogus.Resources.{image}.png", typeof(MenuIcons).Assembly, pixelsPerUnit);
}
