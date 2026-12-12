using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Medium;

/// <summary>
/// Bouton « Interroger » du Médium : utilisable près d'une âme. Il faut rester près d'elle
/// pendant la durée réglée, sinon l'interrogation est annulée et le bouton redevient utilisable
/// aussitôt ; à la fin, l'âme répond (<see cref="MediumState.Answer"/>) et le Médium lira sa
/// réponse dans sa discussion, à la réunion suivante. Les décisions suivent
/// <see cref="MediumRules"/>.
/// </summary>
/// <remarks>
/// La durée est l'« effet » du bouton pour MiraAPI, comme l'arrosage du Pyromane : il affiche le
/// décompte, puis relance le délai et appelle <see cref="OnEffectEnd"/>. Avec une durée de 0,
/// l'âme répond au clic.
/// </remarks>
public sealed class MediumAskButton : CustomActionButton
{
    /// <summary>Distance à laquelle une âme se laisse interroger (à peu près celle d'un évent).</summary>
    public const float Reach = 1f;

    private static readonly LoadableAsset<Sprite> Icon =
        new LoadableResourceAsset("ProjetMogus.Resources.Interroger.png", typeof(MediumAskButton).Assembly);

    // Âme en cours d'interrogation, ou nul.
    private int? _asking;

    private static MediumOptions Options => OptionGroupSingleton<MediumOptions>.Instance;

    public override string Name => TextKeys.MediumAsk;
    public override float Cooldown => Options.Cooldown;
    public override float EffectDuration => Options.Duration;
    public override LoadableAsset<Sprite> Sprite => Icon;

    // En bas à droite, avec les boutons du jeu (MiraAPI met les siens à gauche par défaut).
    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override bool Enabled(RoleBehaviour? role) => role is MediumRole;

    public override void CreateButton(Transform parent)
    {
        base.CreateButton(parent);
        _asking = null;
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return false;

        return base.CanUse() && MediumRules.CanAsk(MediumState.SoulInRange(local, Reach).HasValue, local.CanMove);
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);

        if (!_asking.HasValue || !EffectActive) return;

        var alive = playerControl.Data != null && !playerControl.Data.IsDead;
        var near = MediumState.IsInRange(_asking.Value, playerControl, Reach + 0.3f);
        if (MediumRules.AskContinues(near, alive, MeetingHud.Instance != null)) return;

        ProjetMogusPlugin.Logger.LogInfo(
            $"Médium : interrogation de l'âme de {MediumState.NameOfSoul(_asking.Value)} annulée " +
            (near ? "(réunion ou mort du Médium)" : "(il s'est éloigné)") + " ; le bouton est de nouveau utilisable.");
        _asking = null;
        EffectActive = false;
        SetTimer(0f);
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return;

        var soul = MediumState.SoulInRange(local, Reach);
        if (!soul.HasValue) return;

        var seconds = Options.Duration;
        if (seconds <= 0f)
        {
            MediumState.Answer(soul.Value);
            return;
        }

        _asking = soul;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Médium : interrogation de l'âme de {MediumState.NameOfSoul(soul.Value)} commencée ; il faut rester près d'elle {seconds:0.#} s.");
    }

    // Fin de la durée sans annulation : l'âme répond.
    public override void OnEffectEnd()
    {
        var soul = _asking;
        _asking = null;
        if (!soul.HasValue) return;

        // MiraAPI termine aussi les effets en cours quand une réunion s'ouvre.
        if (MeetingHud.Instance != null)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Médium : interrogation de l'âme de {MediumState.NameOfSoul(soul.Value)} annulée (une réunion commence).");
            return;
        }

        MediumState.Answer(soul.Value);
    }
}
