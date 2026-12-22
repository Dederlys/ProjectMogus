using System;
using System.Reflection;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Ninja;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Toutes les images et tous les sons que le mod montre ou joue : le seul endroit du code qui
/// connaît un nom de fichier de <c>Resources</c>. Le reste du mod demande ici « l'image du bouton
/// Réparer » ou « la trace du Ninja », sans savoir d'où elle vient.
/// </summary>
/// <remarks>
/// Le mod sort en deux versions faites du même code, choisies à la compilation
/// (<c>-p:Edition=IA</c> ou <c>-p:Edition=Artistes</c>, décision de l'utilisateur du 22 décembre
/// 2026) : l'une avec les images et la mélodie d'origine, faites par IA ; l'autre avec des images
/// d'artistes et des images lues dans le jeu, la seule que Starlight accepte. Cette classe est
/// en deux morceaux : celui-ci, commun, et celui du dossier <c>Editions</c> de la version
/// compilée, qui dit comment une image se charge et fournit ce qui diffère d'une version à
/// l'autre (liste dans docs/deux-versions.md).
/// <para>
/// Les deux versions jouent ensemble dans la même partie : rien ici ni dans <c>Editions</c> ne
/// touche au réseau, aux rôles, aux modificateurs ni aux réglages. Un test compare les deux DLL.
/// </para>
/// <para>
/// Ajouter une image : le fichier dans <c>Resources\IA</c> et dans <c>Resources\Artistes</c>
/// (ou dans <c>Resources\Commun</c> si c'est le même), sous le même nom, puis une ligne ici. Les
/// tests signalent un fichier absent ou inutilisé dans l'une des versions.
/// </para>
/// </remarks>
public static partial class Visuals
{
    private const string ResourcePrefix = "ProjetMogus.Resources.";

    // Densité des images du mod : 100 points par unité du jeu, comme les images du jeu.
    private const float DefaultPixelsPerUnit = 100f;

    // Une propriété, pas un champ : les deux morceaux de la classe s'en servent en préparant leurs
    // images, et l'ordre dans lequel leurs champs sont préparés n'est pas garanti.
    private static Assembly ModAssembly => typeof(Visuals).Assembly;

    // ----- Boutons -----

    public static readonly LoadableAsset<Sprite> Douse = Image("Arroser");
    public static readonly LoadableAsset<Sprite> Ignite = Image("Allumer");
    public static readonly LoadableAsset<Sprite> BombButton = Image("Bombe");
    public static readonly LoadableAsset<Sprite> Defuse = Image("Desamorcer");
    public static readonly LoadableAsset<Sprite> Cuffs = Image("Menottes");
    public static readonly LoadableAsset<Sprite> Repair = Image("Reparer");
    public static readonly LoadableAsset<Sprite> MedicShield = Image("Bouclier");
    public static readonly LoadableAsset<Sprite> Sample = Image("Echantillon");
    public static readonly LoadableAsset<Sprite> Morph = Image("Morph");
    public static readonly LoadableAsset<Sprite> Portal = Image("Portail");
    public static readonly LoadableAsset<Sprite> PortalEnter = Image("PortailEntrer");
    public static readonly LoadableAsset<Sprite> Track = Image("Traquer");
    public static readonly LoadableAsset<Sprite> TrackCorpses = Image("TraquerCorps");
    public static readonly LoadableAsset<Sprite> TrapButton = Image("Piege");
    public static readonly LoadableAsset<Sprite> BoxButton = Image("Boite");
    public static readonly LoadableAsset<Sprite> LightsOut = Image("Lumieres");
    public static readonly LoadableAsset<Sprite> Drag = Image("Trainer");
    public static readonly LoadableAsset<Sprite> DropBody = Image("Lacher");
    public static readonly LoadableAsset<Sprite> Eat = Image("Manger");
    public static readonly LoadableAsset<Sprite> ZoomIn = Image("Zoom");
    public static readonly LoadableAsset<Sprite> ZoomOut = Image("Dezoom");
    public static readonly LoadableAsset<Sprite> ChangeRole = Image("ChangerRole");
    public static readonly LoadableAsset<Sprite> EndGame = Image("FinPartie");

