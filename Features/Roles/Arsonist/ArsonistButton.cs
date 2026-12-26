using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Bouton du Pyromane, qui change selon l'état. « Arroser » vise le joueur le plus proche non
/// encore arrosé : il faut rester près de lui pendant la durée réglée, sinon l'arrosage est
/// annulé et le bouton redevient utilisable. Quand tous les autres vivants sont arrosés, le
/// bouton devient « Allumer » : un clic, et le Pyromane gagne. Les décisions suivent
/// <see cref="ArsonistRules"/>.
/// </summary>
/// <remarks>
/// La durée d'arrosage est l'« effet » du bouton pour MiraAPI : il affiche le décompte, puis
/// relance le délai et appelle <see cref="OnEffectEnd"/>. Avec une durée de 0, il n'y a pas
/// d'effet et l'arrosage se fait au clic.
/// </remarks>
public sealed class ArsonistButton : CustomActionButton<PlayerControl>, IOwnFirstCooldown
{
    private PlayerControl? _dousing;

    // Pseudo de la cible, gardé pour le journal : il ne se lit plus sur un joueur parti.
    private string _dousingName = "?";

    // État affiché : nul tant qu'on ne l'a pas encore écrit sur le bouton.
    private bool? _shownAsIgnite;

    private static ArsonistOptions Options => OptionGroupSingleton<ArsonistOptions>.Instance;

    public override string Name => TextKeys.ArsonistDouse;
    // MiraAPI relance ce délai après chaque clic : presque nul quand il ne reste qu'à allumer,
    // pour que le dernier arrosage (sans durée) n'impose pas d'attente avant le feu.
    public override float Cooldown => IgniteReady ? 0.1f : Options.Cooldown;
    public override float InitialCooldown => Options.FirstCooldown;
    public override LoadableAsset<Sprite> Sprite => Visuals.Douse;

    // Pas de durée pour l'allumage.
    public override float EffectDuration => IgniteReady ? 0f : Options.DouseDuration;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // MiraAPI pose la question plusieurs fois par passage (CanUse, Cooldown, EffectDuration,
    // FixedUpdate) : les joueurs sont comptés une fois par image. Le compte est refait aussitôt
    // après un arrosage (ArsonistState.DouseVersion), et à l'image suivante au plus tard après
    // un mort ou un départ : ce peut être le dernier non-arrosé, le bouton doit alors passer à
    // « Allumer » sans attendre (remarque de l'utilisateur, 26 décembre 2026).
    private static int _readyFrame = -1;
    private static int _readyVersion = -1;
    private static bool _ready;

    private static bool IgniteReady
    {
        get
        {
            var frame = Time.frameCount;
            var version = ArsonistState.DouseVersion;
            if (frame == _readyFrame && version == _readyVersion) return _ready;

            _readyFrame = frame;
            _readyVersion = version;
            _ready = IgniteReadyNow();
            return _ready;
        }
    }

