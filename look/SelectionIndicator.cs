using Godot;

namespace FishUI;

public sealed class SelectionIndicator
{
    // The selection stays with its item. A newly selected item rises: its face comes up from
    // nothing and grows a few pixels past the item, with a soft shadow under it. The shine on its
    // corner slides into place a little after.
    private const float RiseRate = 20.0f;
    private const float FadeRate = 30.0f;
    internal const float RaiseGrow = 3.0f;
    private const float ShineRate = 9.0f;
    private const float InvisibleAlpha = 0.01f;
    private const string LightShaderPath = "res://addons/fishui/assets/shaders/button_light.gdshader";

    private readonly Control host;
    private readonly Rid canvasItem;

    // The light sits on the face, in a canvas item of its own because it has its own shader.
    private readonly Rid lightItem;
    private readonly ShaderMaterial light;
    private Control target;
    private float grow;
    private float? ringGrow;
    private Rect2 currentRect;
    private float alpha;
    private float shine;
    private bool active;

    // What was last drawn. Redrawing an unchanged indicator every frame would keep Godot's
    // low-processor mode from ever skipping a frame.
    private Rect2 drawnRect;
    private float drawnAlpha = -1.0f;
    private float drawnShine = -1.0f;
    private int drawnStyleVersion = -1;

    public SelectionIndicator(Control host)
    {
        this.host = host;
        canvasItem = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(canvasItem, host.GetCanvasItem());
        RenderingServer.CanvasItemSetDrawIndex(canvasItem, -1);

        light = new ShaderMaterial { Shader = GD.Load<Shader>(LightShaderPath) };
        light.SetShaderParameter("corner_radius", (float)FocusHighlight.CornerRadius);
        lightItem = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(lightItem, canvasItem);
        RenderingServer.CanvasItemSetMaterial(lightItem, light.GetRid());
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
            shine = 0.0f;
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

        if (active)
        {
            shine = Mathf.Lerp(shine, 1.0f, 1.0f - Mathf.Exp(-ShineRate * (float)delta));

            if (shine > 0.995f)
            {
                shine = 1.0f;
            }
        }

        if (active && TryResolveTargetRect(out Rect2 targetRect))
        {
            currentRect = DrawsRing ? targetRect : targetRect.Grow(RaiseGrow * alpha);
        }

        if (!active && alpha < InvisibleAlpha)
        {
            alpha = 0.0f;
        }

        if (currentRect == drawnRect && alpha == drawnAlpha && shine == drawnShine && FocusHighlight.StyleVersion == drawnStyleVersion)
        {
            return;
        }

        drawnRect = currentRect;
        drawnAlpha = alpha;
        drawnShine = shine;
        drawnStyleVersion = FocusHighlight.StyleVersion;

        RenderingServer.CanvasItemClear(canvasItem);
        RenderingServer.CanvasItemClear(lightItem);

        if (alpha > 0.0f)
        {
            RenderingServer.CanvasItemSetModulate(canvasItem, new Color(1, 1, 1, alpha));
            Style.Draw(canvasItem, currentRect);
            DrawLight();
        }
    }

    // The Simple style is flat, and a card carries its own shine.
    private void DrawLight()
    {
        if (DrawsRing || Appearance.IsSimple)
        {
            return;
        }

        light.SetShaderParameter("face_size", currentRect.Size);
        light.SetShaderParameter("lift", shine);
        light.SetShaderParameter("top_light", Appearance.IsLight ? 0.3f : 0.08f);
        light.SetShaderParameter("foot_shade", Appearance.IsLight ? 0.08f : 0.16f);
        light.SetShaderParameter("shine_strength", Appearance.IsLight ? 0.4f : 0.16f);
        light.SetShaderParameter("rim_strength", Appearance.IsLight ? 0.7f : 0.38f);
        RenderingServer.CanvasItemAddTextureRect(lightItem, currentRect, PanelLayer.WhitePixel.GetRid());
    }

    public void Free()
    {
        RenderingServer.FreeRid(lightItem);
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
