using System.Runtime.CompilerServices;
using MiraAPI.Modifiers;
using ProjetMogus.Features.TestPlayers;
using ProjetMogus.Journal;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Applique <see cref="ModifierVisibilityRule"/> : chaque modificateur du mod répond à
/// <c>HideOnUi</c> par <see cref="IsHidden"/>. MiraAPI cache le bouton quand il n'a rien à montrer.
/// </summary>
/// <remarks>Le résumé de fin de partie ne lit pas <c>HideOnUi</c> : il montre les modificateurs à tous.</remarks>
public static class ModifierVisibility
{
    // Dernière décision écrite au journal pour chaque modificateur : MiraAPI pose la question en
    // continu quand son panneau est ouvert. Une entrée disparaît avec son modificateur.
    private static readonly ConditionalWeakTable<BaseModifier, string> Noted = new();

    /// <summary>Vrai si le bouton « Modificateurs » ne doit pas montrer ce modificateur à son porteur.</summary>
    public static bool IsHidden(BaseModifier modifier)
    {
        var localHost = TestPlayerSpawner.IsLocalHost;
        var hasTestPlayers = TestPlayerSpawner.HasTestPlayers();

        var player = modifier.Player;
        if (player != null && player == PlayerControl.LocalPlayer)
        {
            Note(modifier, ModifierVisibilityRule.Explain(localHost, hasTestPlayers));
        }

        return !ModifierVisibilityRule.ShowsOwnModifier(localHost, hasTestPlayers);
    }

    private static void Note(BaseModifier modifier, string decision)
    {
        if (Noted.TryGetValue(modifier, out var last) && last == decision) return;

        Noted.AddOrUpdate(modifier, decision);
        DecisionJournal.Record($"Bouton « Modificateurs » : {modifier.ModifierName} du joueur local {decision}.");
    }
}
