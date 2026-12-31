using Godot;

namespace FishUI;

/// <summary>The drop shadow behind a raised panel. MicaShadow adds it, and it keeps to the panel's corners when the style changes them.</summary>
internal partial class PanelShadow : Panel
{
    private Control _panel;
    private Color _color;
    private int _size;
    private Vector2 _offset;

    public void Show(Control panel, Color color, int size, Vector2 offset)
    {
        (_panel, _color, _size, _offset) = (panel, color, size, offset);
        Restyle();
    }

    public override void _EnterTree()
    {
        Appearance.Changed += Restyle;
        Restyle();
    }

    public override void _ExitTree() => Appearance.Changed -= Restyle;

    private void Restyle()
    {
        if (_panel == null) { return; }
        AddThemeStyleboxOverride("panel", StyleParts.PanelShadow(MicaShadow.RadiusOf(_panel), _color, _size, _offset));
        if (_panel.Material == Ui.Mica) { PanelLight.Attach(_panel, MicaShadow.RadiusOf(_panel)); }
    }
}
