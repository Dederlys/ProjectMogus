using System.Linq;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using UnityEngine;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Ligne « Total des chances » : somme des chances de toutes les cartes. Les chances sont des
/// poids relatifs (ramenés à 100 au tirage), le total sert donc de repère : vert à 100 %,
/// orange au-dessus ou en dessous, rouge à 0 (aucune carte ne peut sortir).
/// </summary>
public static class WeightTotal
{
    private static readonly Color ExactColor = new(0.4f, 0.95f, 0.55f, 1f);
    private static readonly Color OffColor = new(1f, 0.77f, 0f, 1f);
    private static readonly Color EmptyColor = new(1f, 0.35f, 0.3f, 1f);

    private static ModdedNumberOption? _total;

    /// <summary>La ligne du total vient d'être créée : elle n'est pas modifiable à la main.</summary>
    public static void SetUpRow(NumberOption row)
    {
        row.MinusBtn.gameObject.SetActive(false);
        row.PlusBtn.gameObject.SetActive(false);
        Update();
    }

    /// <summary>Recalcule le total (côté hôte) et colore la valeur affichée.</summary>
    public static void Update()
    {
        var total = FindTotal();
        if (total == null) return;

        var client = AmongUsClient.Instance;
        if (client != null && client.AmHost)
        {
            var sum = OptionGroupSingleton<MapRotationOptions>.Instance.GetWeights().Sum(entry => entry.Weight);
            if (!Mathf.Approximately(total.Value, sum))
            {
                // Pas d'annonce dans le lobby : celle de la carte modifiée suffit.
                total.ShowNotification = false;
                // La valeur changée, MiraAPI rappelle ChancesChanged, qui repasse ici et colore la ligne.
                total.SetValue(sum, true);
                return;
            }
        }

        var row = total.OptionBehaviour != null ? total.OptionBehaviour.TryCast<NumberOption>() : null;
        if (row == null || row.ValueText == null) return;

        row.ValueText.color = total.Value <= 0f
            ? EmptyColor
            : Mathf.Approximately(total.Value, 100f) ? ExactColor : OffColor;
    }

    private static ModdedNumberOption? FindTotal()
    {
        if (_total != null) return _total;

        var children = OptionGroupSingleton<MapRotationOptions>.Instance?.Children;
        if (children == null) return null;

        _total = children.OfType<ModdedNumberOption>().FirstOrDefault(MapRotationOptions.IsTotal);
        return _total;
    }
}
