using Godot;

namespace FishUI;

/// <summary>
/// A layer drawn over a whole glass panel and cut to its rounded corners. It covers the panel's full
/// rectangle even where a container insets its children, and hides itself in the Simple style. It is
/// added as an internal child, so code that walks the panel's children never meets it.
/// </summary>
public abstract partial class PanelLayer : Control
{
    private static readonly Rect2 UnitUv = new(0, 0, 1, 1);

    protected readonly ShaderMaterial Shading;
    private Control _panel;

    protected PanelLayer(string shaderPath)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Shading = new ShaderMaterial { Shader = GD.Load<Shader>(shaderPath) };
        Material = Shading;
        ItemRectChanged += QueueRedraw;
    }

    private float? _cornerRadius;

    /// <summary>The panel's corner radius. Null, as it starts, follows Ui.PanelRadius.</summary>
    public float? CornerRadius
    {
        set
        {
            _cornerRadius = value;
            ApplyCorners();
        }
    }

    private void ApplyCorners() => Shading.SetShaderParameter("corner_radius", _cornerRadius ?? Ui.PanelRadius);

    protected void AddTo(Control panel, InternalMode place)
    {
        panel.AddChild(this, false, place);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _EnterTree()
    {
        _panel = GetParent() as Control;
        if (_panel != null) { _panel.Resized += QueueRedraw; }
        Appearance.Changed += Restyle;
        Restyle();
    }

    public override void _ExitTree()
    {
        if (_panel != null) { _panel.Resized -= QueueRedraw; }
        _panel = null;
        Appearance.Changed -= Restyle;
    }

    public override void _Draw()
    {
        if (_panel == null) { return; }
        // The styles' own light shaders share one name for the size with cards and buttons.
        Shading.SetShaderParameter("panel_size", _panel.Size);
        Shading.SetShaderParameter("box_size", _panel.Size);
        // Clipping would pin every pixel to the middle of the one-pixel texture.
        DrawTextureRectRegion(WhitePixel, new Rect2(-Position, _panel.Size), UnitUv, clipUV: false);
    }

    protected virtual void Restyle()
    {
        Visible = !Appearance.IsSimple;
        ApplyCorners();
    }

    private static ImageTexture _white;

    internal static ImageTexture WhitePixel
    {
        get
        {
            if (_white == null)
            {
                var image = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
                image.Fill(Colors.White);
                _white = ImageTexture.CreateFromImage(image);
            }
            return _white;
        }
    }
}
