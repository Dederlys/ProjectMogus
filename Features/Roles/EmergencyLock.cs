using System;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Bouton d'urgence verrouillé pour un rôle qui ne peut pas appeler de réunion (Bouffon,
/// Échangeur, selon leur réglage) : même affichage que le jeu quand le bouton est indisponible,
/// couvercle fermé et message. Le jeu réécrit sa fenêtre à chaque image : le verrou aussi.
/// </summary>
public static class EmergencyLock
{
    // Fenêtre sur laquelle le verrou a échoué : abandonné pour elle seule, une ligne au journal.
    // La fenêtre suivante (le jeu en crée une à chaque ouverture) est de nouveau verrouillée.
    private static IntPtr _failedWindow;

    /// <summary>Ferme le couvercle de cette fenêtre et y écrit le message de cette clé de texte.</summary>
    public static void Apply(EmergencyMinigame window, string messageKey, string role)
    {
        if (window.Pointer == _failedWindow) return;

        try
        {
            window.state = 1;
            window.ButtonActive = false;
            window.StatusText.text = Texts.Get(messageKey);
            window.NumberText.text = string.Empty;
            window.ClosedLid.gameObject.SetActive(true);
            window.OpenLid.gameObject.SetActive(false);
        }
        catch (Exception exception)
        {
            _failedWindow = window.Pointer;
            ProjetMogusPlugin.Logger.LogError($"{role} : bouton d'urgence non verrouillé pour cette ouverture : {exception}");
        }
    }
}