    // Compte refait sur l'état du moment, sans rien garder : pour le clic.
    private static bool IgniteReadyNow()
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && ArsonistState.CanIgnite(local.PlayerId);
    }

    // Le bouton qui ne sert plus (mort, rôle changé) lâche sa cible et efface son contour.
    public override bool Enabled(RoleBehaviour? role) => TargetOutline.EnabledOrRelease(this, role is ArsonistRole);

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        _shownAsIgnite = null;
        _dousing = null;
    }

    // Pendant un arrosage, seule la cible en cours reste visée, tant qu'elle est à portée.
    public override PlayerControl? GetTarget()
    {
        var local = PlayerControl.LocalPlayer;
        if (_dousing != null) return InRange(local, _dousing) ? _dousing : null;

        // Premier paramètre : imposteurs compris (il doit arroser tout le monde).
        return local.GetClosestPlayer(true, Distance, false, false, player => !player.inVent && !ArsonistState.IsDoused(player.PlayerId));
    }

    public override bool IsTargetValid(PlayerControl? target)
    {
        if (target == null || target.Data == null) return false;
        if (_dousing != null) return target.PlayerId == _dousing.PlayerId;

        return ArsonistRules.CanDouse(!target.Data.IsDead, ArsonistState.IsDoused(target.PlayerId), target.PlayerId == PlayerControl.LocalPlayer.PlayerId);
    }

    // Couleur du contour, préparée une fois (voir TargetOutline).
    private Il2CppSystem.Nullable<Color>? _outline;

    public override void SetOutline(bool active) => TargetOutline.Set(Target, active, ArsonistRole.Color, ref _outline);

    // Pour allumer, il n'y a personne à viser.
    public override bool CanUse()
    {
        if (!IgniteReady) return base.CanUse();

        var local = PlayerControl.LocalPlayer;
        return local != null && local.CanMove;
    }

    public override bool CanClick() => IgniteReady ? Timer <= 0f && CanUse() : base.CanClick();

    /// <summary>Annule l'arrosage en cours, s'il y en a un : le bouton redevient utilisable aussitôt.</summary>
    public void CancelDouse(string why)
    {
        // « is null » et non « == null » : le personnage d'un joueur parti est détruit, donc nul
        // pour Unity, alors qu'un arrosage est bien en cours et doit être annulé.
        if (_dousing is null) return;

        ProjetMogusPlugin.Logger.LogInfo($"Pyromane : arrosage de {_dousingName} annulé ({why}) ; le bouton est de nouveau utilisable.");
        _dousing = null;
        EffectActive = false;
        SetTimer(0f);
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);

        if (_dousing is not null && EffectActive)
        {
            // Parti en pleine partie : personnage détruit (nul pour Unity) ou joueur noté déconnecté.
            // Sans ce cas, l'arrosage allait au bout pour rien et coûtait un délai entier.
            var left = _dousing == null || _dousing.Data == null || _dousing.Data.Disconnected;
            var alive = !left && !_dousing!.Data!.IsDead;
            if (!ArsonistRules.DouseContinues(!left && InRange(playerControl, _dousing!), alive, MeetingHud.Instance != null))
            {
                CancelDouse(left ? "la cible a quitté la partie" : alive ? "la cible s'est éloignée" : "la cible est morte");
            }
        }

        var asIgnite = IgniteReady;
        if (_shownAsIgnite == asIgnite) return;

        _shownAsIgnite = asIgnite;
        OverrideName(Texts.Get(asIgnite ? TextKeys.ArsonistIgnite : TextKeys.ArsonistDouse));
        OverrideSprite((asIgnite ? Visuals.Ignite : Visuals.Douse).LoadAsset());
    }

    protected override void OnClick()
    {
        var arsonist = PlayerControl.LocalPlayer;
        if (arsonist == null) return;

        if (IgniteReadyNow())
        {
            arsonist.RpcArsonistIgnite();
            return;
        }

        var target = Target;
        if (target == null || target.Data == null) return;

        var seconds = Options.DouseDuration;
        if (seconds <= 0f)
        {
            Douse(arsonist, target);
            return;
        }

        _dousing = target;
        _dousingName = NameOf(target);
        ProjetMogusPlugin.Logger.LogInfo($"Pyromane : arrosage de {NameOf(target)} commencé ; il faut rester près de lui {seconds:0} s.");
    }

    // Fin de la durée d'arrosage sans annulation : la cible est arrosée.
    public override void OnEffectEnd()
    {
        var target = _dousing;
        _dousing = null;
        var arsonist = PlayerControl.LocalPlayer;
        if (target == null || arsonist == null) return;

        // MiraAPI termine aussi les effets en cours quand une réunion s'ouvre : ce n'est pas
        // un arrosage mené à bout.
        if (MeetingHud.Instance != null)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Pyromane : arrosage de {NameOf(target)} annulé (une réunion commence).");
            return;
        }

        Douse(arsonist, target);
    }

    private void Douse(PlayerControl arsonist, PlayerControl target)
    {
        // Contour retiré ici : une fois tout le monde arrosé, le bouton ne vise plus personne et
        // MiraAPI ne l'effacerait plus.
        SetOutline(false);
        arsonist.RpcArsonistDouse(target.PlayerId);

        // Le message est traité aussitôt ici : la liste est déjà à jour.
        var everyone = ArsonistState.CanIgnite(arsonist.PlayerId);
        SetTimer(ArsonistRules.CooldownAfterDouse(everyone, Options.Cooldown));
    }

    private bool InRange(PlayerControl from, PlayerControl to) =>
        Vector2.Distance(from.GetTruePosition(), to.GetTruePosition()) <= Distance + 0.3f;

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";
}
