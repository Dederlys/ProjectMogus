namespace ProjetMogus.Features.Roles;

/// <summary>
/// L'introduction d'une partie (« Chut », équipe, rôle, puis choix du point d'apparition sur
/// The Airship) est-elle encore à l'écran ? À utiliser pour tout ce qui ne doit commencer
/// qu'une fois les joueurs visibles.
/// </summary>
/// <remarks>
/// <c>IntroCutscene.Instance</c> ne suffit pas : il est resté vide pendant toute l'introduction
/// (journal du 9 décembre 2026, dix Caméléons effacés avant « IntroCutscene ended »). Le jeu
/// tient son propre drapeau, <c>HudManager.IsIntroDisplayed</c>, levé avant l'emblème et baissé
/// après le fondu de fin.
/// </remarks>
public static class IntroScreen
{
    /// <summary>Vrai tant que l'introduction est à l'écran.</summary>
    public static bool IsShowing
    {
        get
        {
            if (IntroCutscene.Instance != null) return true;

            var hud = HudManager.Instance;
            return hud != null && hud.IsIntroDisplayed;
        }
    }
}
