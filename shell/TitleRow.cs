using System.Collections.Generic;
using System.Linq;
using Godot;

namespace FishUI;

/// <summary>
/// Holds the top bar's row and never asks for width, so a long title cannot push the shell past the
/// window. When the row is too wide, its longest texts are cut short with an ellipsis until it fits.
/// The clock is always whole. Labels an app adds straight to the row are cut short the same way.
/// </summary>
public partial class TitleRow : Container
{
    private readonly HBoxContainer _row;
    private readonly Label _whole;
    private readonly Dictionary<Label, string> _texts = new();

    public TitleRow() { }

    /// <param name="whole">The label that is never cut short.</param>
    public TitleRow(HBoxContainer row, Label whole)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _row = row;
        _whole = whole;
        AddChild(row);
        foreach (var label in row.GetChildren().OfType<Label>())
        {
            // A label the app has already sized or set to clip keeps its own rules.
            if (label == whole || label.ClipText || label.CustomMinimumSize.X > 0 || label.AutowrapMode != TextServer.AutowrapMode.Off) { continue; }
            _texts[label] = null;
            // A label that is cut short does not ask for layout when its text changes, but it does redraw.
            label.Draw += () => { if (_texts[label] != label.Text) { QueueSort(); } };
        }
    }

    public override Vector2 _GetMinimumSize() => _row == null ? Vector2.Zero : new Vector2(0, _row.GetCombinedMinimumSize().Y);

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren && _row != null) { Arrange(); }
    }

    private void Arrange()
    {
        if (Size.X <= 0) { return; }
        var labels = _texts.Keys.Where(label => label.Visible).ToList();
        var taken = _row.GetCombinedMinimumSize().X - labels.Sum(label => label.GetCombinedMinimumSize().X);
        var widths = labels.ToDictionary(label => label, FullWidth);
        var limit = WidthLimit(widths.Values, Mathf.Max(0, Size.X - taken));
        foreach (var label in labels)
        {
            _texts[label] = label.Text;
            var cut = widths[label] > limit;
            var width = cut ? Mathf.Floor(limit) : 0;
            if (label.ClipText != cut)
            {
                label.ClipText = cut;
                label.TextOverrunBehavior = cut ? TextServer.OverrunBehavior.TrimEllipsis : TextServer.OverrunBehavior.NoTrimming;
            }
            if (label.CustomMinimumSize.X != width) { label.CustomMinimumSize = new Vector2(width, label.CustomMinimumSize.Y); }
        }
        FitChildInRect(_row, new Rect2(Vector2.Zero, Size));
    }

    private static float FullWidth(Label label) =>
        Mathf.Ceil(label.GetThemeFont("font").GetStringSize(label.Text, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X);

    /// <summary>The width no text may pass for all of them to fit in the room. Short texts leave their share to long ones.</summary>
    private static float WidthLimit(IEnumerable<float> widths, float room)
    {
        var left = widths.OrderBy(width => width).ToList();
        while (left.Count > 0)
        {
            var share = room / left.Count;
            if (left[0] > share) { return share; }
            room -= left[0];
            left.RemoveAt(0);
        }
        return float.MaxValue;
    }
}
