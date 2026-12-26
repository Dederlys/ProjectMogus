using System;
using ProjetMogus.Journal;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Ce que le joueur local voit des jumelles : messages du décompte d'éjection, messages brefs
/// (refus, éjection, attente annulée), reflet (flèche du jeu vers le poste de guet et libellé).
/// Aucune image nouvelle : la flèche est celle déjà utilisée par les rôles, le texte est une
/// copie du nom de salle du jeu.
/// </summary>
public static partial class FungleBinoculars
{
    // Couleur d'un reflet de soleil.
    private static readonly Color GlintColor = new(1f, 0.9f, 0.35f);
    private static readonly Color MessageColor = new(1f, 1f, 1f);

    private const float NoticeSeconds = 3.5f;

    private static readonly HudLine Notice = new("ProjetMogusBinocularsNotice", MessageColor, -0.95f);
    private static readonly HudLine WaitLine = new("ProjetMogusBinocularsWait", MessageColor, -0.55f);
    private static readonly HudLine GlintLine = new("ProjetMogusBinocularsGlint", GlintColor, -1.35f);
    private static readonly GuideArrow GlintArrow = new("ProjetMogusBinocularsGlintArrow", GlintColor);

    private static string _noticeText = string.Empty;
    private static float _noticeUntil;
    private static readonly GlintTimer GlintTime = new();
    private static bool _glintShown;
    private static string _glintWhy = string.Empty;

    // Message de l'occupant, posé sur la fenêtre des jumelles (le texte de l'interface est caché par elle).
    private static TextMeshPro? _minigameText;

    private static void ResetDisplay()
    {
        _noticeText = string.Empty;
        _noticeUntil = 0f;
        GlintTime.Reset();
        _glintShown = false;
        _glintWhy = string.Empty;
        _minigameText = null;
        Notice.Hide();
        WaitLine.Hide();
        GlintLine.Hide();
        GlintArrow.Hide();
    }

    private static void ShowNotice(string text)
    {
        _noticeText = text;
        _noticeUntil = Time.time + NoticeSeconds;
    }

