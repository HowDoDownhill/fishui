using System.Collections.Generic;
using Godot;

namespace FishUI;

/// <summary>Retro's monospaced lettering. It stands in for every font of the theme while that style is in use.</summary>
internal static class StyleFonts
{
    private const string Medium = FishPaths.Assets + "fonts/JetBrainsMono-Medium.ttf";
    private const string Bold = FishPaths.Assets + "fonts/JetBrainsMono-Bold.ttf";

    // The letters are wider than the theme's own, so they stand a little closer. A row then holds about as much text.
    private const int Spacing = -1;

    private static readonly List<(string Name, string Type, Font Font)> Own = new();
    private static Font _ownDefault;
    private static bool _applied;

    public static void Apply(Theme theme)
    {
        if (StyleParts.IsRetro == _applied) { return; }
        _applied = StyleParts.IsRetro;
        if (_applied) { Replace(theme); }
        else { Restore(theme); }
    }

    private static void Replace(Theme theme)
    {
        Own.Clear();
        _ownDefault = theme.DefaultFont;
        foreach (var type in theme.GetFontTypeList())
        {
            foreach (var name in theme.GetFontList(type)) { Own.Add((name, type, theme.GetFont(name, type))); }
        }

        if (_ownDefault != null) { theme.DefaultFont = Mono(Medium, _ownDefault); }
        foreach (var (name, type, font) in Own) { theme.SetFont(name, type, Mono(type is "CaptionLabel" ? Medium : Bold, font)); }
    }

    private static void Restore(Theme theme)
    {
        if (_ownDefault != null) { theme.DefaultFont = _ownDefault; }
        foreach (var (name, type, font) in Own) { theme.SetFont(name, type, font); }
        Own.Clear();
        _ownDefault = null;
    }

    // Letters it lacks, such as Japanese, come from the font it stands in for.
    private static FontVariation Mono(string path, Font own) => new()
    {
        BaseFont = GD.Load<Font>(path),
        SpacingGlyph = Spacing,
        Fallbacks = new Godot.Collections.Array<Font> { own },
        // Joins such as an arrow made from "->" belong in code.
        OpentypeFeatures = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("calt"), 0 } },
    };
}
