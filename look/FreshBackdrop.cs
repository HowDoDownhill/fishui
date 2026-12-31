using Godot;

namespace FishUI;

/// <summary>
/// Lets one frosted panel blur what is on the screen right before it is drawn. Godot copies the
/// screen for frost once a frame, at the first frosted panel, so a menu that opens over a page with
/// frosted bars would otherwise show the page's background and none of its content. Each one costs a
/// copy of the screen while its panel shows, so it is for panels that lie over other content.
/// </summary>
public partial class FreshBackdrop : BackBufferCopy
{
    private const string NodeName = "FreshBackdrop";

    private bool _active = true;

    /// <summary>Off, the panel uses the copy made for the panels before it.</summary>
    public bool Active
    {
        get => _active;
        set { _active = value; Refresh(); }
    }

    public static FreshBackdrop Attach(Control panel)
    {
        if (panel.GetNodeOrNull<FreshBackdrop>(NodeName) is { } existing) { return existing; }

        // The clearer styles make a panel over other content more solid, so its text stays readable.
        panel.SetInstanceShaderParameter("floating", 1.0f);

        // Behind its parent, so the copy is made before the panel is drawn wherever it sits among the children.
        var backdrop = new FreshBackdrop { Name = NodeName, ShowBehindParent = true };
        panel.AddChild(backdrop, false, InternalMode.Front);
        return backdrop;
    }

    public override void _EnterTree()
    {
        Appearance.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => Appearance.Changed -= Refresh;

    // Only the styles that blur what is behind a panel need a copy.
    private void Refresh() => CopyMode = _active && StyleParts.FrostsPanels ? CopyModeEnum.Viewport : CopyModeEnum.Disabled;
}
