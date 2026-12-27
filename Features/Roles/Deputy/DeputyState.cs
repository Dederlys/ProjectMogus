using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Mira;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Roles;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Deputy;

/// <summary>
/// Les menottes de l'Adjoint et sa promotion, chez tous les joueurs. Poser des menottes est
/// annoncé à tous (message Reactor) : la cible est notée « menottes en attente ». Chez la cible
/// seulement, son prochain clic sur un bouton d'action (meurtre, évent, signalement, capacité
/// du jeu de base, bouton de rôle de MiraAPI, clic sur un corps) est annulé et déclenche les
/// menottes : ces boutons restent bloqués pendant la durée réglée ; sortir d'un évent reste
/// possible. Une réunion arrête les menottes actives, la mort de la cible efface tout. Quand
/// le dernier Shérif disparaît, chaque joueur applique la même règle pour promouvoir l'Adjoint,
/// sans message réseau. Les décisions suivent <see cref="DeputyRules"/>.
/// </summary>
[HarmonyPatch]
public static class DeputyState
{
    private static readonly HudLine Line = new("ProjetMogusDeputyLine", DeputyRole.Color);

    // Chez tous : menottes déjà posées par chaque porteur, menottes en attente par cible, promus.
    private static readonly Dictionary<byte, int> Used = new();
    private static readonly Dictionary<byte, int> Pending = new();
    private static readonly HashSet<byte> Promoted = new();

    // Un Shérif a disparu depuis le début de la partie (pour la promotion « après la réunion »).
    private static bool _sheriffLost;

    // Chez le joueur local seulement : secondes de menottes actives, et promotion faite pendant
    // une réunion ou une éjection dont les boutons attendent la reprise de la manche.
    private static float _activeLeft;
    private static bool _hudDeferred;
    private static bool _blockedLogged;
    private static bool _failed;
    private static bool _interceptFailed;
    private static bool _deferredFailed;

    private static DeputyOptions Options => OptionGroupSingleton<DeputyOptions>.Instance;

    /// <summary>Vrai si ce joueur a été Adjoint puis promu Shérif dans la partie en cours.</summary>
    public static bool IsPromoted(byte playerId) => Promoted.Contains(playerId);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Used.Clear();
        Pending.Clear();
        Promoted.Clear();
        _sheriffLost = false;
        _activeLeft = 0f;
        _hudDeferred = false;
        _blockedLogged = false;
        _failed = false;
        _interceptFailed = false;
        _deferredFailed = false;
        Line.Hide();

