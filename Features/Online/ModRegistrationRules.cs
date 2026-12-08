namespace ProjetMogus.Features.Online;

/// <summary>Identifiant à donner au jeu pour la création de la partie, et pourquoi (pour le journal).</summary>
/// <param name="Guid">Identifiant à annoncer ; vide : partie créée comme par le jeu sans mod.</param>
public readonly record struct ModRegistration(string Guid, string Why);

/// <summary>
/// Enregistrement du mod auprès des serveurs officiels : l'hôte annonce un identifiant en créant
/// la partie, et le serveur lève alors une partie de son anti-triche pour ce salon.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class ModRegistrationRules
{
    /// <summary>Identifiant de ProjetMogus, tiré au hasard une fois pour toutes : ne pas le changer.</summary>
    public const string ModGuid = "e1b86868-8654-4949-93f5-d5f267b5c97c";

    /// <summary>
    /// En ligne, on s'annonce (en gardant l'identifiant qu'un autre mod, Reactor par exemple,
    /// aurait déjà posé). En local et en entraînement, jamais : le serveur intégré au jeu ne
    /// connaît pas ce message, et la partie ne se créerait pas.
    /// </summary>
    public static ModRegistration Decide(bool isOnline, string? current)
    {
        if (!isOnline) return new ModRegistration(string.Empty, "partie hors ligne, aucun identifiant annoncé");
        return string.IsNullOrEmpty(current)
            ? new ModRegistration(ModGuid, "partie en ligne, identifiant de ProjetMogus annoncé au serveur")
            : new ModRegistration(current, "partie en ligne, identifiant déjà posé par un autre mod, gardé");
    }
}
