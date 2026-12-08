using System.Collections.Generic;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Corps présents sur la carte, relevés quatre fois par seconde au plus et partagés par les rôles
/// qui les suivent à chaque image (Vautour, Croque-mort, Traqueur) : chercher dans toute la scène
/// à chaque image coûterait cher, surtout sur téléphone.
/// </summary>
public static class Corpses
{
    private const float RefreshSeconds = 0.25f;

    private static readonly List<DeadBody> Bodies = new();
    private static float _nextSearch;

    /// <summary>Les corps du dernier relevé ; l'un d'eux peut avoir disparu depuis (à comparer à null).</summary>
    public static List<DeadBody> Current()
    {
        if (Time.time < _nextSearch) return Bodies;

        _nextSearch = Time.time + RefreshSeconds;
        Bodies.Clear();
        foreach (var body in Object.FindObjectsOfType<DeadBody>())
        {
            if (body != null) Bodies.Add(body);
        }

        return Bodies;
    }

    /// <summary>Nouvelle partie, ou corps retiré par le mod : le prochain appel refait le relevé.</summary>
    public static void Forget()
    {
        Bodies.Clear();
        _nextSearch = 0f;
    }
}