    // ----- Réunion -----

    /// <summary>Bouton d'échange de l'Échangeur, sur chaque joueur de la réunion.</summary>
    public static readonly LoadableAsset<Sprite> Swap = Image("Echanger");

    /// <summary>Viseur des Devins, sur chaque joueur de la réunion.</summary>
    public static readonly LoadableAsset<Sprite> GuessTarget = Image("Cible");

    // ----- Sur la carte, pendant la partie -----

    public static readonly LoadableAsset<Sprite> BloodDrop = Image("Sang");
    public static readonly LoadableAsset<Sprite> Footprint = Image("Empreinte");
    public static readonly LoadableAsset<Sprite> BombOnMap = Image("BombeCarte");
    public static readonly LoadableAsset<Sprite> Explosion = Image("Explosion");
    public static readonly LoadableAsset<Sprite> TrapOnMap = Image("PiegeLoup");
    public static readonly LoadableAsset<Sprite> BoxOnMap = Image("BoiteCarte");

    // ----- Animation du chagrin des Amoureux -----

    public static readonly LoadableAsset<Sprite> GriefTear = Image("ChagrinLarme");
    public static readonly LoadableAsset<Sprite> GriefBubble = Image("ChagrinBulle");
    public static readonly LoadableAsset<Sprite> GriefHeart = Image("ChagrinCoeur");
    public static readonly LoadableAsset<Sprite> GriefHeartLeft = Image("ChagrinCoeurGauche");
    public static readonly LoadableAsset<Sprite> GriefHeartRight = Image("ChagrinCoeurDroit");

    // ----- Icônes des menus (réglages des rôles et des modificateurs, guide des rôles) -----
    // Les rôles qui n'ont pas d'icône à eux prennent l'image de leur bouton (MenuIcons).

    public static readonly LoadableAsset<Sprite> IconStar = Image("IconeEtoile");
    public static readonly LoadableAsset<Sprite> IconBallotBox = Image("IconeUrne");
    public static readonly LoadableAsset<Sprite> IconMagnifier = Image("IconeLoupe");
    public static readonly LoadableAsset<Sprite> IconLamp = Image("IconeLampe");
    public static readonly LoadableAsset<Sprite> IconNiceGuesser = Image("IconeDevinGentil");
    public static readonly LoadableAsset<Sprite> IconEvilGuesser = Image("IconeDevinMal");
    public static readonly LoadableAsset<Sprite> IconJesterHat = Image("IconeBonnet");
    public static readonly LoadableAsset<Sprite> IconMask = Image("IconeVoler");
    public static readonly LoadableAsset<Sprite> IconWanted = Image("IconeAvis");
    public static readonly LoadableAsset<Sprite> IconCoffin = Image("IconeCercueil");
    public static readonly LoadableAsset<Sprite> IconHook = Image("IconeHamecon");
    public static readonly LoadableAsset<Sprite> IconTrapper = Image("IconePiege");
    public static readonly LoadableAsset<Sprite> IconDrop = Image("IconeGoutte");
    public static readonly LoadableAsset<Sprite> IconChameleon = Image("IconeFondu");
    public static readonly LoadableAsset<Sprite> IconScales = Image("IconeBalance");
    public static readonly LoadableAsset<Sprite> IconHeart = Image("IconeCoeur");

    /// <summary>
    /// Icône de l'Échangeur : l'image de son bouton de réunion, deux fois plus petite que les
    /// autres dans son fichier d'origine (56 points), donc affichée deux fois moins dense.
    /// </summary>
    public static readonly LoadableAsset<Sprite> IconSwap = Image("Echanger", DefaultPixelsPerUnit / 2f);

