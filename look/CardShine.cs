using System;
using System.Globalization;
using System.Linq;
using Godot;

namespace FishUI;

/// <summary>
/// A glass shine over a card. Light crosses the card once when the card is selected or the mouse
/// reaches it, and a faint gloss stays until it is left. Add it over the artwork, inside whatever
/// cuts the artwork to rounded corners.
/// </summary>
public partial class CardShine : ColorRect
{
    private const double SweepSeconds = 0.85;
    private const double GlossSeconds = 0.2;

    private static Shader _shader;

    // --shine-at=0.5 after the -- on the command line holds the glint in place, for a still picture.
    private static readonly float? HeldAt = ReadHeldAt();

    private readonly ShaderMaterial _material;
    private Tween _sweep;
    private Tween _gloss;
    private bool _selected;
    private bool _hovered;

    public CardShine()
    {
        Name = "CardShine";
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _shader ??= GD.Load<Shader>("res://addons/fishui/assets/shaders/card_shine.gdshader");
        _material = new ShaderMaterial { Shader = _shader };
        Material = _material;
        Resized += TakeSize;
    }

    /// <summary>The radius of the card's corners, for the light along its edge.</summary>
    public float CornerRadius
    {
        set => _material.SetShaderParameter("corner_radius", value);
    }

    /// <summary>Puts a shine over the artwork in clip, driven by the mouse over card. The app sets Selected.</summary>
    public static CardShine Attach(Control card, Control clip, float cornerRadius)
    {
        var shine = new CardShine { CornerRadius = cornerRadius };
        clip.AddChild(shine);
        shine.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        card.MouseEntered += () => shine.Hovered = true;
        card.MouseExited += () => shine.Hovered = false;
        return shine;
    }

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) { return; }
            _selected = value;
            Show(value);
        }
    }

    public bool Hovered
    {
        get => _hovered;
        set
        {
            if (_hovered == value) { return; }
            _hovered = value;
            Show(value);
        }
    }

    private void Show(bool arrived)
    {
        if (arrived) { Sweep(); }
        FadeGloss(_selected || _hovered);
    }

    private void Sweep()
    {
        _sweep?.Kill();
        if (HeldAt is float held)
        {
            SetSweep(held);
            return;
        }
        if (!IsInsideTree()) { return; }
        SetSweep(0.0f);
        _sweep = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _sweep.TweenMethod(Callable.From<float>(SetSweep), 0.0f, 1.0f, SweepSeconds);
    }

    private void FadeGloss(bool on)
    {
        _gloss?.Kill();
        if (on)
        {
            Visible = true;
            Modulate = Colors.White;
        }
        if (!IsInsideTree())
        {
            SetGloss(on ? 1.0f : 0.0f);
            Visible = on;
            return;
        }
        _gloss = CreateTween();
        _gloss.TweenMethod(Callable.From<float>(SetGloss), _glossNow, on ? 1.0f : 0.0f, GlossSeconds);
        if (on) { return; }
        // Leaving a card fades the glint out with the gloss, wherever it had got to.
        _gloss.Parallel().TweenProperty(this, "modulate:a", 0.0f, GlossSeconds);
        _gloss.TweenCallback(Callable.From(() => { _sweep?.Kill(); Visible = false; }));
    }

    private float _glossNow;

    private void SetGloss(float value)
    {
        _glossNow = value;
        _material.SetShaderParameter("gloss", value);
    }

    private void SetSweep(float value)
    {
        _material.SetShaderParameter("sweep", value);
    }

    private void TakeSize() => _material.SetShaderParameter("card_size", Size);

    private static float? ReadHeldAt()
    {
        const string prefix = "--shine-at=";
        string given = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith(prefix, StringComparison.Ordinal));
        return float.TryParse(given?[prefix.Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out float at) ? at : null;
    }
}
