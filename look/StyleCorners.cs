namespace FishUI;

/// <summary>The corner radii of one style: buttons and other small boxes, panels and overlays, and cards.</summary>
public readonly record struct StyleCorners(int Button, int Panel, int Card)
{
    private static readonly StyleCorners Rounded = new(10, 14, 12);
    private static readonly StyleCorners Rounder = new(14, 22, 16);
    private static readonly StyleCorners Square = new(0, 0, 0);

    public static StyleCorners For(string style) => style switch
    {
        Appearance.CrystalStyle => Rounder,
        Appearance.OutlineStyle or Appearance.RetroStyle => Square,
        _ => Rounded,
    };
}
