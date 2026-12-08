using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Keybinds;

/// <summary>
/// Nom à afficher pour une touche du clavier. Le jeu désigne les touches par leur position sur
/// un clavier américain et non par la lettre gravée dessus : sur un clavier français, la
/// touche que le jeu appelle « Q » est celle marquée « A ». On traduit donc la position en
/// caractère de la disposition réellement utilisée.
/// Logique pure, sans dépendance au jeu (testée dans tests/ProjetMogus.Tests).
/// </summary>
public static class KeyLabels
{
    private const int Alpha0 = 48;
    private const int Alpha9 = 57;

    /// <summary>Code de touche Unity → code matériel de la touche à cette position (clavier américain).</summary>
    private static readonly Dictionary<int, uint> ScanCodes = new()
    {
        // Rangée du haut : q w e r t y u i o p [ ]
        ['q'] = 0x10, ['w'] = 0x11, ['e'] = 0x12, ['r'] = 0x13, ['t'] = 0x14,
        ['y'] = 0x15, ['u'] = 0x16, ['i'] = 0x17, ['o'] = 0x18, ['p'] = 0x19,
        ['['] = 0x1A, [']'] = 0x1B,
        // Rangée du milieu : a s d f g h j k l ; ' `
        ['a'] = 0x1E, ['s'] = 0x1F, ['d'] = 0x20, ['f'] = 0x21, ['g'] = 0x22,
        ['h'] = 0x23, ['j'] = 0x24, ['k'] = 0x25, ['l'] = 0x26,
        [';'] = 0x27, ['\''] = 0x28, ['`'] = 0x29, ['\\'] = 0x2B,
        // Rangée du bas : z x c v b n m , . /
        ['z'] = 0x2C, ['x'] = 0x2D, ['c'] = 0x2E, ['v'] = 0x2F, ['b'] = 0x30,
        ['n'] = 0x31, ['m'] = 0x32, [','] = 0x33, ['.'] = 0x34, ['/'] = 0x35,
        // À droite des chiffres : - =
        ['-'] = 0x0C, ['='] = 0x0D,
    };

    /// <summary>Vrai si la touche porte un caractère qui dépend de la disposition du clavier.</summary>
    public static bool TryGetScanCode(int keyCode, out uint scanCode) => ScanCodes.TryGetValue(keyCode, out scanCode);

    /// <summary>
    /// Nom à afficher pour la touche <paramref name="keyCode"/> (code Unity).
    /// <paramref name="layoutChar"/> donne le caractère que produit une position de touche dans
    /// la disposition en cours, ou null s'il est inconnu ; <paramref name="defaultName"/> est le
    /// nom affiché quand il n'y a rien à traduire (Tab, Espace, flèches…).
    /// </summary>
    public static string Resolve(int keyCode, string defaultName, Func<uint, char?> layoutChar)
    {
        // Rangée des chiffres : les claviers français gravent le chiffre et le symbole sur la
        // même touche, le chiffre reste le repère le plus clair.
        if (keyCode is >= Alpha0 and <= Alpha9) return ((char)keyCode).ToString();

        if (!TryGetScanCode(keyCode, out var scanCode)) return defaultName;

        var character = layoutChar(scanCode);
        if (character is null || char.IsControl(character.Value) || char.IsWhiteSpace(character.Value))
        {
            return defaultName;
        }

        return char.ToUpperInvariant(character.Value).ToString();
    }
}
