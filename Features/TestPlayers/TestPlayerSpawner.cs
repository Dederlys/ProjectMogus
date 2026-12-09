using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using MiraAPI.GameOptions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Crée les joueurs de test côté hôte, avec la même séquence que les mannequins du mode
/// Entraînement : ils sont inscrits dans GameData, donc comptent pour le minimum de joueurs,
/// reçoivent un rôle et des tâches, et votent seuls en réunion.
/// </summary>
/// <remarks>
/// Parties locales uniquement : faire apparaître de faux joueurs sur les serveurs officiels
/// exposerait le compte de l'hôte à l'anti-triche.
/// Dans le lobby, leur nombre suit toujours le réglage, à la hausse comme à la baisse.
/// </remarks>
public static class TestPlayerSpawner
{
    // Identifiant de propriétaire que le jeu donne à ses propres mannequins.
    private const int DummyOwnerId = -2;
    private const float CheckInterval = 0.25f;
    private const float DelayBetweenChanges = 0.5f;

    private static float _nextCheckTime;
    private static int _lastWanted = -1;

    /// <summary>Vrai si le joueur local héberge une partie locale (jamais vrai en ligne).</summary>
    public static bool IsLocalHost
    {
        get
        {
            var client = AmongUsClient.Instance;
            return client != null && client.AmHost && client.NetworkMode == NetworkModes.LocalGame;
        }
    }

    /// <summary>
    /// Appelé à chaque image dans le lobby : ajoute ou retire un joueur de test à la fois
    /// jusqu'à ce que leur nombre soit exactement celui du réglage.
    /// </summary>
    public static void Reconcile(GameStartManager manager)
    {
        if (Time.time < _nextCheckTime) return;
        _nextCheckTime = Time.time + CheckInterval;

        if (!IsLocalHost) return;
        if (manager.startState != GameStartManager.StartingStates.NotStarting) return;
        if (LobbyBehaviour.Instance == null || GameData.Instance == null) return;

        var wanted = (int)MathF.Round(OptionGroupSingleton<TestPlayerOptions>.Instance.Count);
        if (wanted != _lastWanted)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Joueurs de test demandés : {_lastWanted} -> {wanted}.");
            _lastWanted = wanted;
        }

        var testPlayers = FindTestPlayers();
        if (testPlayers.Count == wanted) return;

        // Tant que l'hôte n'a pas de nom, le jeu n'a pas fini de l'installer dans le lobby.
        var host = PlayerControl.LocalPlayer;
        if (host == null || host.Data == null || string.IsNullOrEmpty(host.Data.PlayerName)) return;

