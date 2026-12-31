using Godot;

namespace FishUI;

/// <summary>
/// A faint wash of an artwork's own colour over the glass panel that shows it. Call Display when the
/// artwork changes, and the colour moves across to the new one.
/// </summary>
public partial class PanelTint : PanelLayer
{
    private const double MoveSeconds = 0.4;

    private Texture2D _art;
    private Tween _move;

    private PanelTint() : base("res://addons/fishui/assets/shaders/panel_tint.gdshader")
    {
        Name = "PanelTint";
    }

    /// <summary>Tints a panel. Without a radius its corners follow Ui.PanelRadius.</summary>
    public static PanelTint Attach(Control panel, float? cornerRadius = null)
    {
        var tint = new PanelTint { CornerRadius = cornerRadius };
        tint.AddTo(panel, InternalMode.Front);
        return tint;
    }

    protected override void Restyle()
    {
        base.Restyle();
        Shading.SetShaderParameter("strength", StyleParts.TintStrength);
    }

    public void Display(Texture2D art)
    {
        if (art == _art) { return; }
        SetArt("from", _art);
        SetArt("to", art);
        _art = art;

        _move?.Kill();
        _move = null;
        if (!IsVisibleInTree())
        {
            SetBlend(1.0f);
            return;
        }
        SetBlend(0.0f);
        _move = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _move.TweenMethod(Callable.From<float>(SetBlend), 0.0f, 1.0f, MoveSeconds);
    }

    private void SetArt(string slot, Texture2D art)
    {
        if (art != null) { Shading.SetShaderParameter(slot + "_art", art); }
        else { Shading.SetShaderParameter(slot + "_art", default); }
        Shading.SetShaderParameter(slot + "_amount", art != null ? 1.0f : 0.0f);
    }

    private void SetBlend(float value)
    {
        Shading.SetShaderParameter("blend", value);
    }
}
