using AmongUs.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Bouton « Fin » affiché à l'hôte pendant une partie de test : termine la partie tout de
/// suite, avec l'écran de fin habituel puis le retour au lobby. Un bouton à l'écran plutôt
/// qu'un raccourci clavier, pour rester utilisable au tactile sur Android.
/// </summary>
/// <remarks>MiraAPI enregistre seul les classes qui dérivent de CustomActionButton.</remarks>
public sealed class EndGameButton : CustomActionButton, IOwnFirstCooldown
{
    private readonly TopRightButtonSlot _slot = new("Fin");

    /// <summary>
    /// Vrai le temps que ce bouton demande la fin de partie : ce qui retient les fins de partie du
    /// jeu (réglage « Surprise ») laisse passer celle-ci.
    /// </summary>
    public static bool Ending { get; private set; }

    // Clé de traduction : MiraAPI affiche « END » ou « FIN » selon la langue du jeu.
    public override string Name => TextKeys.DevEndButton;

    // Disponible dès le début de la partie ; le délai ne sert qu'à l'affichage du bouton
    // (un délai nul ferait calculer 0/0 au jeu pour la jauge).
    public override float InitialCooldown => 0f;
    public override float Cooldown => 3f;

    public override LoadableAsset<Sprite> Sprite => Visuals.EndGame;

    // Créé en bas à gauche par MiraAPI, puis déplacé en haut à droite (voir TopRightButtonSlot).
    public override ButtonLocation Location => ButtonLocation.BottomLeft;

    /// <summary>
    /// Visible seulement en partie, pour l'hôte d'une partie locale où jouent des joueurs de test.
    /// On regarde les joueurs réellement présents et non le réglage, qui peut avoir changé
    /// depuis le lobby.
    /// </summary>
    public override bool Enabled(RoleBehaviour? role) =>
        TestPlayerSpawner.IsLocalHost
        && ShipStatus.Instance != null
        && TestPlayerSpawner.HasTestPlayers();

    // Le bouton reste utilisable même mort, dans un conduit ou pendant une tâche.
    public override bool CanUse() => true;

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        _slot.Keep(Button);
    }

    protected override void OnClick()
    {
        if (!TestPlayerSpawner.IsLocalHost || GameManager.Instance == null || ShipStatus.Instance == null) return;

        var mode = GameOptionsManager.Instance.CurrentGameOptions.GameMode;
        var reason = mode == GameModes.HideNSeek
            ? GameOverReason.HideAndSeek_CrewmatesByTimer
            : GameOverReason.ImpostorDisconnect;

        ProjetMogusPlugin.Logger.LogInfo("Partie de test terminée par l'hôte.");
        Ending = true;
        try
        {
            GameManager.Instance.RpcEndGame(reason, false);
        }
        finally
        {
            Ending = false;
        }
    }
}
