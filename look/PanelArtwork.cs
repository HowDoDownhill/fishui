using Godot;

namespace FishUI;

/// <summary>
/// A picture across the top of a glass panel. It runs to the panel's edges, follows its top corners
/// and melts into the panel below, darkening toward the foot so a logo over it stays readable.
/// </summary>
public partial class PanelArtwork : TextureRect
{
    private readonly ShaderMaterial _material;
    private readonly float? _cornerRadius;

    /// <param name="cornerRadius">The panel's corner radius. Null follows Ui.PanelRadius.</param>
    public PanelArtwork(float? cornerRadius, float fadeHeight)
    {
        _cornerRadius = cornerRadius;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCovered;
        MouseFilter = MouseFilterEnum.Ignore;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://addons/fishui/assets/shaders/panel_artwork.gdshader") };
        _material.SetShaderParameter("fade_height", fadeHeight);
        Material = _material;
        Resized += () => _material.SetShaderParameter("art_size", Size);
    }

    public override void _EnterTree()
    {
        Appearance.Changed += Restyle;
        Restyle();
    }

    public override void _ExitTree() => Appearance.Changed -= Restyle;

    private void Restyle() => _material.SetShaderParameter("corner_radius", _cornerRadius ?? Ui.PanelRadius);
}
