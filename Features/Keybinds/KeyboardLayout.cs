using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ProjetMogus.Features.Keybinds;

/// <summary>
/// Disposition de clavier en cours (AZERTY, QWERTY…), demandée à Windows. Sur les autres
/// systèmes (Android) rien n'est traduit : les pastilles de touches n'y sont pas affichées.
/// </summary>
internal static class KeyboardLayout
{
    private const uint ScanCodeToVirtualKey = 1;
    private const uint VirtualKeyToChar = 2;
    private const float RecheckDelay = 1f;

    private static readonly Dictionary<uint, char?> Cache = new();
    private static IntPtr _layout;
    private static float _nextCheck;
    private static bool _failed;
    private static int _version;

    public static bool IsSupported => !_failed && OperatingSystem.IsWindows();

    /// <summary>
    /// Numéro de la disposition en cours : il change quand le joueur en change, et ce qui en a été
    /// tiré est alors à refaire.
    /// </summary>
    public static int Version
    {
        get
        {
            if (!IsSupported) return _version;

            try
            {
                RefreshLayout();
            }
            catch (Exception e)
            {
                GiveUp(e);
            }

            return _version;
        }
    }

    /// <summary>Caractère que produit la touche à cette position, ou null s'il est inconnu.</summary>
    public static char? CharForScanCode(uint scanCode)
    {
        if (!IsSupported) return null;

        try
        {
            RefreshLayout();
            if (Cache.TryGetValue(scanCode, out var cached)) return cached;

            var virtualKey = MapVirtualKeyEx(scanCode, ScanCodeToVirtualKey, _layout);
            // Le bit de poids fort signale une touche morte (accent circonflexe…) : on garde le caractère.
            var code = virtualKey == 0 ? 0 : MapVirtualKeyEx(virtualKey, VirtualKeyToChar, _layout) & 0xFFFF;
            char? character = code == 0 ? null : (char)code;

            Cache[scanCode] = character;
            return character;
        }
        catch (Exception e)
        {
            GiveUp(e);
            return null;
        }
    }

    // Bibliothèque ou fonction absente : on abandonne la traduction pour de bon.
    private static void GiveUp(Exception e)
    {
        _failed = true;
        ProjetMogusPlugin.Logger.LogWarning($"Disposition du clavier illisible, touches affichées sans traduction : {e.Message}");
    }

    /// <summary>La disposition peut changer en cours de jeu (Alt+Maj) : on la relit chaque seconde.</summary>
    private static void RefreshLayout()
    {
        if (_layout != IntPtr.Zero && Time.unscaledTime < _nextCheck) return;
        _nextCheck = Time.unscaledTime + RecheckDelay;

        var layout = GetKeyboardLayout(0);
        if (layout == _layout) return;

        _layout = layout;
        Cache.Clear();
        _version++;
        ProjetMogusPlugin.Logger.LogInfo($"Disposition du clavier : 0x{layout.ToInt64() & 0xFFFF:X4}.");
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll", EntryPoint = "MapVirtualKeyExW")]
    private static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr layout);
}
