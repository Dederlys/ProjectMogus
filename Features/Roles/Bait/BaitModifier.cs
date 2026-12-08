using MiraAPI.GameOptions;
using MiraAPI.Modifiers.Types;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Bait;

/// <summary>
/// Appât : modificateur, donné en plus du rôle. Quand il est tué, son tueur signale aussitôt
/// son corps (voir <see cref="BaitEvents"/> et <see cref="BaitRule"/>). Comme dans Better Other
/// Roles, n'importe quel joueur peut l'avoir, imposteur compris, et tout tueur le déclenche,
/// Shérif compris.
/// </summary>
/// <remarks>
/// MiraAPI découvre seul la classe et distribue le modificateur après les rôles, d'après le
/// nombre et la chance de <see cref="BaitOptions"/>. Le joueur qui le porte ne le voit qu'en
/// partie de test (voir <see cref="ModifierVisibility"/>).
/// </remarks>
public class BaitModifier : GameModifier
{
    /// <summary>Éclair vu par le tueur, de la même couleur que dans Better Other Roles.</summary>
    public static readonly Color FlashColor = new Color32(204, 102, 0, 255);

    public override string ModifierNameLocale => TextKeys.ModifierBait;
    public override string ModifierMedDescriptionLocale => TextKeys.ModifierBaitMed;
    public override string ModifierWikiDescriptionLocale => TextKeys.ModifierBaitWiki;

    public override string GetDescription() => Texts.Get(TextKeys.ModifierBaitMed);

    public override bool HideOnUi => ModifierVisibility.IsHidden(this);

    public override int GetAssignmentChance() => (int)OptionGroupSingleton<BaitOptions>.Instance.Chance;

    public override int GetAmountPerGame() => (int)OptionGroupSingleton<BaitOptions>.Instance.Amount;

    public override bool IsModifierValidOn(RoleBehaviour role) => OneModifier.Allows(role);
}
