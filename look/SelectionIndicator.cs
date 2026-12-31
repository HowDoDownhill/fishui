using System.Collections.Generic;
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
    // Retro's bar runs across the item in this many steps.
    private const int WipeSteps = 6;
    private const float WipeRate = 16.0f;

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
    private bool drawnPressed;

    // The item whose text was turned dark on Retro's bar, and its own colour from before.
    private Control inked;
    private Color ownModulate;
    private int inkedStyleVersion;

    // The logos and marked controls inside it, which keep their colours, with what they had before.
    private readonly List<(Control Control, Color Modulate, Material Material)> kept = new();
    private int keptVersion;

    public SelectionIndicator(Control host)
    {
        this.host = host;
        canvasItem = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(canvasItem, host.GetCanvasItem());
        RenderingServer.CanvasItemSetDrawIndex(canvasItem, -1);

        light = new ShaderMaterial();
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
            RestoreText();
        }

        target = area;
        grow = areaGrow;
        ringGrow = areaRingGrow;
        active = true;
        DarkenText();
    }

    private void DarkenText()
    {
        if (DrawsRing || inked != null || StyleParts.SelectedInk == Colors.White || !GodotObject.IsInstanceValid(target)) { return; }
        inked = target;
        ownModulate = target.Modulate;
        inkedStyleVersion = FocusHighlight.StyleVersion;
        target.Modulate = ownModulate * StyleParts.SelectedInk;
        keptVersion = KeptColors.Version;
        KeepColors(target);
    }

    // These give back the darkening they take from the item. A logo's material inks its white parts instead.
    private void KeepColors(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            if (child is Viewport) { continue; }
            bool isLogo = child is TextureRect && ((TextureRect)child).Material == Appearance.LogoMaterial;
            bool isMarked = KeptColors.Has(child);
            if (child is Control control && (isLogo || isMarked))
            {
                kept.Add((control, control.Modulate, control.Material));
                Color ink = StyleParts.SelectedInk;
                control.Modulate *= new Color(1.0f / ink.R, 1.0f / ink.G, 1.0f / ink.B);
                if (isLogo) { control.Material = StyleParts.SelectedLogo; }
                // What lies inside it takes the colours it gave back.
                continue;
            }
            KeepColors(child);
        }
    }

    private void RestoreText()
    {
        if (GodotObject.IsInstanceValid(inked)) { inked.Modulate = ownModulate; }
        inked = null;

        foreach (var (control, modulate, material) in kept)
        {
            if (!GodotObject.IsInstanceValid(control)) { continue; }
            control.Modulate = modulate;
            control.Material = material;
        }
        kept.Clear();
    }

    public void Release(Control area)
    {
        if (area == target)
        {
            active = false;
            RestoreText();
        }
    }

    public void Update(double delta)
    {
        if (!GodotObject.IsInstanceValid(target) || !target.IsVisibleInTree())
        {
            active = false;
            RestoreText();
        }

        // The style changed, or a control that keeps its colours came into the tree.
        if (active && (inkedStyleVersion != FocusHighlight.StyleVersion || (inked != null && keptVersion != KeptColors.Version)))
        {
            RestoreText();
            DarkenText();
            inkedStyleVersion = FocusHighlight.StyleVersion;
        }

        if (!active && alpha <= 0.0f)
        {
            return;
        }

        float fade = 1.0f - Mathf.Exp(-(active ? RiseRate : FadeRate) * (float)delta);
        alpha = Mathf.Lerp(alpha, active ? 1.0f : 0.0f, fade);

        // Retro has no fades: the bar is there or it is gone.
        bool wipes = StyleParts.IsRetro && !DrawsRing;
        if (wipes)
        {
            alpha = active ? 1.0f : 0.0f;
        }

        if (active && alpha > 0.995f)
        {
            alpha = 1.0f;
        }

        if (active)
        {
            shine = Mathf.Lerp(shine, 1.0f, 1.0f - Mathf.Exp(-(wipes ? WipeRate : ShineRate) * (float)delta));

            if (shine > 0.995f)
            {
                shine = 1.0f;
            }
        }

        if (active && TryResolveTargetRect(out Rect2 targetRect))
        {
            currentRect = DrawsRing ? targetRect : targetRect.Grow(RaiseGrow * alpha);
        }

        bool pressed = wipes && active && IsPressed;

        if (wipes)
        {
            currentRect.Size = new Vector2(currentRect.Size.X * Mathf.Ceil(shine * WipeSteps) / WipeSteps, currentRect.Size.Y);
        }

        if (!active && alpha < InvisibleAlpha)
        {
            alpha = 0.0f;
        }

        if (currentRect == drawnRect && alpha == drawnAlpha && shine == drawnShine && pressed == drawnPressed && FocusHighlight.StyleVersion == drawnStyleVersion)
        {
            return;
        }

        drawnRect = currentRect;
        drawnAlpha = alpha;
        drawnShine = shine;
        drawnPressed = pressed;
        drawnStyleVersion = FocusHighlight.StyleVersion;

        RenderingServer.CanvasItemClear(canvasItem);
        RenderingServer.CanvasItemClear(lightItem);

        if (alpha > 0.0f)
        {
            RenderingServer.CanvasItemSetModulate(canvasItem, new Color(1, 1, 1, alpha));
            if (wipes)
            {
                DrawBlock(pressed);
                return;
            }

            Style.Draw(canvasItem, currentRect);
            DrawLight();
        }
    }

    private bool IsPressed => target is BaseButton button ? button.IsPressed() : Input.IsActionPressed("ui_accept");

    // Retro's bar stands on a hard shadow, and a press moves it into the shadow.
    private void DrawBlock(bool pressed)
    {
        if (pressed)
        {
            Style.Draw(canvasItem, new Rect2(currentRect.Position + StyleParts.FaceDropOffset, currentRect.Size));
            return;
        }

        StyleParts.FaceDrop().Draw(canvasItem, new Rect2(currentRect.Position + StyleParts.FaceDropOffset, currentRect.Size));
        Style.Draw(canvasItem, currentRect);
    }

    // The Simple style is flat, and a card carries its own shine.
    private void DrawLight()
    {
        if (DrawsRing || Appearance.IsSimple)
        {
            return;
        }

        StyleParts.LightFace(light, shine);
        light.SetShaderParameter("face_size", currentRect.Size);
        light.SetShaderParameter("box_size", currentRect.Size);
        light.SetShaderParameter("corner_radius", (float)Ui.Radius);
        RenderingServer.CanvasItemAddTextureRect(lightItem, currentRect, PanelLayer.WhitePixel.GetRid());
    }

    public void Free()
    {
        RestoreText();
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
