using MiraAPI.GameOptions;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Bait;
using ProjetMogus.Features.Roles.Bloody;
using ProjetMogus.Features.Roles.Chameleon;
using ProjetMogus.Features.Roles.Lovers;
using ProjetMogus.Features.Roles.TieBreaker;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Icône de chaque rôle et de chaque modificateur, à gauche de son nom dans les réglages du mod
/// (demande de l'utilisateur, planche validée le 8 décembre 2026 : docs/propositions/icones-roles.png).
/// </summary>
/// <remarks>
/// Pour un rôle, c'est MiraAPI qui l'affiche (<c>CustomRoleConfiguration.Icon</c>), aussi dans le
/// résumé des réglages du salon et dans le guide des rôles. Les images viennent de
/// <see cref="Visuals"/> : une icône faite pour le menu, ou l'image d'un bouton du rôle.
/// </remarks>
public static class MenuIcons
{
    public static LoadableAsset<Sprite> Sheriff => Visuals.IconStar;
    public static LoadableAsset<Sprite> Deputy => Visuals.Cuffs;
    public static LoadableAsset<Sprite> Mayor => Visuals.IconBallotBox;
    public static LoadableAsset<Sprite> Engineer => Visuals.Repair;
    public static LoadableAsset<Sprite> Medic => Visuals.IconMedic;
    public static LoadableAsset<Sprite> Medium => Visuals.IconMedium;
    public static LoadableAsset<Sprite> Detective => Visuals.IconMagnifier;
    public static LoadableAsset<Sprite> Tracker => Visuals.Track;
    public static LoadableAsset<Sprite> Trapper => Visuals.IconTrapper;
    public static LoadableAsset<Sprite> Swapper => Visuals.IconSwap;
    public static LoadableAsset<Sprite> Lighter => Visuals.IconLamp;
    public static LoadableAsset<Sprite> PortalMaker => Visuals.Portal;
    public static LoadableAsset<Sprite> NiceGuesser => Visuals.IconNiceGuesser;

    public static LoadableAsset<Sprite> Jester => Visuals.IconJesterHat;
    public static LoadableAsset<Sprite> Arsonist => Visuals.Ignite;
    public static LoadableAsset<Sprite> Vulture => Visuals.Eat;
    public static LoadableAsset<Sprite> Thief => Visuals.IconMask;

    public static LoadableAsset<Sprite> Ninja => Visuals.NinjaMark;
    public static LoadableAsset<Sprite> BountyHunter => Visuals.IconWanted;
    public static LoadableAsset<Sprite> EvilGuesser => Visuals.IconEvilGuesser;
    public static LoadableAsset<Sprite> Morphling => Visuals.Morph;
    public static LoadableAsset<Sprite> Trickster => Visuals.BoxButton;
    public static LoadableAsset<Sprite> Undertaker => Visuals.IconCoffin;
    public static LoadableAsset<Sprite> Bomber => Visuals.BombButton;

    private static LoadableAsset<Sprite> BaitIcon => Visuals.IconHook;
    private static LoadableAsset<Sprite> BloodyIcon => Visuals.IconDrop;
    private static LoadableAsset<Sprite> ChameleonIcon => Visuals.IconChameleon;
    private static LoadableAsset<Sprite> TieBreakerIcon => Visuals.IconScales;
    private static LoadableAsset<Sprite> LoversIcon => Visuals.IconHeart;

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
}
