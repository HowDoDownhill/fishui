using Godot;

namespace FishUI;

/// <summary>
/// The footer's prompts: one group at the left, one at the right. It never asks for width, so a page
/// with many prompts cannot push the shell past the window. When they don't fit, the gaps close
/// first and then every prompt is drawn smaller by the same amount. The row keeps its height.
/// </summary>
public partial class PromptRow : Container
{
    private const float WidestGap = 32;
    private const float NarrowestGap = 16;

    private readonly HBoxContainer _left;
    private readonly HBoxContainer _right;

    public PromptRow() { }

    public PromptRow(HBoxContainer left, HBoxContainer right)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _left = left;
        _right = right;
        AddChild(left);
        AddChild(right);
    }

    public override Vector2 _GetMinimumSize() =>
        _left == null ? Vector2.Zero : new Vector2(0, Mathf.Max(_left.GetCombinedMinimumSize().Y, _right.GetCombinedMinimumSize().Y));

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren && _left != null) { Arrange(); }
    }

    private void Arrange()
    {
        var prompts = 0;
        var width = 0f;
        foreach (var group in new[] { _left, _right })
        {
            foreach (var child in group.GetChildren())
            {
                if (child is not Control { Visible: true } prompt) { continue; }
                prompts++;
                width += prompt.GetCombinedMinimumSize().X;
            }
        }
        if (prompts == 0 || Size.X <= 0) { return; }

        var gaps = prompts - 1;
        var gap = gaps == 0 ? WidestGap : Mathf.Floor(Mathf.Clamp((Size.X - width) / gaps, NarrowestGap, WidestGap));
        var scale = Mathf.Min(1.0f, Size.X / (width + gap * gaps));
        Place(_left, gap, scale, atRight: false);
        Place(_right, gap, scale, atRight: true);
    }

    private void Place(HBoxContainer group, float gap, float scale, bool atRight)
    {
        // Only a real change, because each one asks for another round of layout.
        if (group.GetThemeConstant("separation") != (int)gap) { group.AddThemeConstantOverride("separation", (int)gap); }
        var size = group.GetCombinedMinimumSize();
        group.Scale = new Vector2(scale, scale);
        group.Size = size;
        group.Position = new Vector2(atRight ? Size.X - size.X * scale : 0, (Size.Y - size.Y * scale) / 2);
    }
}
