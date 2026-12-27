using System;
using System.Collections;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Ninja;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Medium;

/// <summary>
/// Les âmes du Médium. Chaque joueur note les morts de la manche en cours (qui, tué par qui,
/// quand, où) ; à la fin de chaque réunion, ces morts deviennent les âmes de la manche qui
/// commence et remplacent les précédentes. Seul le Médium vivant les voit, là où le joueur est
/// tombé. Une âme interrogée répond par un indice tiré au hasard, que le Médium ne lit que dans
/// sa discussion, à la réunion suivante (demande de l'utilisateur le 12 décembre 2026 : « la
/// réponse dans le chat pour le medium uniquement au meeting », pour ne pas forcer l'affichage
/// de la discussion en pleine manche). En jeu, une ligne en bas de l'écran dit seulement que
/// l'âme a répondu (ajout de Claude, sans la réponse). Aucun message réseau.
/// Les décisions suivent <see cref="MediumRules"/>.
/// </summary>
[HarmonyPatch]
public static class MediumState
{
    private const byte None = 255;
    private const float NoticeSeconds = 5f;

    // Réponses qui n'apprennent rien, tirées au hasard.
    private static readonly string[] Jokes =
    {
        TextKeys.MediumJoke1, TextKeys.MediumJoke2, TextKeys.MediumJoke3,
        TextKeys.MediumJoke4, TextKeys.MediumJoke5, TextKeys.MediumJoke6,
    };

    private static readonly HudLine Line = new("ProjetMogusMediumLine", MediumRole.Color);
    private static readonly System.Random Dice = new();

    // Morts de la manche en cours, et âmes visibles pendant cette manche (morts de la précédente).
    private static readonly List<Soul> Pending = new();
    private static readonly List<Soul> Souls = new();

    // Réponses reçues depuis la dernière réunion, à écrire dans la discussion du Médium. Le
    // texte est fait à la réunion : « mort il y a N s » et « mon tueur est encore en vie »
    // doivent être vrais au moment où il les lit.
    private static readonly List<Func<string>> ForChat = new();

    private static int _nextId;
    private static string _lineText = string.Empty;
    private static float _lineUntil;
    private static bool _failed;
    private static bool _sizeLogged;

