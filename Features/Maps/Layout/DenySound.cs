using System;
using System.Collections;
using HarmonyLib;
using ProjetMogus.Ui;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Bruitage de refus du mod : le son que fait le jeu quand la carte est passée trop vite ou trop
/// lentement dans le lecteur (tâche « Passer la carte », demande de l'utilisateur du 9 décembre
/// 2026). Il est pris dans les fichiers du jeu, rien n'est ajouté au mod : sur les cartes qui ont
/// cette tâche, il est lu sur la carte en cours ; sur les autres, le modèle de The Skeld est
/// chargé pour le lui emprunter, comme pour <see cref="SkeldVentSprite"/>.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public static class DenySound
{
    private const float Volume = 0.8f;

    private static AudioClip? _clip;
    private static float? _lastPlayed;
    private static bool _missingLogged;
    private static bool _failed;

    public static void Postfix(ShipStatus __instance)
    {
        // Le jeu peut avoir déchargé le son depuis la partie précédente : on le reprend à chaque carte.
        _clip = null;
        _lastPlayed = null;
        _missingLogged = false;
        _failed = false;

        try
        {
            Take(__instance, "la carte en cours");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Bruitage de refus : carte en cours illisible ({exception.Message}), on essaie le modèle de The Skeld.");
        }

        if (_clip == null) Coroutines.Start(CoBorrow());
    }

    /// <summary>Joue le bruitage chez le joueur local. Sans effet si le son n'est pas disponible.</summary>
    /// <param name="why">Ce qui vient d'être refusé, pour le journal.</param>
    public static void Play(string why)
    {
        if (_failed) return;

        try
        {
            if (_clip == null)
            {
                if (_missingLogged) return;

                _missingLogged = true;
                ProjetMogusPlugin.Logger.LogWarning($"Bruitage de refus ({why}) : le son de la carte refusée n'est pas disponible, rien n'est joué.");
                return;
            }

            if (!Constants.ShouldPlaySfx() || SoundManager.Instance == null) return;

            // Des clics en rafale ne relancent pas le son à chaque fois : il bégaierait.
            var now = Time.time;
            if (!FlashRules.SoundDue(now, _lastPlayed)) return;

            _lastPlayed = now;
            SoundManager.Instance.PlaySound(_clip, false, Volume, null);
            ProjetMogusPlugin.Logger.LogInfo($"Bruitage de refus joué ({why}).");
        }
        catch (Exception exception)
        {
            // Un son manqué ne doit rien casser : une ligne, puis plus d'essai pour cette partie.
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Bruitage de refus ({why}) : son non joué : {exception}");
        }
    }

    private static IEnumerator CoBorrow()
    {
        yield return SkeldAssets.CoLoad();

        var prefab = SkeldAssets.Prefab;
        var ship = prefab != null ? prefab.GetComponent<ShipStatus>() : null;
        if (ship == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Bruitage de refus : modèle de The Skeld indisponible, le mod n'aura pas de bruitage de refus dans cette partie.");
            yield break;
        }

        try
        {
            Take(ship, "le modèle de The Skeld");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Bruitage de refus : modèle de The Skeld illisible : {exception.Message}");
        }

        if (_clip == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Bruitage de refus : tâche « Passer la carte » introuvable dans le modèle de The Skeld, pas de bruitage de refus dans cette partie.");
        }
    }

    // Le son est porté par le mini-jeu de la tâche « Passer la carte », rangé avec les tâches de la carte.
    private static void Take(ShipStatus ship, string source)
    {
        var clip = Find(ship.CommonTasks) ?? Find(ship.ShortTasks) ?? Find(ship.LongTasks);
        if (clip == null) return;

        _clip = clip;
        ProjetMogusPlugin.Logger.LogInfo($"Bruitage de refus : son « {clip.name} » de la carte refusée, pris dans {source} ({clip.length:0.00} s).");
    }

    private static AudioClip? Find(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>? tasks)
    {
        if (tasks == null) return null;

        foreach (var task in tasks)
        {
            var minigame = task != null ? task.MinigamePrefab : null;
            var card = minigame != null ? minigame.TryCast<CardSlideGame>() : null;
            if (card != null && card.DenySound != null) return card.DenySound;
        }

        return null;
    }
}
