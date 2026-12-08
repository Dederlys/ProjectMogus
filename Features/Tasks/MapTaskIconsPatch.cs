using HarmonyLib;

namespace ProjetMogus.Features.Tasks;

/// <summary>
/// Enlève de la carte les repères jaunes des tâches reçues en double, qui y restaient jusqu'à la
/// fin de la partie, tâche faite ou non (retour de l'utilisateur, 8 décembre 2026).
/// </summary>
/// <remarks>
/// Lu dans le code du jeu : à chaque ouverture, MapTaskOverlay prend un repère par tâche à faire et
/// le retient sous le nom de la tâche. Deux tâches du même nom : le second repère est affiché mais
/// pas retenu, et Hide, qui ne rend que les repères retenus, l'oublie. Il en restait un de plus à
/// chaque ouverture. Les doublons viennent des nombres de tâches : The Skeld n'a que deux tâches
/// communes, la troisième en répète donc une.
/// </remarks>
[HarmonyPatch(typeof(MapTaskOverlay), nameof(MapTaskOverlay.Hide))]
public static class MapTaskIconsPatch
{
    private static int _lastLogged;

    public static void Postfix(MapTaskOverlay __instance)
    {
        var icons = __instance.icons;
        if (icons == null) return;

        var forgotten = icons.InUse;
        if (forgotten > 0) icons.ReclaimAll();

        // La carte se ferme souvent : une ligne seulement quand le nombre change.
        if (forgotten == _lastLogged) return;
        _lastLogged = forgotten;
        if (forgotten > 0)
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Carte : {forgotten} repère(s) de tâches en double enlevé(s) à la fermeture ; le jeu les aurait laissés affichés.");
        }
    }
}
