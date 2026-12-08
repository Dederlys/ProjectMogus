using System;
using System.Collections.Generic;
using ProjetMogus.Features.Keybinds;

namespace ProjetMogus.Tests;

/// <summary>Nom affiché sur les pastilles de touches, selon la disposition du clavier.</summary>
public static class KeyLabelsTests
{
    // Codes de touches Unity utiles aux tests.
    private const int Tab = 9;
    private const int Space = 32;
    private const int LeftShift = 304;

    /// <summary>Clavier français : caractère produit par chaque position de touche.</summary>
    private static readonly Dictionary<uint, char> Azerty = new()
    {
        [0x10] = 'a', [0x11] = 'z', [0x12] = 'e', [0x13] = 'r', [0x14] = 't',
        [0x1E] = 'q', [0x1F] = 's', [0x20] = 'd', [0x21] = 'f',
        [0x2C] = 'w', [0x2D] = 'x', [0x2E] = 'c', [0x2F] = 'v',
        [0x27] = 'm', [0x32] = ',', [0x33] = ';', [0x1A] = '^',
    };

    /// <summary>Clavier américain : chaque position produit sa propre lettre.</summary>
    private static readonly Dictionary<uint, char> Qwerty = new()
    {
        [0x10] = 'q', [0x11] = 'w', [0x12] = 'e', [0x1E] = 'a', [0x2C] = 'z', [0x27] = ';', [0x32] = 'm',
    };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Touches : sur un clavier français, « Q » du jeu s'affiche « A »", AzertySwapsLetters));
        tests.Add(("Touches : sur un clavier français, les lettres communes ne changent pas", AzertyKeepsCommonLetters));
        tests.Add(("Touches : sur un clavier américain, rien ne change", QwertyIsUnchanged));
        tests.Add(("Touches : ponctuation traduite (« Semicolon » devient « M » en français)", PunctuationIsTranslated));
        tests.Add(("Touches : Tab, Espace, Maj gardent leur nom", NonCharacterKeysKeepTheirName));
        tests.Add(("Touches : la rangée des chiffres affiche le chiffre", DigitsShowTheDigit));
        tests.Add(("Touches : disposition inconnue, on garde le nom du jeu", UnknownLayoutKeepsName));
        tests.Add(("Touches : caractère invisible, on garde le nom du jeu", InvisibleCharacterKeepsName));
    }

    private static void AzertySwapsLetters()
    {
        Check.Equal("A", Label('q', "Q", Azerty), "Q du jeu (Tuer)");
        Check.Equal("Q", Label('a', "A", Azerty), "A du jeu");
        Check.Equal("Z", Label('w', "W", Azerty), "W du jeu");
        Check.Equal("W", Label('z', "Z", Azerty), "Z du jeu");
    }

    private static void AzertyKeepsCommonLetters()
    {
        Check.Equal("E", Label('e', "E", Azerty), "E (Utiliser)");
        Check.Equal("R", Label('r', "R", Azerty), "R (Signaler)");
        Check.Equal("V", Label('v', "V", Azerty), "V (Conduit)");
        Check.Equal("F", Label('f', "F", Azerty), "F (Capacité)");
    }

    private static void QwertyIsUnchanged()
    {
        Check.Equal("Q", Label('q', "Q", Qwerty), "Q");
        Check.Equal("A", Label('a', "A", Qwerty), "A");
        Check.Equal("W", Label('w', "W", Qwerty), "W");
        Check.Equal(";", Label(';', "Semicolon", Qwerty), "point-virgule");
    }

    private static void PunctuationIsTranslated()
    {
        Check.Equal("M", Label(';', "Semicolon", Azerty), "position du point-virgule");
        Check.Equal(",", Label('m', "M", Azerty), "position du M");
        Check.Equal("^", Label('[', "LeftBracket", Azerty), "touche morte de l'accent circonflexe");
    }

    private static void NonCharacterKeysKeepTheirName()
    {
        Check.Equal("Tab", Label(Tab, "Tab", Azerty), "Tab");
        Check.Equal("Space", Label(Space, "Space", Azerty), "Espace");
        Check.Equal("LeftShift", Label(LeftShift, "LeftShift", Azerty), "Maj gauche");
    }

    private static void DigitsShowTheDigit()
    {
        Check.Equal("1", Label('1', "Alpha1", Azerty), "touche 1");
        Check.Equal("0", Label('0', "Alpha0", Qwerty), "touche 0");
    }

    private static void UnknownLayoutKeepsName()
    {
        Check.Equal("Q", KeyLabels.Resolve('q', "Q", _ => null), "disposition illisible");
        // Position absente de la disposition de test.
        Check.Equal("P", Label('p', "P", Azerty), "position inconnue");
    }

    private static void InvisibleCharacterKeepsName()
    {
        Check.Equal("Q", KeyLabels.Resolve('q', "Q", _ => '\t'), "tabulation");
        Check.Equal("Q", KeyLabels.Resolve('q', "Q", _ => ' '), "espace");
    }

    private static string Label(int keyCode, string defaultName, Dictionary<uint, char> layout) =>
        KeyLabels.Resolve(keyCode, defaultName, scan => layout.TryGetValue(scan, out var c) ? c : null);
}