        _nextCheckTime = Time.time + DelayBetweenChanges;
        try
        {
            if (testPlayers.Count > wanted)
            {
                Remove(testPlayers[^1]);
                return;
            }

            var options = GameOptionsManager.Instance?.CurrentGameOptions;
            if (options != null && GameData.Instance.PlayerCount >= options.MaxPlayers) return;

            Spawn(testPlayers.Count, host);
        }
        catch (Exception exception)
        {
            // Sans cette pause, un échec se répéterait plusieurs fois par seconde.
            _nextCheckTime = Time.time + 10f;
            ProjetMogusPlugin.Logger.LogError($"Impossible d'ajuster les joueurs de test : {exception}");
        }
    }

    /// <summary>
    /// Place les joueurs de test comme le jeu place les vrais joueurs : au point d'apparition de
    /// la carte au début de la partie, autour du point de réunion à chaque réunion. Le jeu ne
    /// le fait pas pour eux : ils n'ont pas de client, et il laisse ses mannequins où ils sont.
    /// </summary>
    /// <param name="meeting">Vrai pour une réunion (demande de l'utilisateur du 9 décembre 2026 :
    /// restés au point d'apparition, ils rendaient invérifiable ce qui se passe à la sortie d'une réunion).</param>
    public static void PlaceOnMap(bool meeting)
    {
        if (!IsLocalHost || ShipStatus.Instance == null || GameData.Instance == null) return;

        try
        {
            var playerCount = GameData.Instance.PlayerCount;
            var placed = 0;
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == null || !player.isDummy) continue;

                ShipStatus.Instance.SpawnPlayer(player, playerCount, !meeting);
                placed++;
            }

            if (meeting && placed > 0)
            {
                ProjetMogusPlugin.Logger.LogInfo($"Joueurs de test : {placed} replacé(s) autour du point de réunion, comme les vrais joueurs.");
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Impossible de placer les joueurs de test sur la carte : {exception}");
        }
    }

    /// <summary>Vrai si au moins un joueur de test est présent (lobby ou partie).</summary>
    public static bool HasTestPlayers()
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.isDummy) return true;
        }

        return false;
    }

    /// <summary>
    /// Joueur de test n° <paramref name="number"/> (1 pour le plus ancien, « Test 1 »), ou nul
    /// s'il n'y en a pas autant.
    /// </summary>
    public static PlayerControl? TestPlayerNumber(int number)
    {
        var found = FindTestPlayers();
        return number >= 1 && number <= found.Count ? found[number - 1] : null;
    }

    /// <summary>Joueurs de test présents, du plus ancien au plus récent.</summary>
    private static List<PlayerControl> FindTestPlayers()
    {
        var found = new List<PlayerControl>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.isDummy) found.Add(player);
        }

        found.Sort((a, b) => a.PlayerId.CompareTo(b.PlayerId));
        return found;
    }

    private static void Remove(PlayerControl player)
    {
        var id = player.PlayerId;
        var info = player.Data;

        // RemovePlayer retire la fiche de la liste des joueurs. Selon la version du jeu il la
        // détruit aussi ou non : on ne le refait que si elle est encore enregistrée sur le réseau.
        GameData.Instance.RemovePlayer(id);
        if (info != null)
        {
            if (IsSpawned(info)) info.Despawn();
            Object.Destroy(info.gameObject);
        }

        if (IsSpawned(player)) player.Despawn();
        Object.Destroy(player.gameObject);

        ProjetMogusPlugin.Logger.LogInfo(
            $"Joueur de test retiré (id {id}) : {GameData.Instance.PlayerCount} joueurs dans le lobby.");
    }

    // NetId vaut 0 avant l'apparition sur le réseau et uint.MaxValue une fois l'objet retiré.
    private static bool IsSpawned(InnerNetObject netObject) =>
        netObject.NetId != 0 && netObject.NetId != uint.MaxValue;

    private static void Spawn(int index, PlayerControl host)
    {
        var id = GameData.Instance.GetAvailableId();
        if (id < 0) return;

        // À choisir avant AddDummy : la fiche du nouveau joueur occuperait sinon une couleur.
        var color = PickFreeColor();
        var client = AmongUsClient.Instance;

        var player = Object.Instantiate(client.PlayerPrefab);
        player.PlayerId = (byte)id;
        var info = GameData.Instance.AddDummy(player);
        if (info.NetId == 0) client.Spawn(info, DummyOwnerId, SpawnFlags.None);
        client.Spawn(player, DummyOwnerId, SpawnFlags.None);

        player.isDummy = true;
        player.transform.position = LobbyPosition(index, host);
        player.GetComponent<DummyBehaviour>().enabled = true;
        player.NetTransform.enabled = false;
        player.RpcSetName($"Test {index + 1}");
        player.RpcSetColor((byte)color);
        // Une fiche sans cosmétiques reste « incomplète » : le jeu déconnecte alors l'hôte
        // (« Timeout while waiting for other player data ») et plante au lancement dans
        // CosmeticsCache.ClearUnusedCosmetics. On déclare donc explicitement « rien porté ».
        player.RpcSetHat(HatData.EmptyId);
        player.RpcSetSkin(SkinData.EmptyId);
        player.RpcSetVisor(VisorData.EmptyId);
        player.RpcSetPet(PetData.EmptyId);
        player.RpcSetNamePlate(NamePlateData.EmptyId);
        player.RpcSetLevel(1);
        info.RpcSetTasks(new Il2CppStructArray<byte>(0));

        ProjetMogusPlugin.Logger.LogInfo(
            $"Joueur de test ajouté (id {id}) : {GameData.Instance.PlayerCount} joueurs dans le lobby.");
        if (info.IsIncomplete)
        {
            ProjetMogusPlugin.Logger.LogWarning(
                $"La fiche du joueur de test {id} est encore incomplète : {info.DefaultOutfit.ToString()}");
        }
    }

    // En ligne à droite de l'hôte, pour qu'ils ne soient pas empilés.
    private static Vector3 LobbyPosition(int index, PlayerControl host) =>
        host.transform.position + new Vector3(0.9f * (index + 1), 0f, 0f);

    private static int PickFreeColor()
    {
        var colorCount = Palette.PlayerColors.Length;
        for (var color = 0; color < colorCount; color++)
        {
            if (!IsColorTaken(color)) return color;
        }

        return 0;
    }

    private static bool IsColorTaken(int color)
    {
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info != null && info.DefaultOutfit.ColorId == color) return true;
        }

        return false;
    }
}
