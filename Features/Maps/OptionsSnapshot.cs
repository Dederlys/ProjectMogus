using System.Collections.Generic;
using AmongUs.GameOptions;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Modifie des options vanilla en retenant leur valeur d'origine, pour pouvoir remettre
/// les réglages du lobby après la partie. Ne garde aucune référence à l'objet d'options :
/// la restauration s'applique aux options courantes au moment où elle a lieu.
/// </summary>
public sealed class OptionsSnapshot
{
    private readonly Dictionary<FloatOptionNames, float> _floats = new();
    private readonly Dictionary<Int32OptionNames, int> _ints = new();
    private readonly Dictionary<BoolOptionNames, bool> _bools = new();
    private readonly Dictionary<ByteOptionNames, byte> _bytes = new();

    public bool HasChanges => _floats.Count + _ints.Count + _bools.Count + _bytes.Count > 0;

    public void SetFloat(IGameOptions options, FloatOptionNames name, float value)
    {
        var current = options.GetFloat(name);
        if (current == value) return;
        _floats.TryAdd(name, current);
        options.SetFloat(name, value);
    }

    public void SetInt(IGameOptions options, Int32OptionNames name, int value)
    {
        var current = options.GetInt(name);
        if (current == value) return;
        _ints.TryAdd(name, current);
        options.SetInt(name, value);
    }

    public void SetBool(IGameOptions options, BoolOptionNames name, bool value)
    {
        var current = options.GetBool(name);
        if (current == value) return;
        _bools.TryAdd(name, current);
        options.SetBool(name, value);
    }

    public void SetByte(IGameOptions options, ByteOptionNames name, byte value)
    {
        var current = options.GetByte(name);
        if (current == value) return;
        _bytes.TryAdd(name, current);
        options.SetByte(name, value);
    }

    public void Restore(IGameOptions options)
    {
        foreach (var (name, value) in _floats) options.SetFloat(name, value);
        foreach (var (name, value) in _ints) options.SetInt(name, value);
        foreach (var (name, value) in _bools) options.SetBool(name, value);
        foreach (var (name, value) in _bytes) options.SetByte(name, value);
    }
}
