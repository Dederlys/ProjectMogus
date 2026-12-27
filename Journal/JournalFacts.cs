using System;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Misc;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace ProjetMogus.Journal;

/// <summary>
/// Chez chaque joueur : rapporte à l'hôte les faits que lui seul connaît, pour le journal de
/// partie (lot 5). L'hôte écrit les siens directement. Rien ne part si le réglage de l'hôte
/// « Journal de partie : faits des joueurs » est décoché, ni hors d'une partie. Les décisions et
/// la forme du message suivent <see cref="JournalFactRules"/>.
/// </summary>
/// <remarks>
/// Un fait ne change rien au jeu : une erreur ici est écrite une fois au journal du mod, puis ce
/// joueur ne rapporte plus rien jusqu'à la partie suivante.
/// </remarks>
public static class JournalFacts
{
    private static readonly JournalFactRules.Budget Budget = new();

    private static bool _failed;
    private static bool _overflowLogged;
    private static float _nextPoll;

    // Fenêtre du jeu ouverte par le joueur local : une tâche, ou une autre fenêtre (signes
    // vitaux, caméras, porte…), avec ce qu'il faudra redire à sa fermeture.
    private static int _windowId;
    private static bool _windowIsTask;
    private static byte _windowCode;
    private static uint _windowNumber;

    // Table d'administration ouverte par le joueur local.
    private static bool _admin;

    /// <summary>Fin de l'introduction, chez chaque joueur : ce jeu annonce à l'hôte qu'il rapporte ses faits.</summary>
    public static void Start()
    {
        Budget.Reset();
        _failed = false;
        _overflowLogged = false;
        _windowId = 0;
        _admin = false;
        // Sans ce message, la lecture du journal ne saurait pas distinguer « n'a rien ouvert »
        // de « son jeu ne rapporte rien » (réglage, téléphone où un fait ne partirait pas).
        Report(FactKind.Reporting);
    }

    /// <summary>
    /// Rapporte un fait du joueur local. Seuls les champs que cette sorte de fait porte sont
    /// envoyés (voir <see cref="JournalFactRules.FieldsOf"/>).
    /// </summary>
    public static void Report(FactKind kind, byte? target = null, byte code = 0, uint number = 0, string? text = null)
    {
        if (_failed) return;

        try
        {
            var client = AmongUsClient.Instance;
            var local = PlayerControl.LocalPlayer;
            var inGame = client != null && local != null && ShipStatus.Instance != null;
            var route = JournalFactRules.RouteOf(inGame && Enabled(), inGame, inGame && client!.AmHost);
            if (route == FactRoute.None) return;

            if (!Budget.Allows(Time.realtimeSinceStartup))
            {
                if (!_overflowLogged)
                {
                    _overflowLogged = true;
                    ProjetMogusPlugin.Logger.LogWarning(
                        $"Journal de partie : plus de {JournalFactRules.MaxFacts} faits en {JournalFactRules.WindowSeconds:0} s chez ce joueur ; « {kind} » et les suivants ne partent pas tant que le rythme ne retombe pas.");
                }

                return;
            }

            var fact = new Fact(kind, target, code, number, text ?? string.Empty);
            if (route == FactRoute.Direct) GameJournal.Fact(local, fact);
            else Rpc<JournalFactRpc>.Instance.SendTo(client!.HostId, fact);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError(
                $"Journal de partie : fait « {kind} » non rapporté à l'hôte ; ce joueur ne rapporte plus rien jusqu'à la partie suivante : {exception}");
        }
    }

    private static bool Enabled() => OptionGroupSingleton<MiscOptions>.Instance.JournalFacts;

    /// <summary>
    /// Appelé à chaque image chez tous : quatre fois par seconde, regarde si le joueur local a
    /// ouvert ou refermé une fenêtre du jeu (tâche, signes vitaux, caméras, capteurs, porte…) ou
    /// la table d'administration. Aucun patch de plus : le jeu dit lui-même quelle fenêtre est
    /// ouverte. La durée n'est pas envoyée : l'hôte date l'ouverture et la fermeture.
    /// </summary>
    public static void Tick()
    {
        if (_failed) return;

        var now = Time.realtimeSinceStartup;
        if (now < _nextPoll) return;

        _nextPoll = now + JournalFactRules.PollSeconds;
        try
        {
            if (ShipStatus.Instance == null || PlayerControl.LocalPlayer == null)
            {
                _windowId = 0;
                _admin = false;
                return;
            }

            WatchWindow();
            WatchAdmin();
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError(
                $"Journal de partie : fenêtres ouvertes non suivies ; ce joueur ne rapporte plus rien jusqu'à la partie suivante : {exception}");
        }
    }

    private static void WatchWindow()
    {
        var window = Minigame.Instance;
        var id = window != null ? window.GetInstanceID() : 0;
        if (id == _windowId) return;

        if (_windowId != 0) Report(_windowIsTask ? FactKind.TaskClosed : FactKind.WindowClosed, null, _windowCode, _windowNumber);

        _windowId = id;
        if (window == null) return;

        var task = window.MyTask;
        _windowIsTask = task != null;
        if (task != null)
        {
            // Le type de la tâche et son numéro, celui de l'évènement de tâche finie.
            _windowCode = (byte)task.TaskType;
            _windowNumber = task.Id;
            Report(FactKind.TaskOpened, null, _windowCode, _windowNumber);
            return;
        }

        var className = window.GetIl2CppType().Name;
        var kind = JournalFactRules.WindowKindOf(className);
        _windowCode = (byte)kind;
        _windowNumber = 0;
        Report(FactKind.WindowOpened, null, _windowCode, 0, kind == WindowKind.Other ? className : null);
    }

    private static void WatchAdmin()
    {
        var map = MapBehaviour.Instance;
        var overlay = map != null ? map.countOverlay : null;
        var open = map != null && map.IsOpen && overlay != null && overlay.isActiveAndEnabled;
        if (open == _admin) return;

        _admin = open;
        Report(open ? FactKind.WindowOpened : FactKind.WindowClosed, null, (byte)WindowKind.Admin);
    }
}
