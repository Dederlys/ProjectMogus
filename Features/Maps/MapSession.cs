using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using MiraAPI.GameOptions;
using ProjetMogus.Journal;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Déroulé côté hôte : au début du compte à rebours, tirage de la carte et application
/// de ses réglages ; de retour dans le lobby (partie finie ou compte à rebours annulé),
/// remise des réglages du lobby.
/// </summary>
public static class MapSession
{
    private static OptionsSnapshot? _pendingRestore;
    private static bool _countdownHandled;
    private static int? _lastPlayedMapId;

    /// <summary>Vrai s'il reste quelque chose à faire quand le lobby est au repos.</summary>
    public static bool HasLobbyWork => _countdownHandled || _pendingRestore != null;

    public static void OnCountdownStarted()
    {
        // BeginGame et ReallyBegin peuvent tous deux signaler le même compte à rebours.
        if (_countdownHandled) return;
        _countdownHandled = true;

        var options = GameOptionsManager.Instance?.CurrentGameOptions;
        if (options == null) return;
        if (options.GameMode is not (GameModes.Normal or GameModes.NormalFools)) return;

        // Un instantané resté en attente contient les vraies valeurs du lobby : on le complète
        // plutôt que de le remplacer, sinon on retiendrait des valeurs déjà modifiées.
        var snapshot = _pendingRestore ?? new OptionsSnapshot();

        var rotation = OptionGroupSingleton<MapRotationOptions>.Instance;
        if (rotation.Enabled)
        {
            var weights = rotation.GetWeights();
            var candidates = MapPicker.GetCandidates(weights, _lastPlayedMapId, rotation.AvoidRepeat, out var excluded);
            var picked = MapPicker.PickAmong(candidates, Random.Shared);

            // Tout ce qui a servi au tirage, pour pouvoir le vérifier après coup dans le journal.
            DecisionJournal.Record(
                "Tirage de la carte :\n" +
                $"  chances réglées : {DescribeWeights(weights)}\n" +
                $"  carte du lobby : {(MapNames)options.MapId} (n'entre pas dans le tirage)\n" +
                $"  carte de la partie précédente : {DescribeMap(_lastPlayedMapId)}\n" +
                $"  anti-répétition : {(rotation.AvoidRepeat ? "oui" : "non")}, carte écartée : {DescribeMap(excluded)}\n" +
                $"  chances réelles de ce tirage : {DescribeShares(candidates)}\n" +
                $"  carte tirée : {DescribeMap(picked)}\n" +
                $"  contrôle : {DescribeSimulation(weights, _lastPlayedMapId, rotation.AvoidRepeat)}");

            if (picked.HasValue)
            {
                snapshot.SetByte(options, ByteOptionNames.MapId, (byte)picked.Value);
            }
            else
            {
                ProjetMogusPlugin.Logger.LogWarning("Rotation activée mais toutes les chances sont à 0 : carte du lobby conservée.");
            }
        }

        var settings = MapSettingsRegistry.Find(options.MapId);
        if (settings != null)
        {
            MapSettingsApplier.Apply(settings, options, snapshot);
        }

        if (!snapshot.HasChanges) return;

        _pendingRestore = snapshot;
        SyncOptions();
    }

    /// <summary>Appelé quand la carte se met en place : retient la carte réellement jouée.</summary>
    public static void OnGameStarted()
    {
        var options = GameOptionsManager.Instance?.CurrentGameOptions;
        if (options == null) return;

        _lastPlayedMapId = options.MapId;
        DecisionJournal.Record($"Carte jouée : {(MapNames)options.MapId}.");
    }

    /// <summary>Appelé tant que l'hôte est dans le lobby sans compte à rebours.</summary>
    public static void OnLobbyIdle()
    {
        _countdownHandled = false;
        if (_pendingRestore == null) return;

        var options = GameOptionsManager.Instance?.CurrentGameOptions;
        if (options == null || GameManager.Instance == null) return;

        _pendingRestore.Restore(options);
        _pendingRestore = null;
        SyncOptions();
        ProjetMogusPlugin.Logger.LogInfo("Réglages du lobby remis en place.");
    }

    private static string DescribeMap(int? mapId) => mapId.HasValue ? ((MapNames)mapId.Value).ToString() : "aucune";

    private static string DescribeWeights(IReadOnlyList<(int MapId, float Weight)> weights)
    {
        var parts = new List<string>();
        var total = 0f;
        foreach (var (mapId, weight) in weights)
        {
            parts.Add($"{(MapNames)mapId} {weight:0.#}");
            total += weight;
        }

        return $"{string.Join(", ", parts)} (total {total:0.#})";
    }

    /// <summary>Part réelle de chaque carte candidate, une fois les chances ramenées à 100.</summary>
    private static string DescribeShares(IReadOnlyList<(int MapId, float Weight)> candidates)
    {
        if (candidates.Count == 0) return "aucune carte possible";

        var total = 0f;
        foreach (var (_, weight) in candidates) total += weight;

        var parts = new List<string>();
        foreach (var (mapId, weight) in candidates)
        {
            parts.Add($"{(MapNames)mapId} {weight / total * 100f:0.#} %");
        }

        return string.Join(", ", parts);
    }

    /// <summary>
    /// Diagnostic temporaire (doute sur l'anti-répétition, décembre 2026) : rejoue 10 000 fois
    /// ce même tirage dans le jeu, avec les mêmes réglages, et donne la part de chaque carte.
    /// Elle doit coller aux « chances réelles » ; à retirer une fois le doute levé.
    /// </summary>
    private static string DescribeSimulation(
        IReadOnlyList<(int MapId, float Weight)> weights, int? lastMapId, bool avoidRepeat)
    {
        const int Runs = 10_000;
        var counts = new SortedDictionary<int, int>();
        for (var i = 0; i < Runs; i++)
        {
            var picked = MapPicker.Pick(weights, lastMapId, avoidRepeat, Random.Shared);
            if (!picked.HasValue) return "aucune carte possible";
            counts[picked.Value] = counts.GetValueOrDefault(picked.Value) + 1;
        }

        var parts = new List<string>();
        foreach (var (mapId, count) in counts)
        {
            parts.Add($"{(MapNames)mapId} {count * 100f / Runs:0.#} %");
        }

        return $"sur {Runs} tirages identiques rejoués : {string.Join(", ", parts)}";
    }

    private static void SyncOptions()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LogicOptions.SyncOptions();
        }
    }
}
