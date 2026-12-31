using Godot;

namespace FishUI;

/// <summary>
/// Light resting on a glass panel, from the same top left corner as the cards: the cards' soft rim, a
/// soft wash at the top and a little shade at the foot. MicaShadow adds it to every frosted panel.
/// </summary>
public partial class PanelLight : PanelLayer
{
    private const string LightName = "PanelLight";
    private const string EdgeName = "PanelEdge";

    private PanelLight(string name) : base("res://addons/fishui/assets/shaders/panel_light.gdshader")
    {
        Name = name;
    }

    /// <summary>
    /// Lights a panel, under its content. Calling it again only updates the corners. Without a radius
    /// they follow Ui.PanelRadius.
    /// </summary>
    public static PanelLight Attach(Control panel, float? cornerRadius = null)
    {
        PanelLight light = panel.GetNodeOrNull<PanelLight>(LightName);
        if (light == null)
        {
            light = new PanelLight(LightName);
            light.AddTo(panel, InternalMode.Front);
        }
        light.CornerRadius = cornerRadius;
        return light;
    }

    /// <summary>
    /// Draws a panel's bright edge over its content, for a panel whose artwork runs to the edge.
    /// Pass the control holding the artwork when it lies beside the panel.
    /// </summary>
    public static void RaiseEdge(Control panel, float? cornerRadius = null, Control content = null)
    {
        Control holder = content ?? panel;
        if (holder.GetNodeOrNull(EdgeName) != null) { return; }
        Attach(panel, cornerRadius).Shading.SetShaderParameter("edge_strength", 0.0f);

        var edge = new PanelLight(EdgeName) { CornerRadius = cornerRadius };
        edge.Shading.SetShaderParameter("wash_strength", 0.0f);
        edge.AddTo(holder, InternalMode.Back);
    }

    protected override void Restyle()
    {
        base.Restyle();
        Shading.SetShaderParameter("top_light", Appearance.IsLight ? 0.16f : 0.045f);
        Shading.SetShaderParameter("foot_shade", Appearance.IsLight ? 0.08f : 0.22f);
    }
}
