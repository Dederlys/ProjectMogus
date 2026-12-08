using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Morphling;

/// <summary>
/// Bouton du Morphling, à deux états. « Échantillon » vise le joueur le plus proche et le
/// retient, sans rien dire à personne. Le bouton devient alors « Morph » : un clic, et le
/// Morphling prend l'apparence de ce joueur pour la durée réglée, puis le délai repart et le
/// bouton redevient « Échantillon ». L'échantillon est perdu à chaque réunion. Les décisions
/// suivent <see cref="MorphlingRules"/>.
/// </summary>
/// <remarks>
/// Pour MiraAPI, le temps où le bouton est occupé après un clic est son « effet » : une seconde
/// après la prise d'échantillon, la durée de l'apparence après le morph. MiraAPI relance
/// ensuite le délai (<see cref="Cooldown"/>), presque nul tant qu'un échantillon attend.
/// </remarks>
public sealed class MorphlingButton : CustomActionButton<PlayerControl>
{
    private static readonly LoadableAsset<Sprite> SampleIcon =
        new LoadableResourceAsset("ProjetMogus.Resources.Echantillon.png", typeof(MorphlingButton).Assembly);

    private static readonly LoadableAsset<Sprite> MorphIcon =
        new LoadableResourceAsset("ProjetMogus.Resources.Morph.png", typeof(MorphlingButton).Assembly);

    // Un seul Morphling local : l'échantillon est gardé ici, connu de lui seul.
    private static PlayerControl? _sample;
    private static bool _clickWasSample;

    // État affiché : nul tant qu'on ne l'a pas encore écrit sur le bouton.
    private bool? _shownAsMorph;

    private static MorphlingOptions Options => OptionGroupSingleton<MorphlingOptions>.Instance;

    /// <summary>Pseudo du joueur dont l'échantillon attend, ou nul.</summary>
    public static string? SampleName => _sample != null && _sample.Data != null ? _sample.Data.PlayerName : null;

    public override string Name => TextKeys.MorphlingSample;
    public override float Cooldown => MorphlingRules.CooldownAfterEffect(_sample != null, Options.Cooldown);
    public override float EffectDuration => MorphlingRules.EffectSeconds(_clickWasSample, Options.Duration);
    public override LoadableAsset<Sprite> Sprite => SampleIcon;

    // Même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is MorphlingRole;

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        _shownAsMorph = null;
        _sample = null;
        _clickWasSample = false;
    }

    // Avec un échantillon en poche, il n'y a plus personne à viser.
    public override PlayerControl? GetTarget()
    {
        if (_sample != null) return null;

        return PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, false, false, player => !player.inVent);
    }

    public override bool IsTargetValid(PlayerControl? target) =>
        target != null && target.Data != null
        && MorphlingRules.CanSample(!target.Data.IsDead, target.PlayerId == PlayerControl.LocalPlayer.PlayerId, target.inVent);

    public override void SetOutline(bool active)
    {
        if (Target != null) Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(MorphlingRole.Color));
    }

    public override bool CanUse()
    {
        if (_sample == null) return base.CanUse();

        var local = PlayerControl.LocalPlayer;
        return local != null && MorphlingRules.CanMorph(true, local.CanMove);
    }

    public override bool CanClick() => _sample != null ? Timer <= 0f && !EffectActive && CanUse() : base.CanClick();

    /// <summary>Une réunion commence : l'apparence empruntée est rendue (voir MorphlingState), le bouton se libère.</summary>
    public void StopForMeeting()
    {
        if (EffectActive)
        {
            EffectActive = false;
            SetTimer(0f);
        }
    }

    /// <summary>Fin de réunion : l'échantillon est perdu et le délai repart en entier.</summary>
    public void ResetAfterMeeting()
    {
        if (_sample != null)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Morphling : échantillon de {NameOf(_sample)} perdu (fin de réunion).");
        }

        _sample = null;
        _clickWasSample = false;
        SetTimer(Options.Cooldown);
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);

        // Échantillon d'un joueur parti de la partie : rien à imiter.
        if (_sample != null && _sample.Data == null)
        {
            ProjetMogusPlugin.Logger.LogInfo("Morphling : le joueur de l'échantillon a quitté la partie ; échantillon perdu.");
            _sample = null;
        }

        var asMorph = _sample != null;
        if (_shownAsMorph == asMorph) return;

        _shownAsMorph = asMorph;
        OverrideName(Texts.Get(asMorph ? TextKeys.MorphlingMorph : TextKeys.MorphlingSample));
        OverrideSprite((asMorph ? MorphIcon : SampleIcon).LoadAsset());
    }

    protected override void OnClick()
    {
        var morphling = PlayerControl.LocalPlayer;
        if (morphling == null) return;

        if (_sample == null)
        {
            var target = Target;
            if (target == null || target.Data == null) return;

            // Le contour est retiré ici : avec un échantillon en poche, le bouton ne vise plus
            // personne et MiraAPI ne l'effacerait plus.
            SetOutline(false);
            _sample = target;
            _clickWasSample = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Morphling : échantillon pris sur {NameOf(target)} (personne d'autre n'en est averti) ; le bouton devient « Morph ».");
            return;
        }

        var sample = _sample;
        _sample = null;
        _clickWasSample = false;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Morphling : prend l'apparence de {NameOf(sample)} pour {Options.Duration:0.#} s ; l'échantillon est consommé, puis {Options.Cooldown:0.#} s de délai.");
        morphling.RpcMorphlingMorph(sample.PlayerId);
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";
}