    private static void UpdateDisplay()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.Data == null || !_onFungleGame)
        {
            Notice.Hide();
            WaitLine.Hide();
            HideMinigameText();
            HideGlint(null);
            return;
        }

        var inMeeting = MeetingHud.Instance != null;

        if (!inMeeting && Time.time < _noticeUntil) Notice.Show(_noticeText);
        else Notice.Hide();

        // Décompte : le demandeur le voit sur l'écran, l'occupant sur la fenêtre des jumelles.
        var waiting = _waitRequester != BinocularArbiter.Nobody && !inMeeting;
        var secondsLeft = FungleBinocularRules.SecondsShown(_waitEnd - Time.time);
        if (waiting && local.PlayerId == _waitRequester)
        {
            WaitLine.Show(TextKeys.FungleBinocularsWaiting, secondsLeft, static (text, seconds) => text.Replace("%seconds%", seconds.ToString()));
        }
        else
        {
            WaitLine.Hide();
        }

        if (waiting && local.PlayerId == _waitOccupant)
        {
            var text = Texts.Format(TextKeys.FungleBinocularsSomeoneWaiting, ("%seconds%", secondsLeft.ToString()));
            if (_localViewing) ShowMinigameText(text);
            else
            {
                HideMinigameText();
                WaitLine.Show(text);
            }
        }
        else
        {
            HideMinigameText();
        }

        UpdateGlint(local, inMeeting);
    }

    private static void UpdateGlint(PlayerControl local, bool inMeeting)
    {
        var audience = Settings.BinocularsGlint;
        if (audience == GlintAudience.Nobody || Viewers.Count == 0)
        {
            HideGlint(audience == GlintAudience.Nobody ? "réglage « Personne »" : "plus personne ne regarde");
            return;
        }

        // Milieu du personnage, pas ses pieds : c'est lui que l'observateur voit dans le cadran.
        Vector2 position = local.transform.position;
        byte seenBy = BinocularArbiter.Nobody;
        BinocularView view = default;
        foreach (var pair in Viewers)
        {
            if (pair.Key == local.PlayerId) continue;
            if (!pair.Value.DialContains(position.x, position.y)) continue;

            seenBy = pair.Key;
            view = pair.Value;

            // Plusieurs observateurs possibles : on garde celui dont le temps court déjà.
            if (pair.Key == GlintTime.Viewer) break;
        }

        var camp = CampOf(local);
        var alive = !local.Data.IsDead;
        var show = FungleBinocularRules.ShowsGlint(audience, camp, alive, inMeeting, _localViewing, seenBy != BinocularArbiter.Nobody);
        if (!show)
        {
            HideGlint(seenBy == BinocularArbiter.Nobody ? "hors du cadran"
                : !alive ? "joueur mort"
                : inMeeting ? "réunion"
                : _localViewing ? "il regarde lui-même aux jumelles"
                : $"camp {camp} non concerné par le réglage {audience}");
            return;
        }

        var delay = Settings.BinocularsGlintDelay;
        if (!GlintTime.Seen(seenBy, Time.time, delay))
        {
            HideArrow("autre observateur, le temps repart de zéro");
            return;
        }

        var console = NearestConsole(new Vector2(view.CenterX, view.CenterY), out _);
        if (console == null)
        {
            HideGlint("console des jumelles introuvable");
            return;
        }

        GlintArrow.PointAt(console.transform.position);
        GlintLine.Show(Texts.Get(TextKeys.FungleBinocularsGlintLabel));
        if (_glintShown) return;

        _glintShown = true;
        _glintWhy = string.Empty;
        DecisionJournal.Record(
            $"Jumelles : reflet affiché pour {NameOf(local.PlayerId)} (camp {camp}, réglage {audience}) : en ({position.x:0.00} ; {position.y:0.00}), " +
            $"depuis {GlintTime.Elapsed(Time.time):0.0} s dans le cadran de {NameOf(seenBy)} (délai réglé {delay:0.0} s ; image {view}).");
    }

    private static void HideGlint(string? why)
    {
        if (!_glintShown && why != null && GlintTime.Viewer != BinocularArbiter.Nobody)
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Jumelles : pas de reflet, {GlintTime.Elapsed(Time.time):0.0} s seulement dans le cadran de {NameOf(GlintTime.Viewer)} ({why}).");
        }

        GlintTime.Reset();
        HideArrow(why);
    }

    private static void HideArrow(string? why)
    {
        GlintArrow.Hide();
        GlintLine.Hide();
        if (!_glintShown) return;

        _glintShown = false;
        if (why != null && why != _glintWhy)
        {
            _glintWhy = why;
            DecisionJournal.Record($"Jumelles : reflet retiré pour le joueur local ({why}).");
        }
    }

    private static void ShowMinigameText(string text)
    {
        var minigame = _localMinigame;
        if (minigame == null || minigame.WasCollected) return;

        if (_minigameText == null || _minigameText.WasCollected || !_minigameText)
        {
            var hud = HudManager.Instance;
            if (hud == null || hud.roomTracker == null || hud.roomTracker.text == null) return;

            _minigameText = Object.Instantiate(hud.roomTracker.text, minigame.transform);
            _minigameText.gameObject.name = "ProjetMogusBinocularsMinigameText";
            var tracker = _minigameText.GetComponent<RoomTracker>();
            if (tracker != null) Object.DestroyImmediate(tracker);

            // En haut de la fenêtre, devant elle. Réglé sans voir l'écran.
            _minigameText.transform.localPosition = new Vector3(0f, 2.45f, -10f);
            _minigameText.alignment = TextAlignmentOptions.Center;
            _minigameText.color = MessageColor;
            _minigameText.gameObject.layer = minigame.gameObject.layer;
        }

        if (!_minigameText.gameObject.activeSelf) _minigameText.gameObject.SetActive(true);
        if (_minigameText.text != text) _minigameText.text = text;
    }

    private static void HideMinigameText()
    {
        try
        {
            if (_minigameText != null && !_minigameText.WasCollected && _minigameText && _minigameText.gameObject.activeSelf)
            {
                _minigameText.gameObject.SetActive(false);
            }
        }
        catch (Exception exception)
        {
            // Texte détruit avec sa fenêtre : oublié, il sera refait à la prochaine ouverture.
            _minigameText = null;
            ProjetMogusPlugin.Logger.LogWarning($"Jumelles : message de la fenêtre déjà détruit, oublié : {exception.Message}");
        }
    }
}
