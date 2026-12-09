using System;

namespace ProjetMogus.Ui;

/// <summary>
/// Déroulé d'un éclair de couleur : il monte pendant la première moitié, redescend pendant la
/// seconde. Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class FlashRules
{
    /// <summary>Opacité la plus forte de l'éclair.</summary>
    public const float MaxAlpha = 0.75f;

    /// <summary>Opacité à ce moment de l'éclair ; nulle au départ, à la fin et après.</summary>
    public static float Alpha(float elapsed, float seconds)
    {
        if (seconds <= 0f || elapsed <= 0f || elapsed >= seconds) return 0f;

        var progress = elapsed / seconds;
        return (progress < 0.5f ? progress : 1f - progress) * 2f * MaxAlpha;
    }

    /// <summary>
    /// Nouvel éclair pendant qu'un autre est à l'écran : où en reprendre le déroulé. S'il montait,
    /// il continue ; s'il redescendait, il remonte à partir de la même opacité. Un seul éclair à la
    /// fois, donc : il finit toujours par s'éteindre, même après des dizaines de demandes.
    /// </summary>
    public static float Restart(float elapsed, float seconds) =>
        elapsed > seconds / 2f ? Math.Max(0f, seconds - elapsed) : elapsed;

    /// <summary>Écart minimal entre deux bruitages qui accompagnent un éclair.</summary>
    public const float SoundGap = 0.35f;

    /// <summary>
    /// Faut-il jouer le bruitage à ce moment ? Oui la première fois, puis seulement si le dernier
    /// date d'au moins <see cref="SoundGap"/> : des clics en rafale ne le font pas bégayer.
    /// </summary>
    public static bool SoundDue(float now, float? lastPlayed) =>
        !lastPlayed.HasValue || now < lastPlayed.Value || now - lastPlayed.Value >= SoundGap;
}
