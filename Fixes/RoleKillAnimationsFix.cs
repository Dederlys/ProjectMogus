using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.Roles;

namespace ProjetMogus.Fixes;

/// <summary>
/// Empêche le jeu de lire de la mémoire libérée quand il choisit l'animation de meurtre.
/// </summary>
/// <remarks>
/// <para>
/// Quand un joueur est tué, son jeu lit <c>killer.Role.CustomKillAnimations</c> dans
/// <c>KillOverlay.ShowKillAnimation</c> (animations propres au rôle du tueur, venues avec la
/// Vipère). MiraAPI donne bien un tableau vide au modèle de chaque rôle de mod, mais le rôle
/// porté par un joueur est une copie de ce modèle (<c>RoleManager.SetRole</c>), avec son propre
/// tableau. Or les classes ajoutées par les mods ne sont pas déclarées au ramasse-miettes du jeu
/// comme contenant des références (Il2CppInterop ne règle pas cet indicateur) : ce tableau, que
/// rien d'autre ne retient, peut être libéré en cours de partie.
/// </para>
/// <para>
/// Constaté le 25 décembre 2026 (0.1.17) : jeu fermé d'un coup chez un joueur tué par un
/// Chasseur de primes, violation d'accès à la lecture de la longueur de ce tableau (dump
/// Windows). C'est aussi, très probablement, l'animation de mort « non jouée » une fois sur
/// sept de la séance du 19 décembre : tant que la mémoire libérée reste lisible, le jeu y lit
/// n'importe quoi et se contente d'une erreur.
/// </para>
/// <para>
/// Remède : le champ de chaque rôle de mod pointe vers un tableau vide que le mod garde en vie,
/// dès que le rôle est donné, et de nouveau juste avant la lecture. Même chose pour
/// <c>AllGameSettings</c>, la seule autre référence du rôle copiée de la même façon. Les rôles
/// du jeu ne sont pas touchés : leurs classes sont connues du ramasse-miettes. Le champ n'est
/// jamais lu ici, seulement écrit : le lire, c'est toucher à la mémoire libérée.
/// </para>
/// </remarks>
[HarmonyPatch]
public static class RoleKillAnimationsFix
{
    // Gardés en vie par ces deux références pendant toute la séance de jeu.
    private static Il2CppReferenceArray<OverlayKillAnimation>? _noAnimations;
    private static Il2CppSystem.Collections.Generic.List<BaseGameSetting>? _noSettings;

    private static bool _failed;
    private static bool _explained;

    // Le rôle vient d'être copié du modèle : ses références sont encore bonnes, on les remplace.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    public static void AfterSetRole(PlayerControl targetPlayer)
    {
        if (_failed || targetPlayer == null || targetPlayer.Data == null) return;

        Guard(targetPlayer.Data, "rôle donné", announce: false);
    }

    // Juste avant la lecture, chez le joueur qui meurt : garde-fou si un rôle est arrivé par un
    // autre chemin que RoleManager.SetRole. Une ligne au journal : si le jeu tombe encore ici,
    // elle dira que ce champ n'y est pour rien.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(KillOverlay), nameof(KillOverlay.ShowKillAnimation), typeof(NetworkedPlayerInfo), typeof(NetworkedPlayerInfo))]
    public static void BeforeShowKillAnimation(NetworkedPlayerInfo killer)
    {
        if (_failed || killer == null) return;

        Guard(killer, "animation de meurtre", announce: true);
    }

    private static void Guard(NetworkedPlayerInfo player, string moment, bool announce)
    {
        try
        {
            var role = player.Role;
            if (role == null) return;

            var modRole = role is ICustomRole;
            if (modRole) Repoint(role);

            if (announce)
            {
                ProjetMogusPlugin.Logger.LogInfo(modRole
                    ? $"Animation de meurtre : le tueur {player.PlayerName} a un rôle du mod ; ses animations propres (aucune) sont remises sur le tableau gardé par le mod avant que le jeu les lise."
                    : $"Animation de meurtre : le tueur {player.PlayerName} a un rôle du jeu ; rien à remettre.");
            }
            else if (modRole && !_explained)
            {
                _explained = true;
                ProjetMogusPlugin.Logger.LogInfo(
                    "Rôles du mod : à chaque rôle donné, ses animations de meurtre propres et ses réglages (vides) pointent vers des listes gardées par le mod, " +
                    "pour que le jeu ne lise pas de mémoire libérée à l'animation de meurtre (dit une fois par séance de jeu).");
            }
        }
        catch (Exception exception)
        {
            // Champ absent d'une autre version du jeu, par exemple : on n'insiste pas.
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Rôles du mod : garde des animations de meurtre abandonnée pour cette séance de jeu ({moment}) : {exception}");
        }
    }

    // À part, sans recopie chez l'appelant : si le jeu n'a pas ces champs, l'erreur naît à
    // l'appel et se rattrape dans Guard.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Repoint(RoleBehaviour role)
    {
        _noAnimations ??= new Il2CppReferenceArray<OverlayKillAnimation>(0);
        _noSettings ??= new Il2CppSystem.Collections.Generic.List<BaseGameSetting>(0);

        role.CustomKillAnimations = _noAnimations;
        role.AllGameSettings = _noSettings;
    }
}
