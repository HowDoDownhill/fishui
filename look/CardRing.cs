using Godot;

namespace FishUI;

/// <summary>
/// What a style puts around a selected card: Neon's glow, Outline's frame, which grows out from the
/// card, and Retro's thick border. Glass, Crystal and Simple mark a card by its lift alone, and there
/// this draws nothing. Attach it to a control the size of the card's artwork, outside whatever cuts the
/// artwork to its corners.
/// </summary>
public partial class CardRing : Panel
{
    private const double GrowSeconds = 0.16;
    private const float GrowFrom = -8.0f;

    private Tween _grow;
    private bool _selected;

    public CardRing()
    {
        Name = "CardRing";
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", FocusHighlight.RingStyle);
        Visible = false;
    }

    public static CardRing Attach(Control artwork)
    {
        var ring = new CardRing();
        artwork.AddChild(ring);
        ring.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ring.SetGap(FocusHighlight.RingGap);
        return ring;
    }

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) { return; }
            _selected = value;
            Restyle();
            if (!Visible || !IsInsideTree() || Appearance.Style != Appearance.OutlineStyle) { return; }
            _grow = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            _grow.TweenMethod(Callable.From<float>(SetGap), GrowFrom, (float)FocusHighlight.RingGap, GrowSeconds);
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
        _grow?.Kill();
        _grow = null;
        SetGap(FocusHighlight.RingGap);
        Visible = _selected && StyleParts.RingsCards;
    }

    private void SetGap(float gap)
    {
        OffsetLeft = OffsetTop = -gap;
        OffsetRight = OffsetBottom = gap;
    }
}
