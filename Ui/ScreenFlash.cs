using System.Collections;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Éclair de couleur sur tout l'écran du joueur local, pour le prévenir de quelque chose (par
/// exemple le tueur d'un Appât). Dessiné sur une copie du voile plein écran du jeu : celui du jeu
/// sert aux sabotages et n'est jamais touché. Un seul éclair à la fois (<see cref="FlashRules"/>).
/// </summary>
/// <remarks>
/// Avant, l'éclair empruntait le voile du jeu et le remettait « comme il l'avait trouvé » : deux
/// éclairs qui se chevauchaient laissaient l'écran bleu (vu en jeu le 7 décembre 2026).
/// </remarks>
public static class ScreenFlash
{
    private static SpriteRenderer? _screen;
    private static bool _running;
    private static Color _color;
    private static float _seconds;
    private static float _elapsed;

    /// <summary>Lance l'éclair : la couleur monte puis redescend sur la durée donnée.</summary>
    public static void Show(Color color, float seconds = 1f)
    {
        if (seconds <= 0f) return;

        // Voile disparu avec l'interface (changement de scène) : l'éclair d'avant n'existe plus.
        var running = _running && _screen != null;
        _elapsed = running ? FlashRules.Restart(_elapsed, _seconds) * (seconds / _seconds) : 0f;
        _color = color;
        _seconds = seconds;
        if (running) return;

        _screen = Create();
        if (_screen == null)
        {
            _running = false;
            return;
        }

        _running = true;
        Coroutines.Start(CoFlash(_screen));
    }

    private static SpriteRenderer? Create()
    {
        var hud = HudManager.Instance;
        var model = hud != null ? hud.FullScreen : null;
        if (model == null) return null;

        var screen = Object.Instantiate(model, model.transform.parent);
        screen.gameObject.name = "ProjetMogusFlash";
        screen.color = Color.clear;
        screen.enabled = true;
        screen.gameObject.SetActive(true);
        return screen;
    }

    private static IEnumerator CoFlash(SpriteRenderer screen)
    {
        while (screen != null && _elapsed < _seconds)
        {
            screen.color = new Color(_color.r, _color.g, _color.b, FlashRules.Alpha(_elapsed, _seconds));
            yield return null;
            _elapsed += Time.deltaTime;
        }

        // Un autre éclair a pu démarrer sur un nouveau voile, si celui-ci a disparu en route.
        if (screen == null) yield break;

        Object.Destroy(screen.gameObject);
        _screen = null;
        _running = false;
    }
}
