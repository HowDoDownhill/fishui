using System;
using Godot;

namespace FishUI;

/// <summary>
/// What each style makes of the shared pieces: panels, their light and shadow, buttons, cards and the
/// marker for the current page. The pieces ask here and keep no style of their own.
/// </summary>
internal static class StyleParts
{
    private const string Shaders = FishPaths.Assets + "shaders/";
    private const string CrystalLight = Shaders + "crystal_light.gdshader";
    private const string LineLight = Shaders + "line_light.gdshader";

    // The hard shadow of a Retro panel fits the gap between two panels.
    private const int RetroPanelDrop = 6;
    private const int RetroButtonDrop = 4;
    private const int RetroCardDrop = 5;
    private const int RetroLine = 3;

    private static string Style => Appearance.Style;
    private static bool Light => Appearance.IsLight;

    public static bool IsRetro => Style == Appearance.RetroStyle;

    // The styles whose panels read the screen behind them.
    public static bool FrostsPanels => Style is Appearance.GlassStyle or Appearance.CrystalStyle;

    // The styles that mark a selected card with a ring as well as by lifting it.
    public static bool RingsCards => Style is Appearance.NeonStyle or Appearance.OutlineStyle or Appearance.RetroStyle;

    // ---- Panels ----

    public static string PanelShader => Style switch
    {
        Appearance.GlassStyle => FishPaths.MicaShader,
        Appearance.CrystalStyle => Shaders + "crystal_panel.gdshader",
        Appearance.NeonStyle or Appearance.OutlineStyle => Shaders + "clear_panel.gdshader",
        _ => FishPaths.FlatPanelShader,
    };

    /// <summary>The panel material's colour. Its alpha is how much of it covers the background.</summary>
    public static Color PanelColor(Palette colors, Color surface, Color darkest) => Style switch
    {
        // Frost over a dark palette tints toward its darkest colour; over a light one, toward its background.
        Appearance.GlassStyle => new Color(Light ? colors.Bg : darkest, colors.Panel.A),
        Appearance.CrystalStyle => new Color(Light ? colors.Bg.Lerp(Colors.White, 0.5f) : colors.Bg.Darkened(0.35f), Light ? 0.38f : 0.34f),
        Appearance.NeonStyle => new Color(Light ? colors.Bg.Lerp(Colors.White, 0.75f) : colors.Bg.Darkened(0.45f), 0.88f),
        Appearance.OutlineStyle => new Color(Light ? colors.Bg.Lerp(Colors.White, 0.3f) : colors.Bg.Darkened(0.2f), 0.58f),
        _ => surface,
    };

    /// <summary>A solid surface in the style's own shade. Retro's is darker, so its borders and text stand out.</summary>
    public static Color Surface(Palette colors, Color surface) =>
        IsRetro && !Light ? Color.FromHsv(surface.H, Mathf.Min(surface.S * 1.3f, 1.0f), Mathf.Max(surface.V * 0.68f, 0.13f)) : surface;

    /// <summary>The inside of a card before its artwork loads, or when it has none.</summary>
    public static Color BlankCard => IsRetro ? Appearance.SurfaceStyle.BgColor : new Color(0, 0, 0, Light ? 0.07f : 0.25f);

    /// <summary>The colour of Retro's thick borders, and of Outline's thin ones at a lower alpha.</summary>
    private static Color Ink => Light ? new Color(0.13f, 0.14f, 0.17f) : new Color(0.86f, 0.88f, 0.92f);

    // A tube's own colour. The accent is pale on dark palettes, and a glow needs more hue than that.
    private static Color Tube => Appearance.Accent.S < 0.15f || Light ? Appearance.Accent : Color.FromHsv(Appearance.Accent.H, 0.62f, 1.0f);

