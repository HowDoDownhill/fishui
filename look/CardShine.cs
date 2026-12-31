using Godot;

namespace FishUI;

/// <summary>
/// The light on a card. Glass has a shine on the top left corner, and other styles draw their own edge. It is there on every card, and slides a little
/// further over the card while the card is selected or under the mouse. Add it over the artwork,
/// inside whatever cuts the artwork to rounded corners.
/// </summary>
public partial class CardShine : ColorRect
{
    private const double MoveSeconds = 0.28;

    private static Shader _shader;

    private readonly ShaderMaterial _material;
    private float? _cornerRadius;
    private Tween _move;
    private float _lift;
    private bool _selected;
    private bool _hovered;

    public CardShine()
    {
        Name = "CardShine";
        MouseFilter = MouseFilterEnum.Ignore;
        _shader ??= GD.Load<Shader>("res://addons/fishui/assets/shaders/card_shine.gdshader");
        _material = new ShaderMaterial { Shader = _shader };
        Material = _material;
        Resized += () =>
        {
            _material.SetShaderParameter("card_size", Size);
            _material.SetShaderParameter("box_size", Size);
        };
    }

    /// <summary>The radius of the card's corners, for the light along its edge. Null, as it starts, follows Ui.CardRadius.</summary>
    public float? CornerRadius
    {
        set
        {
            _cornerRadius = value;
            Restyle();
        }
    }

    public override void _EnterTree()
    {
        Appearance.Changed += Restyle;
        Restyle();
    }

    public override void _ExitTree() => Appearance.Changed -= Restyle;

    private void Restyle()
    {
        _material.SetShaderParameter("corner_radius", _cornerRadius ?? Ui.CardRadius);
        StyleParts.LightCard(_material, _lift);
    }

    /// <summary>Puts a shine over the artwork in clip, driven by the mouse over card. The app sets Selected.</summary>
    public static CardShine Attach(Control card, Control clip, float? cornerRadius = null)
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
            _selected = value;
            Move();
        }
    }

    public bool Hovered
    {
        get => _hovered;
        set
        {
            _hovered = value;
            Move();
        }
    }

    private void Move()
    {
        _move?.Kill();
        _move = null;
        float target = _selected || _hovered ? 1.0f : 0.0f;
        if (Mathf.IsEqualApprox(_lift, target)) { return; }
        if (!IsInsideTree())
        {
            SetLift(target);
            return;
        }
        _move = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _move.TweenMethod(Callable.From<float>(SetLift), _lift, target, MoveSeconds);
    }

    private void SetLift(float value)
    {
        _lift = value;
        StyleParts.LightCard(_material, value);
    }
}
