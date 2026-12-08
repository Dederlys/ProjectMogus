using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.GameOptions;
using MiraAPI.Utilities.Assets;
using MiraAPI.Voting;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Swapper;

/// <summary>
/// L'Échangeur en réunion. Chez lui : une case à cocher à côté de chaque joueur vivant ; quand
/// deux sont cochées, un bouton « confirmer » (coche verte) apparaît à côté de chacune. Tant
/// qu'il n'a pas confirmé, il peut changer son choix et rien ne part chez les autres ; quand il
/// confirme, le choix part chez tous (message Reactor), un échange est dépensé et plus rien ne
/// se modifie. Chez l'hôte, au décompte : les votes contre l'un vont à l'autre (appelé par
/// <c>MayorVoteEvents</c>, entre le vote double du Maire et le Départage), puis l'échange
/// appliqué est annoncé à tous : les deux cartes glissent l'une à la place de l'autre pendant que
/// les votes tombent. Hors réunion : pas de bouton d'urgence (réglage), pas de
/// réparation des lumières ni des communications.
/// Les décisions suivent <see cref="SwapperRules"/>.
/// </summary>
[HarmonyPatch]
public static class SwapperState
{
    private const string ButtonName = "ProjetMogusSwapButton";
    private const string ConfirmName = "ProjetMogusSwapConfirm";

    // Dans la case d'un joueur : la case à cocher sur son portrait, « confirmer » au bord gauche.
    private static readonly Vector3 CheckPosition = new(-0.95f, 0.03f, -1.3f);
    private static readonly Vector3 ConfirmPosition = new(-1.38f, 0.03f, -1.3f);

    // Pendant le glissement : cartes devant les autres, un peu plus grandes à mi-trajet.
    private const float SlideDepth = -1.5f;
    private const float SlideGrowth = 0.1f;

    private static readonly LoadableAsset<Sprite> SwapIcon =
        new LoadableResourceAsset("ProjetMogus.Resources.Echanger.png", typeof(SwapperState).Assembly);

    private static readonly Color Idle = Color.white;
    private static readonly Color Selected = new Color32(255, 221, 0, 255);
    private static readonly Color Confirmed = new Color32(0, 221, 80, 255);

    private static readonly HudLine Line = new("ProjetMogusSwapperLine", SwapperRole.Color);
    private static readonly Dictionary<byte, (GameObject Button, SpriteRenderer? Renderer)> Buttons = new();
    private static readonly Dictionary<byte, GameObject> Confirms = new();

    // Échange confirmé, connu de tous pour la réunion en cours, et échanges déjà dépensés dans la partie.
    private static byte _first = SwapperRules.None;
    private static byte _second = SwapperRules.None;
    private static byte _swapper = SwapperRules.None;
    private static int _spent;

    // Chez l'Échangeur : cases cochées, et vrai une fois l'échange confirmé (plus modifiable).
    private static byte _pickFirst = SwapperRules.None;
    private static byte _pickSecond = SwapperRules.None;
    private static bool _confirmed;

    private static float _nextRefresh;
    private static bool _failed;
    private static bool _lineFailed;
    private static bool _meetingLockLogged;
    private static bool _repairLockLogged;

