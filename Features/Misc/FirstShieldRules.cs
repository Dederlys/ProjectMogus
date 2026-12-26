using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Misc;

/// <summary>Qui reçoit le bouclier de début de partie.</summary>
public enum FirstShieldMode
{
    /// <summary>Personne : pas de bouclier.</summary>
    Nobody = 0,

    /// <summary>Le premier mort de la partie précédente, s'il est encore là.</summary>
    FirstDead = 1,

    /// <summary>Un joueur de la partie, au hasard.</summary>
    Random = 2,
}

/// <summary>
/// Bouclier de début de partie (demande de l'utilisateur, 19 décembre 2026) : un joueur est
/// protégé de tout meurtre pendant les premières secondes de la partie, pour que celui qui est
/// mort le premier à la partie précédente ne revive pas la même chose. Arc-en-ciel, vu de tous.
/// Ce qu'il arrête : tout meurtre commis par un autre joueur (bouton Tuer, Shérif, Voleur,
/// assassinat du Ninja, bombe). Ce qu'il n'arrête pas : le vote, la devinette (retirée le
/// 20 décembre 2026 à la demande de l'utilisateur : une devinette est une déduction faite en
/// réunion, pas un meurtre d'entrée de partie), la mort de chagrin d'un amoureux, et la mort
/// qu'un joueur s'inflige (Shérif ou Devin qui se trompe).
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class FirstShieldRules
{
    /// <summary>Nombre de teintes de l'arc-en-ciel, préparées une fois.</summary>
    public const int HueSteps = 36;

    /// <summary>Secondes pour faire le tour des teintes.</summary>
    public const float HuePeriod = 2f;

    /// <summary>
    /// Joueur protégé pour cette partie, ou nul. « Premier mort » : celui de la partie précédente
    /// s'il est retrouvé parmi les joueurs (voir <see cref="Find"/>) ; personne à la première
    /// partie d'un salon, ou s'il est parti. « Au hasard » : un joueur de la partie.
    /// </summary>
    /// <param name="previousFirstDead">Premier mort de la partie précédente dans ce salon, ou nul.</param>
    /// <param name="players">Joueurs présents au début de la partie.</param>
    /// <param name="pick">Tirage d'un indice entre 0 et le nombre donné, exclu.</param>
    public static byte? Pick(
        FirstShieldMode mode,
        (int ClientId, string Name)? previousFirstDead,
        IReadOnlyList<(byte PlayerId, int ClientId, string Name)> players,
        Func<int, int> pick)
    {
        if (players.Count == 0) return null;

        return mode switch
        {
            FirstShieldMode.FirstDead => previousFirstDead.HasValue ? Find(previousFirstDead.Value, players) : null,
            FirstShieldMode.Random => players[Math.Clamp(pick(players.Count), 0, players.Count - 1)].PlayerId,
            _ => null,
        };
    }

    /// <summary>
    /// Retrouve un joueur d'une partie à la suivante. Les numéros de joueur sont redistribués à
    /// chaque retour au salon (vu le 19 décembre 2026) : on se fie au numéro de connexion et au
    /// pseudo. Même connexion et même pseudo d'abord ; sinon le pseudo seul, s'il n'y en a qu'un
    /// (les joueurs de test n'ont pas de connexion à eux).
    /// </summary>
    public static byte? Find((int ClientId, string Name) wanted, IReadOnlyList<(byte PlayerId, int ClientId, string Name)> players)
    {
        byte? byName = null;
        var sameName = 0;
        foreach (var player in players)
        {
            if (!string.Equals(player.Name, wanted.Name, StringComparison.Ordinal)) continue;
            if (player.ClientId == wanted.ClientId) return player.PlayerId;

            byName = player.PlayerId;
            sameName++;
        }

        return sameName == 1 ? byName : null;
    }

    /// <summary>Vrai si le bouclier tient : un joueur le porte, il lui reste du temps, et ce joueur est vivant et présent.</summary>
    public static bool Stands(bool hasShielded, float secondsLeft, bool shieldedAliveAndPresent) =>
        hasShielded && secondsLeft > 0f && shieldedAliveAndPresent;

    /// <summary>
    /// Vrai si le bouclier reste en mémoire : seulement tant que la carte de la partie est là. Au
    /// salon il est oublié, même s'il lui restait du temps : les numéros de joueur y sont
    /// redistribués, il désignerait un autre joueur.
    /// </summary>
    public static bool KeepsShield(bool gameMapPresent) => gameMapPresent;

    /// <summary>
    /// Vrai si le bouclier arrête ce meurtre : la cible le porte, il tient, et le tueur est un
    /// autre joueur. Une mort que le joueur s'inflige n'est pas une attaque.
    /// </summary>
    public static bool Blocks(bool targetIsShielded, bool stands, bool selfInflicted) =>
        targetIsShielded && stands && !selfInflicted;

    /// <summary>
    /// Temps restant après cette image. Le décompte part au début de la première manche et ne
    /// s'arrête jamais, réunion comprise (décision de l'utilisateur, 19 décembre 2026) : un
    /// bouclier peut donc finir en pleine réunion.
    /// </summary>
    public static float Tick(float secondsLeft, float delta) => Math.Max(0f, secondsLeft - Math.Max(0f, delta));

    /// <summary>Rang de la teinte à cet instant, de 0 à <see cref="HueSteps"/> exclu.</summary>
    public static int HueIndex(float time)
    {
        var turn = time / HuePeriod;
        var part = turn - (float)Math.Floor(turn);
        return Math.Clamp((int)(part * HueSteps), 0, HueSteps - 1);
    }

    /// <summary>Raison du choix, pour le journal.</summary>
    public static string Explain(FirstShieldMode mode, bool hasPrevious, bool found) => mode switch
    {
        FirstShieldMode.Nobody => "réglage sur « Personne »",
        FirstShieldMode.Random => found ? "réglage sur « Un joueur au hasard »" : "réglage sur « Un joueur au hasard », mais aucun joueur à tirer",
        _ => !hasPrevious
            ? "réglage sur « Premier mort de la partie précédente », mais pas de partie précédente dans ce salon, ou personne n'y est mort"
            : found
                ? "réglage sur « Premier mort de la partie précédente »"
                : "réglage sur « Premier mort de la partie précédente », mais ce joueur n'est plus là",
    };
}