    private static MediumOptions Options => OptionGroupSingleton<MediumOptions>.Instance;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Clear(Souls);
        Pending.Clear();
        ForChat.Clear();
        _lineUntil = 0f;
        _failed = false;
        _sizeLogged = false;
    }

    private static IEnumerator CoWrite(List<Func<string>> answers)
    {
        for (var waited = 0f; waited < 10f && MeetingHud.Instance == null; waited += Time.deltaTime) yield return null;

        var hud = HudManager.Instance;
        var local = PlayerControl.LocalPlayer;
        if (MeetingHud.Instance == null || hud == null || hud.Chat == null || local == null)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Médium : {answers.Count} réponse(s) d'âme non écrite(s), la discussion de la réunion n'est pas disponible.");
            yield break;
        }

        foreach (var answer in answers)
        {
            try
            {
                var line = answer();
                hud.Chat.AddChat(local, line, false);
                ProjetMogusPlugin.Logger.LogInfo($"Médium : réponse écrite dans sa discussion, chez lui seul : {line}");
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Médium : réponse d'une âme non écrite dans la discussion : {exception}");
            }
        }
    }

    // Chez le Médium vivant, hors réunion : les âmes se montrent ; après une question, une ligne
    // dit que l'âme a répondu, sans la réponse.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var active = local != null && local.Data != null && ShipStatus.Instance != null
                && !local.Data.IsDead && MediumRole.Is(local.Data) && MeetingHud.Instance == null;

            foreach (var soul in Souls)
            {
                if (active && soul.Object == null) soul.Object = MakeSoul(soul.Position);
                else if (!active && soul.Object != null)
                {
                    Object.Destroy(soul.Object);
                    soul.Object = null;
                }
            }

            if (active && Time.time < _lineUntil) Line.Show(_lineText);
            else Line.Hide();
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Médium : affichage des âmes abandonné pour cette partie : {exception}");
        }
    }

    // Une âme pâle, à l'endroit de la mort, juste derrière les joueurs, haute comme la moitié
    // d'un personnage. Son apparence vient de GhostSoul (le fantôme animé du jeu) ; place, taille et opacité d'ici.
    private static GameObject MakeSoul(Vector2 position)
    {
        var scale = MediumRules.SoulScale(MediumRules.CrewmateHeight, MediumRules.SoulDrawnHeight);
        var offset = MediumRules.SoulCenterOffset(MediumRules.SoulDrawnHeight, scale, MediumRules.SoulBodyBelowCenter);
        var soul = new GameObject("ProjetMogusSoul");
        soul.transform.position = new Vector3(position.x, position.y + offset, (position.y / 1000f) + 0.001f);
        soul.transform.localScale = new Vector3(scale, scale, 1f);
        if (!_sizeLogged)
        {
            _sizeLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Médium : âme dessinée à l'échelle {scale:0.00}, corps haut de {MediumRules.SoulDrawnHeight * scale:0.00} " +
                $"(moitié d'un personnage, compté {MediumRules.CrewmateHeight:0.00}), auréole au-dessus, centre de l'image à {offset:0.00} du point de la mort.");
        }

        GhostSoul.Add(soul, MediumRules.SoulAlpha);
        return soul;
    }

    /// <summary>Âme la plus proche de ce joueur dans ce rayon (son numéro), ou nul.</summary>
    public static int? SoulInRange(PlayerControl from, float radius)
    {
        int? best = null;
        var bestDistance = radius;
        Vector2 origin = from.GetTruePosition();
        foreach (var soul in Souls)
        {
            var distance = Vector2.Distance(origin, soul.Position);
            if (distance > bestDistance) continue;

            best = soul.Id;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>Vrai si cette âme existe encore et se trouve dans ce rayon autour du joueur.</summary>
    public static bool IsInRange(int soulId, PlayerControl from, float radius)
    {
        var soul = Find(soulId);
        return soul != null && Vector2.Distance(from.GetTruePosition(), soul.Position) <= radius;
    }

    /// <summary>Pseudo du joueur dont c'est l'âme, pour le journal.</summary>
    /// <summary>Joueur dont c'est l'âme, ou personne si elle est partie.</summary>
    public static byte? VictimOfSoul(int soulId) => Find(soulId)?.Victim;

    public static string NameOfSoul(int soulId)
    {
        var soul = Find(soulId);
        return soul != null ? NameOf(soul.Victim) : "une âme partie";
    }

    /// <summary>
    /// L'âme répond au Médium : une blague (rarement), ou un indice tiré parmi ceux possibles.
    /// Le tirage se fait ici ; la réponse n'est écrite que dans sa discussion, à la réunion
    /// suivante. D'ici là, il sait seulement que l'âme a répondu.
    /// </summary>
    public static void Answer(int soulId)
    {
        try
        {
            var soul = Find(soulId);
            if (soul == null) return;

            var hasKiller = soul.Killer != None;
            var jokeChance = (int)Options.JokeChance;
            var hint = MediumRules.Pick(Dice.Next(100), jokeChance, hasKiller, Options.ColorHint, Dice.Next(1000));
            var seconds = Mathf.RoundToInt(Time.time - soul.DiedAt);
            var extra = MediumRules.GivesExtra(hint, hasKiller, Dice.Next(100), (int)Options.ExtraChance);

            // Ce qui ne doit pas bouger d'ici la réunion est fixé maintenant (rôles, couleur,
            // blague tirée) ; l'ancienneté de la mort et le sort du tueur sont relus à la réunion.
            var victim = soul.Victim;
            var killer = soul.Killer;
            var diedAt = soul.DiedAt;
            var victimName = NameOf(victim);
            var fixedAnswer = hint switch
            {
                MediumHint.VictimRole => Texts.Format(TextKeys.MediumAnswerRole, ("%role%", RoleNameOf(victim))),
                MediumHint.KillerRole => Texts.Format(TextKeys.MediumAnswerKillerRole, ("%role%", RoleNameOf(killer))),
                MediumHint.KillerColor => Texts.Get(HasLightColor(killer) ? TextKeys.MediumAnswerLight : TextKeys.MediumAnswerDark),
                MediumHint.TimeSinceDeath => null,
                _ => Texts.Get(Jokes[Dice.Next(Jokes.Length)]),
            };

            string Build()
            {
                var answer = fixedAnswer
                    ?? Texts.Format(TextKeys.MediumAnswerTime, ("%seconds%", Mathf.RoundToInt(Time.time - diedAt).ToString()));
                if (extra) answer += " " + Texts.Get(IsAlive(killer) ? TextKeys.MediumExtraAlive : TextKeys.MediumExtraDead);
                return Texts.Format(TextKeys.MediumSoulLine, ("%name%", victimName), ("%text%", answer));
            }

            // Pour le journal de partie : l'indice tiré et ce qu'il révèle, sans la phrase traduite.
            uint learned = hint switch
            {
                MediumHint.VictimRole => (uint)(RoleMemory.RoleOf(victim) ?? default),
                MediumHint.KillerRole => (uint)(RoleMemory.RoleOf(killer) ?? default),
                MediumHint.KillerColor => HasLightColor(killer) ? 1u : 0u,
                _ => 0u,
            };
            ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.MediumAnswer, victim, ProjetMogus.Journal.JournalFactRules.MediumCode((int)hint, extra), learned);
            ForChat.Add(Build);
            _lineText = Texts.Format(TextKeys.MediumAnswered, ("%name%", victimName));
            _lineUntil = Time.time + NoticeSeconds;

            ProjetMogusPlugin.Logger.LogInfo(
                $"Médium : l'âme de {victimName} (morte il y a {seconds} s, " +
                (hasKiller ? $"tuée par {NameOf(killer)}" : "sans tueur") +
                $") répond « {hint} » (chance de blague {jokeChance} %, indice de couleur {(Options.ColorHint ? "permis" : "interdit")}" +
                (extra ? ", information en plus" : string.Empty) +
                $"). Réponse gardée pour sa discussion à la prochaine réunion, rien d'autre à l'écran que « l'âme a répondu » {NoticeSeconds:0} s ; si elle était écrite maintenant : {Build()}");

            if (!MediumRules.SoulLeaves(Options.OneQuestionPerSoul))
            {
                ProjetMogusPlugin.Logger.LogInfo($"Médium : l'âme de {victimName} reste et peut être interrogée de nouveau (réglage « une seule question par âme » décoché, comme dans Better Other Roles).");
                return;
            }

            // Elle ne se laisse plus interroger dès maintenant ; son image, elle, met 1,5 s à partir.
            var leaving = soul.Object;
            soul.Object = null;
            Souls.Remove(soul);
            if (leaving != null) Coroutines.Start(CoLeave(leaving));
            ProjetMogusPlugin.Logger.LogInfo(
                $"Médium : l'âme de {victimName} s'en va (réglage « une seule question par âme ») : " +
                (leaving != null
                    ? $"elle monte de {MediumRules.LeaveHeight:0.00} en {MediumRules.LeaveSeconds:0.0} s, en {MediumRules.LeaveZigzags:0.#} zigzag(s) de {MediumRules.LeaveAmplitude:0.00}, et s'efface"
                    : "elle n'était pas à l'écran, rien à animer") +
                $" ; il reste {Souls.Count} âme(s) à interroger.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médium : réponse de l'âme non donnée : {exception}");
        }
    }

    // L'âme qui a répondu s'envole : elle suit MediumRules.Leave, puis elle est retirée. Une
    // réunion qui commence la retire tout de suite.
    private static IEnumerator CoLeave(GameObject soul)
    {
        // L'image de l'âme est sur l'objet lui-même ou sur un objet qu'il porte, selon son apparence.
        var renderer = soul.GetComponentInChildren<SpriteRenderer>();
        var origin = soul.transform.position;
        for (var elapsed = 0f; !MediumRules.LeaveDone(elapsed); elapsed += Time.deltaTime)
        {
            if (soul == null || MeetingHud.Instance != null) break;

            var drift = MediumRules.Leave(elapsed);
            soul.transform.position = new Vector3(origin.x + drift.X, origin.y + drift.Y, origin.z);
            if (renderer != null)
            {
                var color = renderer.color;
                renderer.color = new Color(color.r, color.g, color.b, drift.Alpha);
            }
            yield return null;
        }

        if (soul != null) Object.Destroy(soul);
    }

    private static Soul? Find(int soulId)
    {
        foreach (var soul in Souls)
        {
            if (soul.Id == soulId) return soul;
        }

        return null;
    }

    private static void Clear(List<Soul> souls)
    {
        foreach (var soul in souls)
        {
            if (soul.Object != null) Object.Destroy(soul.Object);
        }

        souls.Clear();
    }

    // Rôle que ce joueur avait de son vivant (un mort n'a plus qu'un rôle de fantôme).
    private static string RoleNameOf(byte playerId)
    {
        var info = InfoOf(playerId);
        RoleTypes roleType;
        if (!RoleMemory.TryGet(playerId, out roleType))
        {
            if (info == null) return "?";
            roleType = info.RoleType;
        }

        return CustomRoleManager.GetCustomRoleBehaviour(roleType, out var custom) && custom != null
            ? custom.RoleName
            : RoleJournal.NameOf(roleType);
    }

    private static bool HasLightColor(byte playerId)
    {
        var info = InfoOf(playerId);
        var outfit = info != null ? info.DefaultOutfit : null;
        var colors = Palette.PlayerColors;
        if (outfit == null || colors == null || outfit.ColorId < 0 || outfit.ColorId >= colors.Length) return false;

        var color = colors[outfit.ColorId];
        return NinjaRules.IsLightColor(color.r, color.g, color.b);
    }

    private static bool IsAlive(byte playerId)
    {
        var info = InfoOf(playerId);
        return info != null && !info.IsDead && !info.Disconnected;
    }

    private static NetworkedPlayerInfo? InfoOf(byte id) =>
        GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;

    private static string NameOf(byte playerId)
    {
        var info = InfoOf(playerId);
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    private sealed class Soul
    {
        public Soul(int id, byte victim, byte killer, float diedAt, Vector2 position)
        {
            Id = id;
            Victim = victim;
            Killer = killer;
            DiedAt = diedAt;
            Position = position;
        }

        public int Id { get; }
        public byte Victim { get; }
        public byte Killer { get; }
        public float DiedAt { get; }
        public Vector2 Position { get; }
        public GameObject? Object { get; set; }
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Chez tous : chaque mort hors réunion est notée, avec l'endroit où le joueur est tombé.
        [RegisterEvent]
        public static void OnAfterMurder(AfterMurderEvent e)
        {
            if (e.Target == null || e.Target.Data == null || MeetingHud.Instance != null) return;

            // Mort sans tueur (Shérif qui se trompe, amoureux qui suit) : tueur et victime identiques.
            var killer = e.Source != null && e.Source.PlayerId != e.Target.PlayerId ? e.Source.PlayerId : None;
            Vector2 position = e.Target.transform.position;
            Pending.Add(new Soul(_nextId++, e.Target.PlayerId, killer, Time.time, position));
        }

        // Fin de réunion : les morts de la manche écoulée deviennent les âmes de la manche qui commence.
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e)
        {
            Clear(Souls);
            Souls.AddRange(Pending);
            Pending.Clear();

            var local = PlayerControl.LocalPlayer;
            if (local != null && MediumRole.Is(local.Data))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Médium : fin de réunion, {Souls.Count} âme(s) pour cette manche" +
                    (Souls.Count > 0 ? " : " + string.Join(", ", Souls.ConvertAll(soul => NameOf(soul.Victim))) + "." : "."));
            }
        }

        // Réunion : les réponses reçues pendant la manche sont écrites dans la discussion du Médium,
        // chez lui seul. C'est le seul endroit où il les lit.
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e)
        {
            _lineUntil = 0f;
            if (ForChat.Count == 0) return;

            var answers = new List<Func<string>>(ForChat);
            ForChat.Clear();
            Coroutines.Start(CoWrite(answers));
        }
    }
}
