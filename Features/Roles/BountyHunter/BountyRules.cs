using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.BountyHunter;

/// <summary>
/// Règles du Chasseur de primes, d'après Better Other Roles (voir docs/regles-roles-bor.md) :
/// une cible, la « prime », lui est désignée et change régulièrement. Tuer la prime raccourcit
/// son délai de meurtre ; tuer quelqu'un d'autre l'allonge.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class BountyRules
{
    /// <summary>
    /// Vrai s'il faut tirer une nouvelle prime : il n'y en a pas, elle n'est plus valable
    /// (morte, partie, devenue imposteur), ou son temps est écoulé.
    /// </summary>
    public static bool NeedsNewTarget(bool hasTarget, bool targetStillEligible, float timeLeft) =>
        !hasTarget || !targetStillEligible || timeLeft <= 0f;

    /// <summary>
    /// Nouvelle prime, au hasard parmi les joueurs possibles. La prime en cours est évitée
    /// tant qu'il reste quelqu'un d'autre. Sans personne, pas de prime (le mod d'origine
    /// plante dans ce cas).
    /// </summary>
    /// <param name="eligible">Joueurs vivants qui ne sont pas imposteurs.</param>
    /// <param name="current">Prime en cours, ou nul.</param>
    /// <param name="pickIndex">Tirage d'un indice entre 0 et le nombre donné, exclu.</param>
    public static int? PickTarget(IReadOnlyList<int> eligible, int? current, Func<int, int> pickIndex)
    {
        var pool = new List<int>();
        foreach (var player in eligible)
        {
            if (player != current) pool.Add(player);
        }

        if (pool.Count == 0)
        {
            // Il ne reste que la prime en cours : on la garde, sinon personne.
            foreach (var player in eligible) return player;
            return null;
        }

        return pool[Math.Clamp(pickIndex(pool.Count), 0, pool.Count - 1)];
    }

    /// <summary>
    /// Vrai si la victime était la prime : celle désignée au moment du meurtre. Le délai n'est
    /// réglé qu'à la fin de l'animation du meurtre, et la prime morte a alors déjà été remplacée :
    /// comparer avec la prime du moment donnait toujours la pénalité (vu le 9 décembre 2026).
    /// </summary>
    /// <param name="bountyAtMurder">Prime notée quand le Chasseur frappe (événement « avant le meurtre » de MiraAPI), ou nul si ce n'était pas elle.</param>
    /// <param name="bountyNow">Prime en cours quand le délai est réglé.</param>
    public static bool KilledBounty(int? bountyAtMurder, int? bountyNow, int victim) =>
        victim == bountyAtMurder || victim == bountyNow;

    /// <summary>
    /// Délai de meurtre après un meurtre du Chasseur : le délai court réglé s'il a tué sa
    /// prime, sinon le délai du lobby augmenté de la pénalité.
    /// </summary>
    public static float KillCooldown(bool killedBounty, float lobbyCooldown, float bountyCooldown, float punishment) =>
        killedBounty ? Math.Max(0f, bountyCooldown) : lobbyCooldown + Math.Max(0f, punishment);

    /// <summary>
    /// Plafond du délai de meurtre du Chasseur : le jeu plafonne ce délai à celui du lobby,
    /// ce qui effacerait la pénalité dès l'image suivante. Le plafond est donc relevé de la
    /// pénalité, et jamais abaissé sous le délai déjà en cours.
    /// </summary>
    public static float KillTimerCeiling(float lobbyCooldown, float punishment, float currentTimer) =>
        Math.Max(lobbyCooldown + Math.Max(0f, punishment), currentTimer);

    /// <summary>
    /// Vrai si la prime s'affiche à l'écran (nom, décompte, flèche) : chez le Chasseur seul,
    /// vivant, en partie et hors réunion.
    /// </summary>
    public static bool ShowsBounty(bool localIsBountyHunter, bool localIsAlive, bool inMeeting) =>
        localIsBountyHunter && localIsAlive && !inMeeting;
}
