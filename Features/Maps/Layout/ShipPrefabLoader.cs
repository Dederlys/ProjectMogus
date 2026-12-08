using System;
using System.Collections;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Modèle d'une carte du jeu, chargé à la demande pour lui emprunter des objets ou des images
/// absents de la carte en cours. Le jeu ne charge une carte que lorsqu'on y joue : il faut donc
/// demander ce chargement, qui prend un instant, et attendre qu'il aboutisse. Une fois chargé,
/// le modèle est gardé tant que le jeu ne le décharge pas.
/// </summary>
internal sealed class ShipPrefabLoader
{
    private const float TimeoutSeconds = 20f;

    private readonly MapNames _map;
    private readonly string _label;
    private GameObject? _prefab;
    private bool _loading;
    // Vrai si c'est ce chargeur qui a demandé le modèle au jeu : lui seul peut alors le rendre.
    private bool _ours;

    /// <param name="label">Nom de la carte pour le journal, par exemple « Polus ».</param>
    public ShipPrefabLoader(MapNames map, string label)
    {
        _map = map;
        _label = label;
    }

    /// <summary>Le modèle de la carte, ou null tant qu'il n'est pas chargé.</summary>
    public GameObject? Prefab => _prefab;

    /// <summary>Charge le modèle s'il ne l'est pas déjà. À lancer comme coroutine.</summary>
    public IEnumerator CoLoad()
    {
        if (_prefab != null) yield break;

        // Un autre appel est déjà en train de charger : on attend son résultat.
        while (_loading) yield return null;
        if (_prefab != null) yield break;

        _loading = true;
        var started = Time.realtimeSinceStartup;
        var requested = Request();

        while (requested && !IsDone())
        {
            if (Time.realtimeSinceStartup - started > TimeoutSeconds)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Modèle de {_label} : chargement abandonné après {TimeoutSeconds:0} s.");
                break;
            }

            yield return null;
        }

        if (requested) Collect(Time.realtimeSinceStartup - started);
        _loading = false;
    }

    /// <summary>
    /// Rend le modèle au jeu, qui peut libérer sa mémoire ; il sera rechargé à la prochaine demande.
    /// Seulement quand plus rien ne se sert de ses objets ni de ses images.
    /// </summary>
    public void Release()
    {
        if (_loading || !_ours) return;

        _ours = false;
        _prefab = null;
        try
        {
            var reference = Reference();
            if (reference != null && reference.IsValid()) reference.ReleaseAsset();
            ProjetMogusPlugin.Logger.LogInfo($"Modèle de {_label} rendu au jeu.");
        }
        catch (Exception e)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Modèle de {_label} : non rendu, il reste en mémoire : {e.Message}");
        }
    }

    private UnityEngine.AddressableAssets.AssetReference? Reference()
    {
        var client = AmongUsClient.Instance;
        var index = (int)_map;
        if (client == null || client.ShipPrefabs == null || client.ShipPrefabs.Count <= index) return null;
        return client.ShipPrefabs[index];
    }

    /// <summary>Demande le chargement au jeu ; faux si la demande n'a pas pu partir.</summary>
    private bool Request()
    {
        try
        {
            var reference = Reference();
            if (reference == null)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Modèle de {_label} : introuvable dans la liste des cartes du jeu.");
                return false;
            }

            // Déjà demandé par le jeu ou par un autre mod : on se contente d'attendre.
            if (!reference.IsValid())
            {
                reference.LoadAssetAsync<GameObject>();
                _ours = true;
            }

            return true;
        }
        catch (Exception e)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Modèle de {_label} : demande de chargement refusée : {e.Message}");
            return false;
        }
    }

    private bool IsDone()
    {
        try
        {
            var reference = Reference();
            return reference == null || !reference.IsValid() || reference.OperationHandle.IsDone;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private void Collect(float seconds)
    {
        try
        {
            var asset = Reference()?.Asset;
            _prefab = asset == null ? null : asset.TryCast<GameObject>();
            if (_prefab == null)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Modèle de {_label} : chargement terminé sans résultat.");
                return;
            }

            ProjetMogusPlugin.Logger.LogInfo($"Modèle de {_label} chargé en {seconds:0.0} s.");
        }
        catch (Exception e)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Modèle de {_label} : résultat illisible : {e.Message}");
        }
    }
}
