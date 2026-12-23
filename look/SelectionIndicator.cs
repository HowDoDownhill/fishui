using Godot;

namespace FishUI;

public sealed class SelectionIndicator
{
    // The selection stays with its item. A newly selected item rises: its face comes up from
    // nothing and grows a few pixels past the item, with a soft shadow under it.
    private const float RiseRate = 20.0f;
    private const float FadeRate = 30.0f;
    private const float RaiseGrow = 3.0f;
    private const float InvisibleAlpha = 0.01f;


    private readonly Control host;
    private readonly Rid canvasItem;
    private Control target;
    private float grow;
    private float? ringGrow;
    private Rect2 currentRect;
    private float alpha;
    private bool active;

    // What was last drawn. Redrawing an unchanged indicator every frame would keep Godot's
    // low-processor mode from ever skipping a frame.
    private Rect2 drawnRect;
    private float drawnAlpha = -1.0f;
    private int drawnStyleVersion = -1;

    public SelectionIndicator(Control host)
    {
        this.host = host;
        canvasItem = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(canvasItem, host.GetCanvasItem());
        RenderingServer.CanvasItemSetDrawIndex(canvasItem, -1);
    }

    public bool IsHostValid => GodotObject.IsInstanceValid(host) && host.IsInsideTree();

    private bool DrawsRing => ringGrow.HasValue;

    private StyleBox Style => DrawsRing ? FocusHighlight.RingStyle : FocusHighlight.IndicatorStyle;

    public void MoveTo(Control area, float areaGrow, float? areaRingGrow = null)
    {
        if (area != target)
        {
            // The face leaves the old item at once and rises under the new one.
            alpha = 0.0f;
        }

        target = area;
        grow = areaGrow;
        ringGrow = areaRingGrow;
        active = true;
    }

    public void Release(Control area)
    {
        if (area == target)
        {
            active = false;
        }
    }

    public void Update(double delta)
    {
        if (!GodotObject.IsInstanceValid(target) || !target.IsVisibleInTree())
        {
            active = false;
        }

        if (!active && alpha <= 0.0f)
        {
            return;
        }

        float fade = 1.0f - Mathf.Exp(-(active ? RiseRate : FadeRate) * (float)delta);
        alpha = Mathf.Lerp(alpha, active ? 1.0f : 0.0f, fade);

        if (active && alpha > 0.995f)
        {
            alpha = 1.0f;
        }

        if (active && TryResolveTargetRect(out Rect2 targetRect))
        {
            currentRect = DrawsRing ? targetRect : targetRect.Grow(RaiseGrow * alpha);
        }

        if (!active && alpha < InvisibleAlpha)
        {
            alpha = 0.0f;
        }

        if (currentRect == drawnRect && alpha == drawnAlpha && FocusHighlight.StyleVersion == drawnStyleVersion)
        {
            return;
        }

        drawnRect = currentRect;
        drawnAlpha = alpha;
        drawnStyleVersion = FocusHighlight.StyleVersion;

        RenderingServer.CanvasItemClear(canvasItem);

        if (alpha > 0.0f)
        {
            RenderingServer.CanvasItemSetModulate(canvasItem, new Color(1, 1, 1, alpha));
            Style.Draw(canvasItem, currentRect);
        }
    }

    public void Free()
    {
        RenderingServer.FreeRid(canvasItem);
    }

    private bool TryResolveTargetRect(out Rect2 rect)
    {
        rect = default;

        if (!GodotObject.IsInstanceValid(target) || !target.IsInsideTree() || !IsHostValid)
        {
            return false;
        }

        Transform2D toHost = host.GetGlobalTransform().AffineInverse() * target.GetGlobalTransform();
        Vector2 start = toHost * Vector2.Zero;
        Vector2 end = toHost * target.Size;
        rect = new Rect2(start, end - start).Abs().Grow(DrawsRing ? ringGrow.Value : grow);
        return true;
    }
}