    /// <summary>The light resting on a panel. PanelLight calls it for its material.</summary>
    public static void LightPanel(ShaderMaterial light)
    {
        switch (Style)
        {
            case Appearance.CrystalStyle:
                Use(light, CrystalLight);
                light.SetShaderParameter("rim", Light ? 0.75f : 0.26f);
                light.SetShaderParameter("top_edge", Light ? 0.25f : 0.52f);
                light.SetShaderParameter("foot_glow", Light ? 0.34f : 0.13f);
                light.SetShaderParameter("foot_height", 60.0f);
                light.SetShaderParameter("shine", 0.0f);
                light.SetShaderParameter("hairline", Light ? 0.16f : 0.0f);
                break;
            case Appearance.NeonStyle:
                Line(light, Tube, Light ? 2.0f : 2.4f, Light ? 0.0f : 0.5f, new Color(Tube, Light ? 0.10f : 0.20f), 30.0f);
                break;
            case Appearance.OutlineStyle:
                Line(light, new Color(Ink, Light ? 0.85f : 0.42f), 1.0f, 0.0f, new Color(Ink, 0.0f), 1.0f);
                break;
            case Appearance.RetroStyle:
                Line(light, Ink, RetroLine, 0.0f, new Color(Ink, 0.0f), 1.0f);
                break;
            default:
                Use(light, Shaders + "panel_light.gdshader");
                light.SetShaderParameter("top_light", Light ? 0.16f : 0.045f);
                light.SetShaderParameter("foot_shade", Light ? 0.08f : 0.22f);
                break;
        }
    }

