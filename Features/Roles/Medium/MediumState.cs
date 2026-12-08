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
/// tombé. Une âme interrogée répond par un indice tiré au hasard, écrit en bas de son écran
/// puis dans sa discussion à la réunion suivante. Aucun message réseau.
/// Les décisions suivent <see cref="MediumRules"/>.
/// </summary>
[RegisterEventContainer]
[HarmonyPatch]
public static class MediumState
{
    private const byte None = 255;
    private const float LineSeconds = 12f;

    // Réponses qui n'apprennent rien, tirées au hasard.
    private static readonly string[] Jokes =
    {
        TextKeys.MediumJoke1, TextKeys.MediumJoke2, TextKeys.MediumJoke3,
        TextKeys.MediumJoke4, TextKeys.MediumJoke5, TextKeys.MediumJoke6,
    };

    private static readonly LoadableAsset<Sprite> SoulImage =
        new LoadableResourceAsset("ProjetMogus.Resources.Ame.png", typeof(MediumState).Assembly);

    private static readonly HudLine Line = new("ProjetMogusMediumLine", MediumRole.Color);
    private static readonly System.Random Dice = new();

    // Morts de la manche en cours, et âmes visibles pendant cette manche (morts de la précédente).
    private static readonly List<Soul> Pending = new();
    private static readonly List<Soul> Souls = new();

    // Réponses reçues depuis la dernière réunion, à recopier dans la discussion du Médium.
    private static readonly List<string> ForChat = new();

    private static int _nextId;
    private static string _lineText = string.Empty;
    private static float _lineUntil;
    private static bool _failed;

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
    }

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

    // Réunion : les réponses reçues pendant la manche sont recopiées dans la discussion du Médium.
    [RegisterEvent]
    public static void OnStartMeeting(StartMeetingEvent e)
    {
        _lineUntil = 0f;
        if (ForChat.Count == 0) return;

        var lines = new List<string>(ForChat);
        ForChat.Clear();
        Coroutines.Start(CoWrite(lines));
    }

    private static IEnumerator CoWrite(List<string> lines)
    {
        for (var waited = 0f; waited < 10f && MeetingHud.Instance == null; waited += Time.deltaTime) yield return null;

        var hud = HudManager.Instance;
        var local = PlayerControl.LocalPlayer;
        if (MeetingHud.Instance == null || hud == null || hud.Chat == null || local == null) yield break;

        foreach (var line in lines) hud.Chat.AddChat(local, line, false);
    }

    // Chez le Médium vivant, hors réunion : les âmes se montrent, la dernière réponse reste à l'écran.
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

    // Une âme pâle, un peu au-dessus de l'endroit de la mort, juste derrière les joueurs.
    private static GameObject MakeSoul(Vector2 position)
    {
        var soul = new GameObject("ProjetMogusSoul");
        soul.transform.position = new Vector3(position.x, position.y + 0.25f, (position.y / 1000f) + 0.001f);
        var renderer = soul.AddComponent<SpriteRenderer>();
        renderer.sprite = SoulImage.LoadAsset();
        renderer.color = new Color(1f, 1f, 1f, 0.8f);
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
    public static string NameOfSoul(int soulId)
    {
        var soul = Find(soulId);
        return soul != null ? NameOf(soul.Victim) : "une âme partie";
    }

    /// <summary>
    /// L'âme répond au Médium : une blague (rarement), ou un indice tiré parmi ceux possibles ;
    /// la réponse s'affiche en bas de son écran et sera recopiée dans sa discussion.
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

            var answer = hint switch
            {
                MediumHint.VictimRole => Texts.Format(TextKeys.MediumAnswerRole, ("%role%", RoleNameOf(soul.Victim))),
                MediumHint.KillerRole => Texts.Format(TextKeys.MediumAnswerKillerRole, ("%role%", RoleNameOf(soul.Killer))),
                MediumHint.KillerColor => Texts.Get(HasLightColor(soul.Killer) ? TextKeys.MediumAnswerLight : TextKeys.MediumAnswerDark),
                MediumHint.TimeSinceDeath => Texts.Format(TextKeys.MediumAnswerTime, ("%seconds%", seconds.ToString())),
                _ => Texts.Get(Jokes[Dice.Next(Jokes.Length)]),
            };

            var extra = MediumRules.GivesExtra(hint, hasKiller, Dice.Next(100), (int)Options.ExtraChance);
            if (extra) answer += " " + Texts.Get(IsAlive(soul.Killer) ? TextKeys.MediumExtraAlive : TextKeys.MediumExtraDead);

            var text = Texts.Format(TextKeys.MediumSoulLine, ("%name%", NameOf(soul.Victim)), ("%text%", answer));
            _lineText = text;
            _lineUntil = Time.time + LineSeconds;
            ForChat.Add(text);

            ProjetMogusPlugin.Logger.LogInfo(
                $"Médium : l'âme de {NameOf(soul.Victim)} (morte il y a {seconds} s, " +
                (hasKiller ? $"tuée par {NameOf(soul.Killer)}" : "sans tueur") +
                $") répond « {hint} » (chance de blague {jokeChance} %, indice de couleur {(Options.ColorHint ? "permis" : "interdit")}" +
                (extra ? ", information en plus" : string.Empty) + $") : {answer}");

            if (!MediumRules.SoulLeaves(Options.OneQuestionPerSoul)) return;

            if (soul.Object != null) Object.Destroy(soul.Object);
            Souls.Remove(soul);
            ProjetMogusPlugin.Logger.LogInfo($"Médium : l'âme de {NameOf(soul.Victim)} s'en va (réglage « une seule question par âme »).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médium : réponse de l'âme non donnée : {exception}");
        }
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
}
