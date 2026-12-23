using Godot;

namespace FishUI;

public static class FocusHighlight
{
    private const int CornerRadius = Ui.Radius;
    private const int CardCornerRadius = 12;
    private const int LiftShadowSize = 10;
    private const int LiftShadowDrop = 4;

    // How far the ring sits outside a card. The carousel's card ring uses the same gap.
    public const int RingGap = 4;

    // One style for every selection indicator, recoloured in place when the appearance changes.
    public static readonly StyleBoxFlat IndicatorStyle = CreateIndicatorStyle();

    // A selected card gets a soft shadow around it and no fill.
    public static readonly StyleBoxFlat RingStyle = CreateRingStyle();

    // Bumped by Restyle, so indicators know to redraw with the new colours.
    public static int StyleVersion { get; private set; }

    public static StyleBoxFlat CreateStyle(float horizontalPadding = -1, float verticalPadding = -1)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(1, 1, 1, 0),
            BorderColor = new Color(1, 1, 1, 0),
            DrawCenter = false,
            AntiAliasing = true
        };

        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(CornerRadius);

        if (horizontalPadding >= 0)
        {
            style.ContentMarginLeft = horizontalPadding;
            style.ContentMarginRight = horizontalPadding;
        }

        if (verticalPadding >= 0)
        {
            style.ContentMarginTop = verticalPadding;
            style.ContentMarginBottom = verticalPadding;
        }

        return style;
    }

    private static StyleBoxFlat CreateIndicatorStyle()
    {
        var style = new StyleBoxFlat
        {
            DrawCenter = true,
            AntiAliasing = true
        };

        style.SetCornerRadiusAll(CornerRadius);
        ApplyIndicatorColors(style);
        return style;
    }

    private static StyleBoxFlat CreateRingStyle()
    {
        var style = new StyleBoxFlat
        {
            DrawCenter = false,
            AntiAliasing = true
        };

        style.SetCornerRadiusAll(CardCornerRadius);
        ApplyLiftShadow(style);
        return style;
    }

    // The selection on a button or row is a raised face: a soft rounded wash with a light shadow
    // under it and no outline. Cards lift themselves and get the deeper shadow.
    public static void Restyle()
    {
        ApplyIndicatorColors(IndicatorStyle);
        ApplyLiftShadow(RingStyle);
        StyleVersion++;
    }

    private static void ApplyIndicatorColors(StyleBoxFlat style)
    {
        style.BgColor = Appearance.Overlay(0.16f, 0.10f);
        style.SetBorderWidthAll(0);
        style.ShadowColor = new Color(0, 0, 0, Appearance.IsLight ? 0.12f : 0.28f);
        style.ShadowSize = 8;
        style.ShadowOffset = new Vector2(0, 3);
    }

    private static void ApplyLiftShadow(StyleBoxFlat style)
    {
        style.ShadowColor = new Color(0, 0, 0, Appearance.IsLight ? 0.18f : 0.4f);
        style.ShadowSize = LiftShadowSize;
        style.ShadowOffset = new Vector2(0, LiftShadowDrop);
    }

    public static void Set(Control item, Control area, bool focused)
    {
        SelectionHighlighter.Set(item, area, focused);
    }
}
