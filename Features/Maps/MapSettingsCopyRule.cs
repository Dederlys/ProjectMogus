namespace ProjetMogus.Features.Maps;

/// <summary>
/// Quand une famille de réglages d'une carte reprend les réglages de base. Règle pure, testée
/// sans le jeu.
/// </summary>
public static class MapSettingsCopyRule
{
    /// <param name="enabled">La case vient d'être cochée (faux : décochée).</param>
    /// <param name="isHost">Les autres joueurs reçoivent les valeurs de l'hôte, ils ne copient rien.</param>
    /// <param name="loadingPreset">Un preset apporte ses propres valeurs : elles priment.</param>
    public static bool ShouldCopy(bool enabled, bool isHost, bool loadingPreset) =>
        enabled && isHost && !loadingPreset;
}