    // Les deux feuilles de la trace du Ninja, communes aux deux versions (dossier Commun). En
    // unités du dessin (docs/propositions/ninja-feuilles.py) : la première fait 23 x 19, la
    // seconde 20 x 23. Un point par unité : c'est le tas qui les ramène aux unités du jeu.
    private static readonly LoadableAsset<Sprite> FirstLeaf =
        new FittedImage(ResourceName("Feuille1.png"), ModAssembly, new ImageFrame(23, 19, 23, 19, 0f, 0f), 1f);

    private static readonly LoadableAsset<Sprite> SecondLeaf =
        new FittedImage(ResourceName("Feuille2.png"), ModAssembly, new ImageFrame(20, 23, 20, 23, 0f, 0f), 1f);

    // ----- Sons -----

    /// <summary>
    /// Bruit de fer du piège du Trappeur : le fichier « trapperTrap » de Better Other Roles
    /// (GPL-3.0, fait de deux sons Freesound en CC0 : crédits dans le README), converti en WAV
    /// 16 bits ; choix de l'utilisateur le 9 décembre 2026. Le même dans les deux versions.
    /// </summary>
    public static readonly LoadableAsset<AudioClip> TrapSound = Sound("PiegeLoup");

    private static LoadableAsset<AudioClip>? _griefSound;
    private static bool _griefSoundSearched;

    /// <summary>
    /// Mélodie du chagrin des Amoureux, ou nul si cette version n'en embarque pas : l'animation
    /// est alors muette.
    /// </summary>
    public static LoadableAsset<AudioClip>? GriefSound
    {
        get
        {
            if (_griefSoundSearched) return _griefSound;

            _griefSoundSearched = true;
            if (HasResource("Chagrin.wav")) _griefSound = Sound("Chagrin");
            return _griefSound;
        }
    }

    /// <summary>
    /// Écrit au journal quelle version tourne. À appeler une fois, au chargement du mod : les
    /// deux DLL portent le même nom et le même numéro, c'est la seule trace sûre dans un journal.
    /// </summary>
    public static void LogEdition()
    {
        ProjetMogusPlugin.Logger.LogInfo(
            $"Version des images et des sons : {EditionName} ({EditionDetails}). " +
            "Les deux versions du mod jouent ensemble : même identifiant, même numéro, mêmes rôles, réglages et messages réseau.");
    }

    /// <summary>Donne son apparence à une trace du Ninja (un tas de feuilles) et rend de quoi la teinter.</summary>
    /// <param name="trace">Objet de la trace, déjà placé par l'appelant.</param>
    /// <param name="x">Position de la trace sur la carte : le tas en est tiré, le même chez tous.</param>
    /// <param name="y">Position de la trace sur la carte.</param>
    /// <param name="sentFromHere">Vrai chez le joueur qui a envoyé la trace (le Ninja).</param>
    internal static LeafHeap AddNinjaTrace(GameObject trace, float x, float y, bool sentFromHere) =>
        LeafHeap.Add(trace, x, y, sentFromHere, new[] { FirstLeaf.LoadAsset(), SecondLeaf.LoadAsset() });

    /// <summary>Vrai si la DLL embarque ce fichier de <c>Resources</c>.</summary>
    internal static bool HasResource(string fileName) =>
        Array.IndexOf(ModAssembly.GetManifestResourceNames(), ResourcePrefix + fileName) >= 0;

    private static string ResourceName(string fileName) => ResourcePrefix + fileName;

    // Une image de Resources. C'est la version compilée qui dit comment elle se charge (Load).
    private static LoadableAsset<Sprite> Image(string name, float pixelsPerUnit = DefaultPixelsPerUnit) =>
        Load(name, pixelsPerUnit);

    private static LoadableAsset<AudioClip> Sound(string name) =>
        new LoadableAudioResourceAsset(ResourceName(name + ".wav"), ModAssembly);
}
