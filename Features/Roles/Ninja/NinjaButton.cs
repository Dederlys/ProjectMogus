using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Networking;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>
/// Bouton du Ninja, qui change de rôle selon l'état : sans marque, « Marquer » vise le joueur
/// le plus proche à la distance de meurtre ; avec une marque, « Assassiner » vise le joueur
/// marqué, où qu'il soit sur la carte. Les décisions suivent <see cref="NinjaRules"/>.
/// Chaque état a son libellé et son image (<see cref="Visuals.NinjaMark"/>,
/// <see cref="Visuals.NinjaStrike"/>).
/// </summary>
/// <remarks>
/// MiraAPI relance seul le délai après chaque clic, d'après <see cref="Cooldown"/> : 5 s après
/// un marquage, le délai de marquage après une tentative d'assassinat.
/// </remarks>
public sealed class NinjaButton : CustomActionButton<PlayerControl>, IOwnFirstCooldown
{
    private static PlayerControl? _marked;

    // Libellé affiché : nul tant qu'on ne l'a pas encore écrit sur le bouton.
    private bool? _shownAsStrike;

    /// <summary>Joueur marqué par le Ninja local, ou nul (aussi s'il a quitté la partie).</summary>
    public static PlayerControl? Marked => _marked != null ? _marked : null;

    /// <summary>Vrai pendant l'assassinat en cours, pour le distinguer d'un meurtre normal du Ninja.</summary>
    public static bool Striking { get; set; }

    private static NinjaOptions Options => OptionGroupSingleton<NinjaOptions>.Instance;

    public override string Name => TextKeys.NinjaMark;
    public override float Cooldown => NinjaRules.ButtonCooldown(Marked != null, Options.MarkCooldown);
    public override float InitialCooldown => Options.FirstMarkCooldown;
    public override LoadableAsset<Sprite> Sprite => Visuals.NinjaMark;

    // Marquer : même portée que le meurtre des imposteurs.
    public override float Distance =>
        GameManager.Instance != null ? GameManager.Instance.LogicOptions.GetKillDistance() : base.Distance;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Le bouton qui ne sert plus (mort, rôle changé) lâche sa cible et efface son contour.
    public override bool Enabled(RoleBehaviour? role) => TargetOutline.EnabledOrRelease(this, role is NinjaRole);

    /// <summary>Efface la marque (fin de réunion, nouvelle partie).</summary>
    public static void ClearMark(string why)
    {
        Striking = false;
        var marked = Marked;
        _marked = null;
        if (marked != null)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Ninja : la marque sur {NameOf(marked)} est effacée ({why}).");
        }
    }

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        _shownAsStrike = null;
    }

    public override PlayerControl? GetTarget()
    {
        var marked = Marked;
        if (marked != null) return marked;

        return PlayerControl.LocalPlayer.GetClosestPlayer(false, Distance, false, false, player => !player.inVent);
    }

    public override bool IsTargetValid(PlayerControl? target)
    {
        if (target == null || target.Data == null) return false;

        // Avec une marque, le bouton reste utilisable même si la cible est morte : la tentative
        // échoue alors et la marque est perdue, comme dans Better Other Roles.
        // Tant que le marqué est sous le bouclier de début de partie, « Assassiner » est grisé :
        // ni téléportation, ni marque perdue, ni délai consommé. Le marquer reste permis.
        var marked = Marked;
        if (marked != null) return target.PlayerId == marked.PlayerId && !Misc.FirstShieldState.Protects(marked.PlayerId);

        var role = target.Data.Role;
        return NinjaRules.CanMark(!target.Data.IsDead, role != null && role.IsImpostor, target.inVent);
    }

    // Couleur du contour, préparée une fois (voir TargetOutline).
    private Il2CppSystem.Nullable<Color>? _outline;

    public override void SetOutline(bool active) => TargetOutline.Set(Target, active, NinjaRole.Color, ref _outline);

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);

        var asStrike = Marked != null;
        if (_shownAsStrike == asStrike) return;

        _shownAsStrike = asStrike;
        OverrideName(Texts.Get(asStrike ? TextKeys.NinjaStrike : TextKeys.NinjaMark));
        OverrideSprite((asStrike ? Visuals.NinjaStrike : Visuals.NinjaMark).LoadAsset());
    }

    protected override void OnClick()
    {
        var ninja = PlayerControl.LocalPlayer;
        if (ninja == null) return;

        var marked = Marked;
        if (marked == null)
        {
            var target = Target;
            if (target == null || target.Data == null) return;

            _marked = target;
            ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.NinjaMark, target.PlayerId);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Ninja : {NameOf(target)} est marqué ; assassinat possible dans {NinjaRules.StrikeDelay:0} s.");
            return;
        }

        // Bouclier de début de partie : le bouton est déjà grisé ; si le clic passe quand même,
        // rien ne se passe et la marque reste.
        if (Misc.FirstShieldState.Protects(marked.PlayerId))
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Ninja : assassinat de {NameOf(marked)} refusé, il est sous le bouclier de début de partie ; pas de téléportation, la marque reste.");
            Reactor.Utilities.Coroutines.Start(CoGiveBack());
            return;
        }

        // Toute tentative efface la marque, réussie ou non.
        _marked = null;
        var strike = NinjaRules.Strike(
            marked.Data != null && !marked.Data.IsDead,
            Medic.MedicShield.Protected == marked.PlayerId);
            ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.NinjaStrike, marked.PlayerId, (byte)strike);
        ProjetMogusPlugin.Logger.LogInfo($"Ninja : assassinat de {NameOf(marked)} : {NinjaRules.Explain(strike)}.");
        if (strike == NinjaStrike.TargetGone) return;

        if (!NinjaRules.LeavesTraces(strike))
        {
            // Le coup part quand même, pour que le bouclier l'arrête et prévienne qui de droit ;
            // un meurtre annulé ne téléporte pas le Ninja.
            ninja.RpcCustomMurder(marked, resetKillTimer: true, teleportMurderer: true);
            return;
        }

        Vector2 from = ninja.transform.position;
        Vector2 to = marked.transform.position;

        Striking = true;
        ninja.RpcNinjaTrace(from);
        ninja.RpcNinjaVanish();
        // Le saut sur la victime est celui du meurtre ; le délai de meurtre repart à celui du lobby.
        ninja.RpcCustomMurder(marked, resetKillTimer: true, teleportMurderer: true);
        ninja.RpcNinjaTrace(to);
        Reactor.Utilities.Coroutines.Start(CoForgetStrike());
    }

    // Un assassinat arrêté (bouclier du Médecin) ne passe jamais par « après le meurtre » : sans
    // cet oubli, le meurtre normal suivant serait pris pour l'assassinat.
    private static System.Collections.IEnumerator CoForgetStrike()
    {
        yield return new WaitForSeconds(2f);
        if (!Striking) yield break;

        Striking = false;
        ProjetMogusPlugin.Logger.LogInfo("Ninja : l'assassinat n'a pas abouti (meurtre arrêté) ; le bouton l'oublie.");
    }

    // Une image plus tard : MiraAPI relance le délai du bouton juste après le clic.
    private static System.Collections.IEnumerator CoGiveBack()
    {
        yield return null;
        CustomButtonSingleton<NinjaButton>.Instance.SetTimer(0f);
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";
}