        // MiraAPI ne fixe le nombre d'usages qu'à la création du bouton, dans le lobby : sans
        // cette remise, le compteur garderait l'ancien réglage ou la partie précédente.
        try
        {
            var cuffs = (int)Options.MaxCuffs;
            CustomButtonSingleton<DeputyCuffButton>.Instance.SetUses(cuffs);
            ProjetMogusPlugin.Logger.LogInfo($"Adjoint : {cuffs} menotte(s) pour cette partie (réglage).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : nombre de menottes non remis au réglage : {exception}");
        }
    }

    /// <summary>L'Adjoint pose des menottes à ce joueur, chez tous : une menotte de moins pour lui, une de plus en attente pour la cible.</summary>
    [MethodRpc((uint)ModRpc.DeputyCuff)]
    public static void RpcDeputyCuff(this PlayerControl deputy, byte targetId)
    {
        try
        {
            var target = GameData.Instance != null ? GameData.Instance.GetPlayerById(targetId) : null;
            var senderAlive = deputy.Data != null && !deputy.Data.IsDead && !deputy.Data.Disconnected;
            var targetAlive = target != null && !target.IsDead && !target.Disconnected;
            var hasCuffs = deputy.Data != null && DeputyRules.HasCuffs(
                DeputyRole.Is(deputy.Data),
                Promoted.Contains(deputy.PlayerId) && deputy.Data.RoleType == RoleId.GetType<SheriffRole>(),
                Options.KeepCuffs);
            var max = (int)Options.MaxCuffs;
            var left = DeputyRules.CuffsLeft(max, Used.GetValueOrDefault(deputy.PlayerId));

            var refusal = DeputyRules.RefusalOf(hasCuffs, senderAlive, targetAlive, MeetingHud.Instance != null, left);
            if (refusal != CuffRefusal.None)
            {
                // Peut arriver quand la pose croise une réunion ou une mort : chez l'Adjoint, le
                // bouton a déjà compté la menotte et lancé son délai, mais personne ne la note.
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Adjoint : menottes de {NameOf(deputy.PlayerId)} sur {NameOf(targetId)} refusées : {Explain(refusal)} " +
                    $"(menottes restantes notées : {left} sur {max}). Personne ne note cette pose.");
                return;
            }

            Used[deputy.PlayerId] = Used.GetValueOrDefault(deputy.PlayerId) + 1;
            Pending[targetId] = Pending.GetValueOrDefault(targetId) + 1;
            ProjetMogus.Journal.GameJournal.Action("cuffs_placed", deputy, targetId);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Adjoint : {NameOf(deputy.PlayerId)} menotte {NameOf(targetId)} en secret ; il lui reste {left - 1} menotte(s) sur {max}, " +
                $"{NameOf(targetId)} a {Pending[targetId]} menotte(s) en attente (elles se déclencheront à son prochain clic sur un bouton d'action).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : menottes non notées : {exception}");
        }
    }

    // ---- Blocage des clics du joueur menotté ------------------------------------------------

    /// <summary>
    /// Appelé avant chaque clic d'un bouton d'action du joueur local. Vrai si le clic doit être
    /// annulé : des menottes sont actives, ou une menotte en attente se déclenche à ce clic.
    /// </summary>
    public static bool Intercept(string button, bool usable, bool leavesVent = false)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return false;

            var pending = Pending.GetValueOrDefault(local.PlayerId);
            var inMeetingOrExile = MeetingHud.Instance != null || ExileController.Instance != null;
            var click = DeputyRules.Resolve(usable, !local.Data.IsDead, inMeetingOrExile, leavesVent, pending, _activeLeft);
            switch (click)
            {
                case CuffClick.Blocked:
                    if (!_blockedLogged)
                    {
                        _blockedLogged = true;
                        ProjetMogusPlugin.Logger.LogInfo($"Adjoint : clic sur « {button} » annulé, les menottes sont actives (encore {_activeLeft:0.#} s).");
                    }

                    return true;

                case CuffClick.Triggers:
                    var duration = Options.Duration;
                    Pending[local.PlayerId] = DeputyRules.PendingAfterTrigger(pending);
                    ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.CuffsTriggered);
                    _activeLeft = duration;
                    _blockedLogged = false;
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Adjoint : {NameOf(local.PlayerId)} clique « {button} » alors qu'il était menotté en secret : le clic est annulé et " +
                        $"les menottes se déclenchent pour {duration:0.#} s ; il lui en reste {Pending[local.PlayerId]} en attente.");
                    return true;

                default:
                    if (leavesVent && usable && (pending > 0 || _activeLeft > 0f))
                    {
                        ProjetMogusPlugin.Logger.LogInfo($"Adjoint : {NameOf(local.PlayerId)} sort de l'évent malgré ses menottes (« {button} ») : sortir reste toujours possible.");
                    }

                    return false;
            }
        }
        catch (Exception exception)
        {
            if (!_interceptFailed)
            {
                _interceptFailed = true;
                ProjetMogusPlugin.Logger.LogError($"Adjoint : contrôle des menottes impossible, le clic passe : {exception}");
            }

            return false;
        }
    }

    // Un bouton du jeu qu'on ne peut pas utiliser ne fait rien : son clic ne déclenche pas de menottes.
    private static bool Usable(ActionButton? button) =>
        button != null && button.isActiveAndEnabled && button.canInteract && !button.isCoolingDown;

    private static bool InVent()
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && local.inVent;
    }

    // Le meurtre du bouton n'est pas fait par le jeu mais par MiraAPI, dans son propre préfixe de
    // KillButton.DoClick : il tue la cible du bouton, puis renvoie faux. Renvoyer faux ici ne
    // l'arrêterait pas. On passe donc avant lui (en premier) et, quand le clic est annulé, on
    // retire la cible du bouton : MiraAPI n'a plus personne à tuer. Le jeu remet la cible à
    // l'image suivante. Sans cible (le Croque-mort qui traîne un corps, par exemple), le clic
    // ne tue pas : il ne déclenche pas de menottes.
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(KillButton), nameof(KillButton.DoClick))]
    public static bool BeforeKillClick(KillButton __instance)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            var usable = Usable(__instance) && __instance.currentTarget != null && local != null && local.CanMove;
            if (!Intercept("bouton de meurtre", usable)) return true;

            __instance.SetTarget(null);
            return false;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : bouton de meurtre non contrôlé : {exception}");
            return true;
        }
    }

    // Entrer dans un évent est bloqué ; en sortir reste toujours possible.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(VentButton), nameof(VentButton.DoClick))]
    public static bool BeforeVentClick(VentButton __instance)
    {
        try
        {
            return !Intercept("bouton d'évent", Usable(__instance), InVent());
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : bouton d'évent non contrôlé : {exception}");
            return true;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ReportButton), nameof(ReportButton.DoClick))]
    public static bool BeforeReportClick(ReportButton __instance)
    {
        try
        {
            return !Intercept("bouton de signalement", Usable(__instance));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : bouton de signalement non contrôlé : {exception}");
            return true;
        }
    }

    // Clic direct sur un corps : un signalement comme le bouton. Il ne compte que si le bouton
    // de signalement est lui-même utilisable (un corps est à portée).
    [HarmonyPrefix]
    [HarmonyPatch(typeof(DeadBody), nameof(DeadBody.OnClick))]
    public static bool BeforeBodyClick(DeadBody __instance)
    {
        try
        {
            var hud = HudManager.Instance;
            var usable = __instance != null && !__instance.Reported && hud != null && Usable(hud.ReportButton);
            return !Intercept("clic sur un corps", usable);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : clic sur un corps non contrôlé : {exception}");
            return true;
        }
    }

    // Capacités des rôles du jeu de base (Ingénieur, Métamorphe, Fantôme, Scientifique…). Dans
    // un évent, ce bouton sert à l'Ingénieur à en sortir : toujours possible.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(AbilityButton), nameof(AbilityButton.DoClick))]
    public static bool BeforeAbilityClick(AbilityButton __instance)
    {
        try
        {
            return !Intercept("bouton de capacité", Usable(__instance), InVent());
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : bouton de capacité non contrôlé : {exception}");
            return true;
        }
    }

    // ---- Ligne « Menotté », fin des menottes, boutons d'une promotion en réunion ------------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        // Hors partie (salon, écran de fin) : menottes posées, en attente ou actives, promotions et
        // boutons en attente sont oubliés tout de suite. Gardés jusqu'au départ de la carte
        // suivante, ils désignaient d'autres joueurs, les numéros étant redistribués au salon
        // (revue du 26 décembre 2026).
        if (ShipStatus.Instance == null)
        {
            if (Used.Count > 0) Used.Clear();
            if (Pending.Count > 0) Pending.Clear();
            if (Promoted.Count > 0) Promoted.Clear();
            _sheriffLost = false;
            _activeLeft = 0f;
            _hudDeferred = false;
            Line.Hide();
            return;
        }

        // Le décompte passe avant tout le reste et hors du try de l'affichage : une erreur
        // d'affichage ne doit jamais prolonger des menottes.
        if (_activeLeft > 0f)
        {
            _activeLeft = DeputyRules.SecondsAfterTick(_activeLeft, Time.deltaTime);
            if (_activeLeft <= 0f) LogCuffsEnded();
        }

        ShowDeferredHud();
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null)
            {
                Line.Hide();
                return;
            }

            if (_activeLeft > 0f && MeetingHud.Instance == null && !local.Data.IsDead)
            {
                Line.Show(TextKeys.DeputyCuffed, DeputyRules.SecondsShown(_activeLeft),
                    static (text, seconds) => text.Replace("%seconds%", seconds.ToString()));
            }
            else
            {
                Line.Hide();
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Adjoint : ligne des menottes abandonnée pour cette partie (le décompte des menottes continue) : {exception}");
        }
    }

    private static void LogCuffsEnded()
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            ProjetMogusPlugin.Logger.LogInfo($"Adjoint : les menottes de {(local != null ? NameOf(local.PlayerId) : "joueur local")} sont finies, ses boutons sont libres.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : fin des menottes non notée : {exception}");
        }
    }

    // Promotion faite pendant une réunion ou une éjection : ses boutons s'affichent une fois la
    // manche reprise, quand le jeu a lui-même réaffiché les siens.
    private static void ShowDeferredHud()
    {
        if (!_hudDeferred || _deferredFailed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var hud = HudManager.Instance;
            var data = local != null ? local.Data : null;
            var role = data != null ? data.Role : null;
            if (local == null || data == null || hud == null || role == null) return;
            if (data.IsDead)
            {
                _hudDeferred = false;
                return;
            }

            var gameHudActive = hud.UseButton != null && hud.UseButton.isActiveAndEnabled;
            if (!DeputyRules.ShowsDeferredHud(_hudDeferred, MeetingHud.Instance != null, ExileController.Instance != null, gameHudActive)) return;

            _hudDeferred = false;
            var shown = new List<string>();
            foreach (var button in CustomButtonManager.Buttons)
            {
                if (button == null || !button.Enabled(role)) continue;

                button.SetActive(true, role);
                shown.Add(button.GetType().Name);
            }

            ProjetMogusPlugin.Logger.LogInfo(
                "Adjoint : reprise de la manche après une promotion en réunion ou pendant l'éjection ; boutons affichés : " +
                (shown.Count > 0 ? string.Join(", ", shown) : "aucun") + ".");
        }
        catch (Exception exception)
        {
            _deferredFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Adjoint : boutons de la promotion non affichés à la reprise : {exception}");
        }
    }

    // ---- Mort, déconnexion et promotion -----------------------------------------------------

    // Un joueur déconnecté compte comme mort, mais le jeu ne passe pas toujours par une mort.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameData), nameof(GameData.HandleDisconnect), typeof(PlayerControl), typeof(DisconnectReasons))]
    public static void AfterDisconnect(PlayerControl player)
    {
        try
        {
            if (player == null || ShipStatus.Instance == null) return;

            Forget(player.PlayerId, "déconnexion");
            if (WasSheriff(player.PlayerId)) SheriffLost(player.PlayerId, "déconnexion");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Adjoint : déconnexion non traitée : {exception}");
        }
    }

    // La cible morte (ou partie) n'a plus de menottes, ni en attente ni actives.
    private static void Forget(byte playerId, string why)
    {
        var local = PlayerControl.LocalPlayer;
        var isLocal = local != null && local.PlayerId == playerId;
        var hadSomething = Pending.GetValueOrDefault(playerId) > 0 || (isLocal && _activeLeft > 0f);
        var (_, active) = DeputyRules.AfterReset(CuffReset.Death, Pending.GetValueOrDefault(playerId));

        Pending.Remove(playerId);
        if (isLocal)
        {
            _activeLeft = active;
            _hudDeferred = false;
        }

        if (hadSomething)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Adjoint : {NameOf(playerId)} ({why}) : ses menottes en attente et actives sont oubliées.");
        }
    }

    private static bool WasSheriff(byte playerId) => RoleMemory.RoleOf(playerId) == RoleId.GetType<SheriffRole>();

    private static void SheriffLost(byte sheriffId, string why)
    {
        _sheriffLost = true;
        var mode = Options.Promotion;
        var duringExile = ExileController.Instance != null;
        var check = DeputyRules.WhenSheriffLost(mode, duringExile);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Adjoint : le Shérif {NameOf(sheriffId)} a disparu ({why}{(duringExile ? ", pendant l'éjection" : string.Empty)}) ; réglage de promotion : {Describe(mode)}" +
            (check == PromotionCheck.None ? (mode == DeputyPromotion.AfterMeeting ? " : on attend la fin de la réunion suivante." : ".") : " : vérification maintenant."));

        if (check == PromotionCheck.Now) PromoteDeputies(sheriffId, ExiledId(), why, atMeetingEnd: false);
        else if (check == PromotionCheck.AsMeetingEnd) PromoteDeputies(sheriffId, ExiledId(), "élimination en fin de réunion", atMeetingEnd: true);
    }

    // Joueur en cours d'éjection et pas encore mort, ou -1.
    private static int ExiledId()
    {
        var exile = ExileController.Instance;
        var exiled = exile != null && exile.initData != null ? exile.initData.networkedPlayer : null;
        return exiled != null && !exiled.IsDead ? exiled.PlayerId : -1;
    }

    // Chaque joueur fait ce calcul de son côté, avec les mêmes règles : même résultat chez tous.
    private static void PromoteDeputies(int excludedId, int exiledId, string why, bool atMeetingEnd)
    {
        var mode = Options.Promotion;
        var anySheriff = AnySheriffAlive(excludedId);

        var deputies = new List<PlayerControl>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.Data != null && DeputyRole.Is(player.Data)) deputies.Add(player);
        }

        foreach (var deputy in deputies)
        {
            var beingExiled = deputy.PlayerId == exiledId;
            var alive = DeputyRules.CountsAsAlive(deputy.Data.IsDead, deputy.Data.Disconnected || deputy.PlayerId == excludedId, beingExiled);
            var promoted = Promoted.Contains(deputy.PlayerId);
            var promotes = atMeetingEnd
                ? DeputyRules.PromotesAfterMeeting(mode, _sheriffLost, alive, promoted, anySheriff)
                : DeputyRules.PromotesNow(mode, alive, promoted, anySheriff);

            if (promotes)
            {
                Promote(deputy, why, atMeetingEnd);
            }
            else
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Adjoint : {NameOf(deputy.PlayerId)} n'est pas promu ({why}) : " +
                    (beingExiled ? "il est en train d'être éjecté." : !alive ? "il est mort." : promoted ? "il l'a déjà été." : anySheriff ? "il reste un Shérif vivant." : $"réglage « {Describe(mode)} »."));
            }
        }
    }

    private static void Promote(PlayerControl deputy, string why, bool atMeetingEnd)
    {
        if (RoleManager.Instance == null) return;

        Promoted.Add(deputy.PlayerId);
        RoleManager.Instance.SetRole(deputy, RoleId.GetType<SheriffRole>());
        var role = deputy.Data != null ? deputy.Data.Role : null;
        var keeps = Options.KeepCuffs;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Adjoint : {NameOf(deputy.PlayerId)} devient Shérif ({why}, plus aucun Shérif vivant). " +
            (keeps ? "Il garde son bouton Menotter et les menottes qui lui restent." : "Il perd son bouton Menotter (réglage)."));

        NameColors.Refresh($"{NameOf(deputy.PlayerId)} devient Shérif");

        if (!deputy.AmOwner || deputy != PlayerControl.LocalPlayer) return;

        // Chez l'Adjoint : boutons du nouveau rôle affichés tout de suite hors réunion ; en
        // réunion ou pendant l'éjection, l'interface du jeu est cachée : on attend la reprise.
        var hud = HudManager.Instance;
        var showNow = DeputyRules.ShowsHudNow(MeetingHud.Instance != null || atMeetingEnd, ExileController.Instance != null);
        if (showNow)
        {
            if (hud != null && role != null) hud.SetHudActive(deputy, role, true);
        }
        else
        {
            _hudDeferred = true;
            ProjetMogusPlugin.Logger.LogInfo("Adjoint : promotion pendant une réunion ou une éjection ; les boutons du Shérif s'afficheront à la reprise de la manche.");
        }

        // Délais remis en entier, comme après une réunion.
        var reset = new List<string>();
        foreach (var button in CustomButtonManager.Buttons)
        {
            if (button == null || role == null || !button.Enabled(role)) continue;

            button.ResetCooldownAndOrEffect();
            reset.Add($"{button.GetType().Name} ({button.Cooldown:0.#} s)");
        }

        ProjetMogusPlugin.Logger.LogInfo(
            "Adjoint : boutons du Shérif remis en délai entier : " + (reset.Count > 0 ? string.Join(", ", reset) : "aucun") + ".");
    }

    // Aucun Shérif vivant, hors ce joueur (qui vient de disparaître et peut ne pas encore être marqué mort).
    private static bool AnySheriffAlive(int excludedId)
    {
        var sheriff = RoleId.GetType<SheriffRole>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null || player.PlayerId == excludedId) continue;
            if (!player.Data.IsDead && !player.Data.Disconnected && player.Data.RoleType == sheriff) return true;
        }

        return false;
    }

    private static string Explain(CuffRefusal refusal) => refusal switch
    {
        CuffRefusal.NoCuffButton => "l'expéditeur n'a pas le bouton Menotter (ni Adjoint, ni Shérif promu qui garde ses menottes)",
        CuffRefusal.SenderDead => "l'expéditeur est mort ou parti",
        CuffRefusal.TargetGone => "la cible est morte, partie ou inconnue",
        CuffRefusal.Meeting => "une réunion a commencé avant l'arrivée du message",
        CuffRefusal.NoCuffsLeft => "il n'a plus de menottes",
        _ => "raison inconnue",
    };

    private static string Describe(DeputyPromotion mode) => mode switch
    {
        DeputyPromotion.Immediately => "tout de suite",
        DeputyPromotion.AfterMeeting => "après la réunion suivante",
        _ => "jamais",
    };

    private static string NameOf(int playerId)
    {
        var info = GameData.Instance != null && playerId >= 0 ? GameData.Instance.GetPlayerById((byte)playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Boutons de rôle de MiraAPI : il annonce chaque clic, comme chaque appui sur la touche, par
        // un événement annulable, avant de compter l'utilisation et de lancer le délai. L'annuler ne
        // consomme donc ni l'un ni l'autre.
        [RegisterEvent]
        public static void OnModButtonClick(MiraButtonClickEvent e)
        {
            try
            {
                var button = e.Button;
                if (button == null || e.IsCancelled) return;
                if (Intercept($"bouton « {button.GetType().Name} »", button.CanClick())) e.Cancel();
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Adjoint : bouton de rôle non contrôlé : {exception}");
            }
        }

        // Une réunion libère le joueur menotté ; les menottes en attente restent pour la manche suivante.
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e)
        {
            try
            {
                var local = PlayerControl.LocalPlayer;
                if (local == null) return;

                var (pending, active) = DeputyRules.AfterReset(CuffReset.MeetingStart, Pending.GetValueOrDefault(local.PlayerId));
                if (_activeLeft > 0f)
                {
                    ProjetMogusPlugin.Logger.LogInfo($"Adjoint : la réunion met fin aux menottes actives de {NameOf(local.PlayerId)} ({_activeLeft:0.#} s restantes) ; {pending} menotte(s) en attente restent pour la manche suivante.");
                }

                _activeLeft = active;
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Adjoint : menottes non arrêtées à la réunion : {exception}");
            }
        }

        [RegisterEvent]
        public static void OnPlayerDeath(PlayerDeathEvent e)
        {
            try
            {
                var dead = e.Player;
                if (dead == null) return;

                Forget(dead.PlayerId, "mort");
                if (WasSheriff(dead.PlayerId)) SheriffLost(dead.PlayerId, "mort");
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Adjoint : mort non traitée : {exception}");
            }
        }

        // Fin de réunion (début de l'éjection) : promotion « après la réunion suivante ». Le joueur
        // éjecté est encore vivant à ce moment : il ne compte pas.
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e)
        {
            try
            {
                if (!_sheriffLost) return;

                var meeting = e.MeetingHud;
                var exiledInfo = meeting != null ? meeting.exiledPlayer : null;
                var exiled = exiledInfo != null ? exiledInfo.PlayerId : ExiledId();
                PromoteDeputies(-1, exiled, "fin de réunion", atMeetingEnd: true);
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Adjoint : promotion de fin de réunion non faite : {exception}");
            }
        }
    }
}