    private static SwapperOptions Options => OptionGroupSingleton<SwapperOptions>.Instance;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _spent = 0;
        _failed = false;
        _lineFailed = false;
        _meetingLockLogged = false;
        _repairLockLogged = false;
        ResetMeeting();
    }

    private static void ResetMeeting()
    {
        _first = _second = _swapper = SwapperRules.None;
        _pickFirst = _pickSecond = SwapperRules.None;
        _confirmed = false;
        _nextRefresh = 0f;
        _failed = false;
        Buttons.Clear();
        Confirms.Clear();
    }

    // --- Cases à cocher, chez l'Échangeur seul -------------------------------------------------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterMeetingStart(MeetingHud __instance)
    {
        ResetMeeting();

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.IsDead || !SwapperRole.Is(local.Data)) return;

            foreach (var area in __instance.playerStates)
            {
                if (area == null) continue;

                byte id = area.PlayerId;
                var info = InfoOf(id);
                if (info == null || info.IsDead || info.Disconnected) continue;
                if (id == local.PlayerId && Options.OnlySwapOthers) continue;

                var button = MakeButton(area, ButtonName, SwapIcon.LoadAsset(), CheckPosition, () => Click(id));
                if (!button.HasValue) continue;

                Buttons[id] = button.Value;

                // « Confirmer » : la coche verte du jeu, ou à défaut notre icône teintée en vert.
                var check = ConfirmSpriteOf(area);
                var confirm = MakeButton(area, ConfirmName, check != null ? check : SwapIcon.LoadAsset(), ConfirmPosition, ClickConfirm);
                if (!confirm.HasValue) continue;

                if (check == null && confirm.Value.Renderer != null) confirm.Value.Renderer.color = Confirmed;
                Confirms[id] = confirm.Value.Button;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Échangeur : réunion ouverte, {Buttons.Count} case(s) et {Confirms.Count} bouton(s) « confirmer » posés ; {ChargesOf(local.Data)} échange(s) disponible(s)" +
                (Options.OnlySwapOthers ? ", ne peut pas s'échanger lui-même (réglage)." : "."));
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Échangeur : cases non posées : {exception}");
        }
    }

    // Copie du bouton « annuler » de la case du joueur, avec cette icône, à cet endroit de la case.
    private static (GameObject Button, SpriteRenderer? Renderer)? MakeButton(PlayerVoteArea area, string name, Sprite icon, Vector3 position, Action onClick)
    {
        if (area.CancelButton == null) return null;

        var button = Object.Instantiate(area.CancelButton.gameObject, area.transform);
        button.name = name;
        button.transform.localPosition = position;

        var renderer = button.GetComponent<SpriteRenderer>();
        if (renderer != null && icon != null) renderer.sprite = icon;

        var passive = button.GetComponent<PassiveButton>();
        if (passive == null)
        {
            Object.Destroy(button);
            return null;
        }

        // Événement neuf : la copie ne garde aucune action du bouton d'origine (annuler le vote).
        passive.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        passive.OnClick.AddListener((UnityEngine.Events.UnityAction)onClick);
        button.SetActive(false);
        return (button, renderer);
    }

    // Image de la coche verte « confirmer le vote » du jeu, lue sur la case de ce joueur.
    private static Sprite? ConfirmSpriteOf(PlayerVoteArea area)
    {
        if (area.ConfirmButton == null) return null;

        var renderer = area.ConfirmButton.GetComponentInChildren<SpriteRenderer>(true);
        return renderer != null ? renderer.sprite : null;
    }

    // Les cases ne se montrent que quand l'Échangeur peut s'en servir ; une case cochée dont le
    // joueur vient de mourir (devinette) est décochée.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    public static void AfterMeetingUpdate(MeetingHud __instance)
    {
        if (_failed || Buttons.Count == 0 || Time.time < _nextRefresh) return;

        _nextRefresh = Time.time + 0.25f;
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return;

            var alive = !local.Data.IsDead && SwapperRole.Is(local.Data);
            var charges = ChargesOf(local.Data);
            var open = VotingOpen(__instance);

            if (!_confirmed && open)
            {
                var before = (_pickFirst, _pickSecond);
                if (_pickFirst != SwapperRules.None && !IsAlive(_pickFirst)) (_pickFirst, _pickSecond) = SwapperRules.Toggle(_pickFirst, _pickSecond, _pickFirst);
                if (_pickSecond != SwapperRules.None && !IsAlive(_pickSecond)) (_pickFirst, _pickSecond) = SwapperRules.Toggle(_pickFirst, _pickSecond, _pickSecond);
                if (before != (_pickFirst, _pickSecond))
                {
                    ProjetMogusPlugin.Logger.LogInfo("Échangeur : un joueur coché est mort pendant la réunion, avant la confirmation ; sa case est décochée.");
                }
            }

            // Après la confirmation, seules les deux cases de l'échange restent, en vert.
            foreach (var pair in Buttons)
            {
                var (button, renderer) = pair.Value;
                if (button == null) continue;

                var picked = pair.Key == _pickFirst || pair.Key == _pickSecond;
                var show = _confirmed
                    ? picked
                    : SwapperRules.CanSelect(alive, charges, open, IsAlive(pair.Key), pair.Key == local.PlayerId, Options.OnlySwapOthers, _confirmed);
                if (button.activeSelf != show) button.SetActive(show);
                if (renderer != null) renderer.color = !picked ? Idle : (_confirmed ? Confirmed : Selected);
            }

            // « Confirmer » : à côté des deux cases cochées, tant que la confirmation est possible.
            var canConfirm = SwapperRules.CanConfirm(alive, charges, open, _confirmed, _pickFirst, _pickSecond, IsAlive(_pickFirst), IsAlive(_pickSecond));
            foreach (var pair in Confirms)
            {
                if (pair.Value == null) continue;

                var show = canConfirm && (pair.Key == _pickFirst || pair.Key == _pickSecond);
                if (pair.Value.activeSelf != show) pair.Value.SetActive(show);
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Échangeur : cases abandonnées pour cette réunion : {exception}");
        }
    }

    private static void Click(byte targetId)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            var meeting = MeetingHud.Instance;
            if (local == null || local.Data == null || meeting == null) return;

            var alive = !local.Data.IsDead && SwapperRole.Is(local.Data);
            if (!SwapperRules.CanSelect(alive, ChargesOf(local.Data), VotingOpen(meeting), IsAlive(targetId), targetId == local.PlayerId, Options.OnlySwapOthers, _confirmed))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Échangeur : clic sur {NameOf(targetId)} ignoré (échange déjà confirmé, vote dépouillé, plus d'échange, cible ou Échangeur mort).");
                return;
            }

            var before = (_pickFirst, _pickSecond);
            (_pickFirst, _pickSecond) = SwapperRules.Toggle(_pickFirst, _pickSecond, targetId);
            _nextRefresh = 0f;
            if (before == (_pickFirst, _pickSecond))
            {
                ProjetMogusPlugin.Logger.LogInfo($"Échangeur : deux joueurs sont déjà cochés ; clic sur {NameOf(targetId)} ignoré (en décocher un d'abord).");
                return;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Échangeur : clic sur {NameOf(targetId)} ; cochés maintenant : {Describe(_pickFirst)} et {Describe(_pickSecond)}" +
                (SwapperRules.IsComplete(_pickFirst, _pickSecond) ? " ; il reste à confirmer (rien n'est encore annoncé aux autres)." : "."));
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Échangeur : clic non pris en compte : {exception}");
        }
    }

    // Clic sur « confirmer » : l'échange part chez tous, il n'est plus modifiable.
    private static void ClickConfirm()
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            var meeting = MeetingHud.Instance;
            if (local == null || local.Data == null || meeting == null) return;

            var alive = !local.Data.IsDead && SwapperRole.Is(local.Data);
            if (!SwapperRules.CanConfirm(alive, ChargesOf(local.Data), VotingOpen(meeting), _confirmed, _pickFirst, _pickSecond, IsAlive(_pickFirst), IsAlive(_pickSecond)))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    "Échangeur : clic sur « confirmer » ignoré (déjà confirmé, vote dépouillé, plus d'échange, deux joueurs vivants non cochés, ou Échangeur mort).");
                return;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Échangeur : confirmation de l'échange de {NameOf(_pickFirst)} et {NameOf(_pickSecond)} ; annonce à tous.");
            local.RpcSwapperSwap(_pickFirst, _pickSecond);
            _nextRefresh = 0f;
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Échangeur : confirmation non prise en compte : {exception}");
        }
    }

    // --- Chez tous -----------------------------------------------------------------------------

    /// <summary>
    /// L'Échangeur a confirmé son échange pour cette réunion : il est retenu chez tous, un
    /// échange est dépensé, et le choix ne change plus.
    /// </summary>
    [MethodRpc((uint)ModRpc.SwapperSwap)]
    public static void RpcSwapperSwap(this PlayerControl swapper, byte first, byte second)
    {
        var alive = swapper.Data != null && !swapper.Data.IsDead;
        if (!SwapperRules.AcceptsConfirm(SwapperRole.Is(swapper.Data), alive, MeetingHud.Instance != null, _swapper != SwapperRules.None, first, second))
        {
            ProjetMogusPlugin.Logger.LogWarning(
                $"Échangeur : confirmation reçue de {NameOf(swapper.PlayerId)} refusée (pas l'Échangeur vivant, hors réunion, déjà confirmé, ou choix incomplet).");
            return;
        }

        _swapper = swapper.PlayerId;
        _first = first;
        _second = second;
        _spent++;
        if (swapper.AmOwner)
        {
            _confirmed = true;
            _nextRefresh = 0f;
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Échangeur : {NameOf(swapper.PlayerId)} confirme l'échange des votes de {NameOf(first)} et {NameOf(second)}, appliqué au décompte ; " +
            $"{_spent} échange(s) dépensé(s) dans la partie.");
    }

    /// <summary>
    /// Hôte, au décompte des votes : si l'échange posé est valable, chaque vote contre l'un des
    /// deux joueurs va à l'autre. MiraAPI recalcule alors le joueur éliminé et montre les votes
    /// ainsi déplacés chez tous.
    /// </summary>
    public static void ApplySwap(ProcessVotesEvent e)
    {
        try
        {
            if (!SwapperRules.IsComplete(_first, _second) || _swapper == SwapperRules.None) return;

            var swapper = InfoOf(_swapper);
            var alive = swapper != null && !swapper.IsDead && SwapperRole.Is(swapper);
            if (!SwapperRules.IsValidSwap(alive, _first, _second, IsAlive(_first), IsAlive(_second)))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Échangeur : échange confirmé de {NameOf(_first)} et {NameOf(_second)} non appliqué (Échangeur vivant : {alive}, " +
                    $"cibles vivantes : {IsAlive(_first)} et {IsAlive(_second)}) ; l'échange reste dépensé.");
                return;
            }

            var moved = 0;
            for (var index = 0; index < e.Votes.Count; index++)
            {
                var vote = e.Votes[index];
                var suspect = SwapperRules.SwapSuspect(vote.Suspect, _first, _second);
                if (suspect == vote.Suspect) continue;

                e.Votes[index] = new CustomVote(vote.Voter, suspect);
                moved++;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Échangeur : hôte, décompte : les votes contre {NameOf(_first)} et {NameOf(_second)} sont échangés ({moved} vote(s) déplacé(s)) ; annonce à tous.");
            var host = PlayerControl.LocalPlayer;
            if (host != null) host.RpcSwapperApplied(_swapper, _first, _second);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Échangeur : échange non appliqué : {exception}");
        }
    }

    /// <summary>L'hôte a appliqué l'échange au décompte : les deux pseudos prennent la couleur de l'Échangeur et les deux cartes changent de place.</summary>
    [MethodRpc((uint)ModRpc.SwapperApplied)]
    public static void RpcSwapperApplied(this PlayerControl host, byte swapperId, byte first, byte second)
    {
        try
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Échangeur : échange de {NameOf(first)} et {NameOf(second)} (confirmé par {NameOf(swapperId)}) appliqué au décompte.");

            var meeting = MeetingHud.Instance;
            if (meeting == null) return;

            PlayerVoteArea? firstArea = null;
            PlayerVoteArea? secondArea = null;
            foreach (var area in meeting.playerStates)
            {
                if (area == null) continue;

                byte id = area.PlayerId;
                if (id != first && id != second) continue;

                if (id == first) firstArea = area;
                else secondArea = area;
                if (area.NameText != null) area.NameText.color = SwapperRole.Color;
            }

            if (firstArea == null || secondArea == null)
            {
                ProjetMogusPlugin.Logger.LogWarning("Échangeur : carte d'un des deux joueurs introuvable ; échange appliqué sans animation.");
                return;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Échangeur : les cartes de {NameOf(first)} et {NameOf(second)} changent de place en {SwapperRules.SlideSeconds:0.0} s.");
            Coroutines.Start(CoSlide(firstArea.transform, secondArea.transform));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Échangeur : annonce de l'échange non affichée : {exception}");
        }
    }

    // Les icônes de vote sont attachées aux cartes. Un vote contre l'un est posé sur la carte de
    // l'autre, qui vient prendre sa place : à l'écran, les votes restent et les joueurs changent.
    private static IEnumerator CoSlide(Transform first, Transform second)
    {
        var (firstStart, secondStart) = (first.localPosition, second.localPosition);
        var (firstScale, secondScale) = (first.localScale, second.localScale);

        for (var elapsed = 0f; elapsed < SwapperRules.SlideSeconds; elapsed += Time.deltaTime)
        {
            // Réunion fermée en route : les cartes n'existent plus.
            if (first == null || second == null) yield break;

            var progress = SwapperRules.SlideProgress(elapsed);
            Slide(first, firstStart, secondStart, firstScale, progress);
            Slide(second, secondStart, firstStart, secondScale, progress);
            yield return null;
        }

        if (first == null || second == null) yield break;

        first.localPosition = secondStart;
        second.localPosition = firstStart;
        first.localScale = firstScale;
        second.localScale = secondScale;
    }

    private static void Slide(Transform card, Vector3 from, Vector3 to, Vector3 scale, float progress)
    {
        var (x, y) = SwapperRules.SlidePosition(from.x, from.y, to.x, to.y, progress);
        card.localPosition = new Vector3(x, y, Mathf.Min(from.z, to.z) + SlideDepth);
        card.localScale = scale * (1f + SlideGrowth * SwapperRules.SlideLift(progress));
    }

    // --- Hors réunion --------------------------------------------------------------------------

    // Chez l'Échangeur seul : nombre d'échanges disponibles.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_lineFailed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var show = local != null && local.Data != null && ShipStatus.Instance != null && !local.Data.IsDead && SwapperRole.Is(local.Data);
            if (show) Line.Show(TextKeys.SwapperHud, ChargesOf(local!.Data!), static (text, count) => text.Replace("%count%", count.ToString()));
            else Line.Hide();
        }
        catch (Exception exception)
        {
            // Affichage seulement : l'échange lui-même continue de marcher.
            _lineFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Échangeur : compte des échanges abandonné pour cette partie : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(EmergencyMinigame), nameof(EmergencyMinigame.Update))]
    public static void AfterEmergencyUpdate(EmergencyMinigame __instance)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return;

        if (SwapperRules.CanCallMeeting(SwapperRole.Is(local.Data), Options.CanCallMeeting))
        {
            _meetingLockLogged = false;
            return;
        }

        // Même affichage que le jeu quand le bouton est indisponible : couvercle fermé et message.
        __instance.state = 1;
        __instance.ButtonActive = false;
        __instance.StatusText.text = Texts.Get(TextKeys.SwapperNoMeeting);
        __instance.NumberText.text = string.Empty;
        __instance.ClosedLid.gameObject.SetActive(true);
        __instance.OpenLid.gameObject.SetActive(false);

        if (!_meetingLockLogged)
        {
            _meetingLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo("Échangeur : bouton d'urgence verrouillé (réglage « peut appeler une réunion d'urgence » coupé).");
        }
    }

    // L'Échangeur ne répare ni les lumières ni les communications.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
    public static void AfterConsoleCanUse(Console __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (!couldUse && !canUse) return;
        if (!SwapperRole.Is(pc)) return;

        var lightsOrComms = false;
        var types = __instance.TaskTypes;
        if (types != null)
        {
            foreach (var type in types)
            {
                if (type == TaskTypes.FixLights || type == TaskTypes.FixComms) lightsOrComms = true;
            }
        }

        if (SwapperRules.CanRepair(true, lightsOrComms)) return;

        canUse = false;
        couldUse = false;
        __result = float.MaxValue;

        if (!_repairLockLogged)
        {
            _repairLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo("Échangeur : consoles des lumières et des communications inutilisables pour lui (règle du rôle).");
        }
    }

    // --- Aides ---------------------------------------------------------------------------------

    private static bool VotingOpen(MeetingHud meeting) =>
        meeting.state == MeetingHud.MeetingStates.Discussion
        || meeting.state == MeetingHud.MeetingStates.NotVoted
        || meeting.state == MeetingHud.MeetingStates.Voted;

    /// <summary>Échanges disponibles pour cet Échangeur : chaque joueur les calcule de la même façon (tâches finies, échanges annoncés).</summary>
    private static int ChargesOf(NetworkedPlayerInfo swapper)
    {
        var done = 0;
        var tasks = swapper.Tasks;
        if (tasks != null)
        {
            for (var index = 0; index < tasks.Count; index++)
            {
                if (tasks[index].Complete) done++;
            }
        }

        return SwapperRules.Charges((int)Options.InitialCharges, done, (int)Options.TasksPerCharge, _spent);
    }

    private static NetworkedPlayerInfo? InfoOf(byte id) =>
        GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;

    private static bool IsAlive(byte id)
    {
        var info = InfoOf(id);
        return info != null && !info.IsDead && !info.Disconnected;
    }

    private static string Describe(byte id) => id == SwapperRules.None ? "personne" : NameOf(id);

    private static string NameOf(byte playerId)
    {
        var info = InfoOf(playerId);
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }
}