    /// <summary>The shadow behind a panel. Color, size and offset are what the app asked for, and Glass uses them as they are.</summary>
    public static StyleBoxFlat PanelShadow(int radius, Color color, int size, Vector2 offset)
    {
        var box = Ui.Box(new Color(0, 0, 0, 0), radius);
        // A clear panel would show a shadow drawn under it, so these are hollow and stay centred.
        box.DrawCenter = Style is not (Appearance.CrystalStyle or Appearance.NeonStyle);
        switch (Style)
        {
            case Appearance.CrystalStyle:
                Glow(box, color, size);
                break;
            case Appearance.NeonStyle:
                Glow(box, new Color(Tube, Light ? 0.30f : 0.42f), size);
                break;
            case Appearance.OutlineStyle:
                break;
            case Appearance.RetroStyle:
                Drop(box, RetroPanelDrop, Light ? 0.32f : 0.6f);
                break;
            default:
                (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (color, size, offset);
                break;
        }
        return box;
    }

    /// <summary>How strongly an artwork's colour washes over the panel that shows it.</summary>
    public static float TintStrength => Style switch
    {
        Appearance.CrystalStyle => 0.16f,
        Appearance.NeonStyle or Appearance.OutlineStyle => 0.07f,
        _ => 0.11f,
    };

    // ---- Buttons and rows ----

    /// <summary>The bar behind Retro's selection. Its text is dark on every palette.</summary>
    private static Color Bar => Appearance.Accent.S < 0.15f
        ? (Light ? new Color(0.78f, 0.79f, 0.82f) : new Color(0.85f, 0.86f, 0.9f))
        : Light ? Color.FromHsv(Appearance.Accent.H, 0.42f, 0.97f) : Appearance.Accent;

    /// <summary>
    /// What the selected item's own drawing is multiplied by, so its light text turns dark on Retro's
    /// bar. White leaves it alone.
    /// </summary>
    public static Color SelectedInk => IsRetro && !Light ? new Color(0.09f, 0.09f, 0.11f) : Colors.White;

    private static ShaderMaterial _selectedLogo;

    /// <summary>What a logo wears on Retro's bar: its white and grey parts turn dark and its colours stay.</summary>
    public static ShaderMaterial SelectedLogo
    {
        get
        {
            if (_selectedLogo == null)
            {
                _selectedLogo = new ShaderMaterial { Shader = Appearance.LogoMaterial.Shader };
                _selectedLogo.SetShaderParameter("strength", 1.0f);
                _selectedLogo.SetShaderParameter("ink_color", new Color(0.09f, 0.09f, 0.11f));
            }
            return _selectedLogo;
        }
    }

    /// <summary>The face of the selected button or row, under its light.</summary>
    public static void StyleFace(StyleBoxFlat box)
    {
        box.SetCornerRadiusAll(Ui.Radius);
        box.SetBorderWidthAll(0);
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, 0), 0, Vector2.Zero);
        switch (Style)
        {
            case Appearance.CrystalStyle:
                box.BgColor = Appearance.Overlay(0.13f, 0.0f);
                if (Light) { box.BgColor = new Color(1, 1, 1, 0.42f); }
                (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, Light ? 0.15f : 0.30f), 6, new Vector2(0, 2));
                break;
            case Appearance.NeonStyle:
                box.BgColor = new Color(Tube, Light ? 0.10f : 0.13f);
                Glow(box, new Color(Tube, Light ? 0.38f : 0.5f), 7);
                break;
            case Appearance.OutlineStyle:
                box.BgColor = new Color(Appearance.Accent, 0.07f);
                break;
            case Appearance.RetroStyle:
                box.BgColor = Bar;
                box.SetBorderWidthAll(RetroLine);
                box.BorderColor = Light ? Ink : Bar.Lightened(0.45f);
                break;
            default:
                box.BgColor = Appearance.Overlay(0.16f, 0.03f);
                (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, Light ? 0.16f : 0.34f), 6, new Vector2(0, 2));
                break;
        }
    }

    /// <summary>The light on the selected button or row. Lift runs from 0 to 1 as it settles.</summary>
    public static void LightFace(ShaderMaterial light, float lift)
    {
        switch (Style)
        {
            case Appearance.CrystalStyle:
                Use(light, CrystalLight);
                light.SetShaderParameter("rim", Light ? 0.85f : 0.40f);
                light.SetShaderParameter("top_edge", Light ? 0.15f : 0.45f);
                light.SetShaderParameter("foot_glow", (Light ? 0.4f : 0.24f) * lift);
                light.SetShaderParameter("foot_height", 26.0f);
                light.SetShaderParameter("shine", Light ? 0.35f : 0.12f);
                light.SetShaderParameter("hairline", Light ? 0.22f : 0.0f);
                light.SetShaderParameter("lift", lift);
                break;
            case Appearance.NeonStyle:
                Line(light, Tube, 2.4f, Light ? 0.0f : 0.7f, new Color(Tube, Light ? 0.22f : 0.38f), 18.0f);
                light.SetShaderParameter("drawn", lift);
                light.SetShaderParameter("head", Light ? 0.0f : 1.0f);
                break;
            case Appearance.OutlineStyle:
                Line(light, Appearance.Accent, 2.0f, 0.0f, new Color(Ink, 0.0f), 1.0f);
                light.SetShaderParameter("drawn", lift);
                light.SetShaderParameter("head", 0.0f);
                break;
            default:
                Use(light, Shaders + "button_light.gdshader");
                light.SetShaderParameter("lift", lift);
                light.SetShaderParameter("top_light", Light ? 0.3f : 0.08f);
                light.SetShaderParameter("foot_shade", Light ? 0.08f : 0.16f);
                light.SetShaderParameter("shine_strength", Light ? 0.4f : 0.16f);
                light.SetShaderParameter("rim_strength", Light ? 0.7f : 0.38f);
                break;
        }
    }

    /// <summary>The hard shadow Retro's selected button stands on and is pressed into.</summary>
    public static StyleBoxFlat FaceDrop()
    {
        var box = Ui.Box(new Color(0, 0, 0, Light ? 0.4f : 0.65f), 0);
        return box;
    }

    public static Vector2 FaceDropOffset => new(RetroButtonDrop, RetroButtonDrop);

    /// <summary>The box behind the list button for the page or section being shown.</summary>
    public static StyleBoxFlat Marker()
    {
        var box = Ui.Box(Appearance.AccentWash, padX: 18, padY: 8);
        switch (Style)
        {
            case Appearance.CrystalStyle:
                box.BgColor = new Color(box.BgColor, box.BgColor.A * 0.7f);
                box.SetBorderWidthAll(1);
                box.BorderColor = new Color(1, 1, 1, Light ? 0.7f : 0.28f);
                break;
            case Appearance.NeonStyle:
                box.BgColor = new Color(Tube, Light ? 0.10f : 0.12f);
                box.SetBorderWidthAll(2);
                box.BorderColor = new Color(Tube, Light ? 0.6f : 0.55f);
                break;
            case Appearance.OutlineStyle:
                box.BgColor = new Color(0, 0, 0, 0);
                box.BorderWidthBottom = 2;
                box.BorderColor = Appearance.Accent;
                break;
            case Appearance.RetroStyle:
                box.BgColor = Appearance.Overlay(0.08f, 0.07f);
                box.BorderWidthLeft = 8;
                box.BorderColor = Appearance.Accent;
                break;
        }
        return box;
    }

    /// <summary>A list button while it is held down, on top of its selected face.</summary>
    public static Color PressedColor => Style switch
    {
        Appearance.NeonStyle => new Color(Tube, 0.3f),
        Appearance.OutlineStyle => new Color(Appearance.Accent, 0.22f),
        // The box moves into its shadow, which shows the press.
        Appearance.RetroStyle => new Color(0, 0, 0, 0),
        _ => Appearance.Overlay(0.18f, 0.1f),
    };

    // ---- Cards ----

    public const int CardShadowSize = 9;
    public const int CardShadowDrop = 4;

    /// <summary>The shadow under a card. It grows with the card as it lifts.</summary>
    public static void CardShadow(StyleBoxFlat box, int size)
    {
        box.SetCornerRadiusAll(Ui.CardRadius);
        box.BgColor = new Color(0, 0, 0, 0);
        box.SetBorderWidthAll(0);
        box.SetExpandMarginAll(0);
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, 0), 0, Vector2.Zero);
        switch (Style)
        {
            case Appearance.OutlineStyle:
                break;
            case Appearance.RetroStyle:
                Drop(box, RetroCardDrop, Light ? 0.32f : 0.6f);
                break;
            default:
                (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, Light ? 0.2f : 0.45f), size, new Vector2(0, CardShadowDrop));
                break;
        }
    }

    /// <summary>The face of a card that has no cover, solid enough for its name to stay readable over other cards.</summary>
    public static void CardFace(StyleBoxFlat box)
    {
        box.SetCornerRadiusAll(Ui.CardRadius);
        var panel = PanelColor(Appearance.Current, Appearance.SurfaceStyle.BgColor, Appearance.Current.Bg);
        box.BgColor = Style switch
        {
            Appearance.NeonStyle or Appearance.OutlineStyle => new Color(panel, 0.9f),
            Appearance.RetroStyle => panel,
            _ => Light ? new Color(1, 1, 1, 0.85f) : new Color(0.04f, 0.05f, 0.08f, 0.85f),
        };
    }

    /// <summary>What a selected card gets around it. It is drawn FocusHighlight.RingGap outside the card.</summary>
    public static void StyleRing(StyleBoxFlat box, int size, int drop)
    {
        box.SetCornerRadiusAll(Ui.CardRadius);
        box.SetBorderWidthAll(0);
        box.SetExpandMarginAll(0);
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, 0), 0, Vector2.Zero);
        switch (Style)
        {
            case Appearance.NeonStyle:
                // The glow starts at the card itself, so it stays within the room lists leave for a shadow.
                box.SetExpandMarginAll(-FocusHighlight.RingGap);
                Glow(box, new Color(Tube, Light ? 0.55f : 0.75f), size + FocusHighlight.RingGap);
                break;
            case Appearance.OutlineStyle:
                box.SetBorderWidthAll(2);
                box.BorderColor = Appearance.Accent;
                break;
            case Appearance.RetroStyle:
                box.SetBorderWidthAll(FocusHighlight.RingGap);
                box.BorderColor = Appearance.Accent;
                break;
            default:
                (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, Light ? 0.18f : 0.4f), size, new Vector2(0, drop));
                break;
        }
    }

    /// <summary>The light on a card, over its artwork. Lift runs from 0 to 1 as the card is selected.</summary>
    public static void LightCard(ShaderMaterial light, float lift)
    {
        switch (Style)
        {
            case Appearance.CrystalStyle:
                Use(light, CrystalLight);
                light.SetShaderParameter("rim", Mathf.Lerp(0.30f, 0.62f, lift));
                light.SetShaderParameter("top_edge", Mathf.Lerp(0.40f, 0.38f, lift));
                light.SetShaderParameter("foot_glow", Mathf.Lerp(0.10f, 0.26f, lift));
                light.SetShaderParameter("foot_height", 70.0f);
                light.SetShaderParameter("shine", Mathf.Lerp(0.15f, 0.24f, lift));
                light.SetShaderParameter("hairline", 0.0f);
                light.SetShaderParameter("lift", lift);
                break;
            case Appearance.NeonStyle:
                Line(light, new Color(Tube, Mathf.Lerp(0.42f, 1.0f, lift)), Mathf.Lerp(1.6f, 3.2f, lift), Light ? 0.0f : lift * 0.7f, new Color(Tube, lift * 0.45f), 26.0f);
                break;
            case Appearance.OutlineStyle:
                Line(light, new Color(Ink, Mathf.Lerp(0.5f, 0.0f, lift)), 1.0f, 0.0f, new Color(Ink, 0.0f), 1.0f);
                break;
            case Appearance.RetroStyle:
                Line(light, new Color(0.03f, 0.03f, 0.05f, 0.85f), RetroLine, 0.0f, new Color(Ink, 0.0f), 1.0f);
                break;
            default:
                Use(light, Shaders + "card_shine.gdshader");
                light.SetShaderParameter("lift", lift);
                break;
        }
    }

    // ---- Small controls ----

    /// <summary>The inside and border of a text field at rest. Glass and Simple keep the field as it comes.</summary>
    public static void StyleField(StyleBoxFlat box, Color glassColor)
    {
        box.BgColor = Style switch
        {
            Appearance.CrystalStyle => Light ? new Color(1, 1, 1, 0.45f) : new Color(1, 1, 1, 0.08f),
            Appearance.NeonStyle => new Color(Tube, 0.06f),
            Appearance.OutlineStyle => new Color(0, 0, 0, 0),
            Appearance.RetroStyle => Light ? Colors.White : new Color(0, 0, 0, 0.45f),
            _ => glassColor,
        };
        var (width, color) = Edge;
        if (width == 0) { return; }
        box.SetBorderWidthAll(width);
        box.BorderColor = color;
    }

    /// <summary>The thin edge of a text field or bar at rest.</summary>
    private static (int Width, Color Color) Edge => Style switch
    {
        Appearance.CrystalStyle => (1, Light ? new Color(0, 0, 0, 0.14f) : new Color(1, 1, 1, 0.22f)),
        Appearance.NeonStyle => (1, new Color(Tube, 0.45f)),
        Appearance.OutlineStyle => (1, new Color(Ink, 0.5f)),
        Appearance.RetroStyle => (2, Ink),
        _ => (0, new Color(0, 0, 0, 0)),
    };

    public static void StyleProgress(StyleBoxFlat track, StyleBoxFlat fill)
    {
        var (_, edge) = Edge;
        track.BgColor = Style == Appearance.OutlineStyle ? new Color(0, 0, 0, 0) : Appearance.Overlay(0.1f, 0.1f);
        track.SetBorderWidthAll(Style is Appearance.OutlineStyle or Appearance.RetroStyle ? 1 : 0);
        track.BorderColor = edge;
        fill.BgColor = Style == Appearance.NeonStyle ? Tube : Appearance.Accent;
        fill.ShadowColor = Style switch
        {
            Appearance.OutlineStyle or Appearance.RetroStyle => new Color(0, 0, 0, 0),
            Appearance.NeonStyle => new Color(Tube, Light ? 0.4f : 0.6f),
            _ => new Color(Appearance.Accent, Light ? 0.2f : 0.35f),
        };
        fill.ShadowSize = Style == Appearance.NeonStyle ? 6 : 3;
    }

    /// <summary>The panel behind a form, a plain box with no shader.</summary>
    public static void StyleSurface(StyleBoxFlat box, Color surface)
    {
        box.SetCornerRadiusAll(Ui.PanelRadius);
        box.BgColor = surface;
        var (width, edge) = Edge;
        box.SetBorderWidthAll(IsRetro ? RetroLine : width);
        box.BorderColor = edge;
        var shadowless = Style is Appearance.OutlineStyle or Appearance.RetroStyle;
        box.ShadowSize = shadowless ? 0 : 5;
        box.ShadowOffset = Style == Appearance.NeonStyle ? Vector2.Zero : new Vector2(0, 2);
        box.ShadowColor = Style == Appearance.NeonStyle ? new Color(Tube, 0.35f) : new Color(0, 0, 0, Light ? 0.12f : 0.3f);
    }

    /// <summary>The switch as an SVG, 46 by 26. Null keeps the round one Glass and Simple share.</summary>
    public static string Switch(int width, int height, bool on, bool right, float opacity)
    {
        if (Style is Appearance.GlassStyle or Appearance.SimpleStyle or Appearance.CrystalStyle) { return null; }
        var square = Ui.Radius == 0;
        var line = IsRetro ? RetroLine : 2;
        var color = Style switch
        {
            Appearance.RetroStyle => Ink,
            Appearance.NeonStyle => on ? Tube : new Color(Ink, 0.5f),
            _ => on ? Appearance.Accent : new Color(Ink, 0.55f),
        };
        var track = IsRetro && on ? Appearance.Accent : color;
        var trackOpacity = IsRetro ? (on ? 1.0f : 0.0f) : on ? 0.22f : 0.0f;
        var knob = height - line * 2 - 6;
        var knobX = right ? width - line - 3 - knob : line + 3;
        var round = square ? 0 : height / 2.0f - line / 2.0f;
        var knobRound = square ? 0 : knob / 2.0f;
        // Invariant formatting: a comma decimal separator would break the SVG.
        return FormattableString.Invariant($"<rect x='{line / 2.0f}' y='{line / 2.0f}' width='{width - line}' height='{height - line}' rx='{round}' fill='#{track.ToHtml(false)}' fill-opacity='{trackOpacity * opacity:0.##}' stroke='#{color.ToHtml(false)}' stroke-width='{line}' stroke-opacity='{color.A * opacity:0.##}'/>")
            + FormattableString.Invariant($"<rect x='{knobX}' y='{line + 3}' width='{knob}' height='{knob}' rx='{knobRound}' fill='#{color.ToHtml(false)}' fill-opacity='{color.A * opacity:0.##}'/>");
    }

    /// <summary>The slices of the radial menu: fill, line colour and line width.</summary>
    public static (Color Fill, Color Line, float Width) Slice(bool selected)
    {
        var solid = Appearance.SurfaceStyle.BgColor;
        if (Style is Appearance.CrystalStyle or Appearance.NeonStyle or Appearance.OutlineStyle) { solid = PanelColor(Appearance.Current, solid, solid); }
        var surface = new Color(solid, 0.94f);
        var faint = new Color(Appearance.BodyText, 0.22f);
        return Style switch
        {
            Appearance.CrystalStyle => selected
                ? (surface.Lerp(Colors.White, Light ? 0.6f : 0.22f), new Color(1, 1, 1, 0.9f), 3)
                : (new Color(surface, 0.8f), new Color(1, 1, 1, Light ? 0.8f : 0.32f), 1.5f),
            Appearance.NeonStyle => selected
                ? (surface.Lerp(Tube, 0.28f), Light ? Tube : Tube.Lerp(Colors.White, 0.45f), 4)
                : (new Color(surface, 0.96f), new Color(Tube, 0.5f), 2),
            Appearance.OutlineStyle => selected
                ? (surface.Lerp(Appearance.Accent, 0.12f), Appearance.Accent, 3)
                : (new Color(surface, 0.9f), new Color(Ink, 0.45f), 1),
            Appearance.RetroStyle => selected ? (Bar, Ink, RetroLine) : (new Color(surface, 1.0f), Ink, RetroLine),
            _ => selected ? (surface.Lerp(Appearance.Accent, 0.3f), Appearance.Accent, 3) : (surface, faint, 1.5f),
        };
    }

    /// <summary>The text on a marked slice of the radial menu.</summary>
    public static Color SliceText => IsRetro ? new Color(0.06f, 0.06f, 0.08f) : Appearance.StrongText;

    // ---- Shared ----

    private static void Glow(StyleBoxFlat box, Color color, int size)
    {
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (color, size, Vector2.Zero);
    }

    // A box shadow is always soft, so a hard one is the box itself, moved down and right.
    private static void Drop(StyleBoxFlat box, int by, float alpha)
    {
        box.BgColor = new Color(0, 0, 0, alpha);
        box.ExpandMarginLeft = box.ExpandMarginTop = -by;
        box.ExpandMarginRight = box.ExpandMarginBottom = by;
    }

    private static void Line(ShaderMaterial light, Color line, float width, float core, Color glow, float reach)
    {
        Use(light, LineLight);
        light.SetShaderParameter("line_color", line);
        light.SetShaderParameter("line_width", width);
        light.SetShaderParameter("core", core);
        light.SetShaderParameter("glow_color", glow);
        light.SetShaderParameter("glow_reach", reach);
        light.SetShaderParameter("drawn", 1.0f);
        light.SetShaderParameter("head", 0.0f);
    }

    private static void Use(ShaderMaterial material, string path)
    {
        var shader = GD.Load<Shader>(path);
        if (material.Shader != shader) { material.Shader = shader; }
    }
}
