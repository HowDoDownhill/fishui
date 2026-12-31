using System;
using Godot;

namespace FishUI;

/// <summary>
/// A list button for an action that cannot be undone. It runs only after A, Enter or the mouse
/// button stays down for HoldSeconds, and a fill crosses the button while it is held. Letting go
/// early drains the fill and does nothing.
/// </summary>
public partial class HoldButton : Button
{
    public const double HoldSeconds = 0.9;
    private const double DrainRate = 3.0;

    /// <summary>Raised once the button has been held for the full time.</summary>
    public event Action Held;

    // The fill is the whole raised face, cut off at how far the hold has come, so its corners always
    // match the face's own.
    private Control _cut;
    private Panel _fill;
    private double _progress;
    private bool _down;
    private bool _done;

    public HoldButton() { }

    public HoldButton(string text, Action held = null)
    {
        Text = text;
        FocusMode = FocusModeEnum.All;
        ThemeTypeVariation = "WarningListButton";
        Alignment = HorizontalAlignment.Left;

        _cut = new Control { ClipContents = true, ShowBehindParent = true, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _fill = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        _fill.AddThemeStyleboxOverride("panel", Ui.LiveBox(() => Ui.Box(new Color(Appearance.WarningText, 0.25f))));
        _cut.AddChild(_fill);
        AddChild(_cut);

        if (held != null) { Held += held; }
        ButtonDown += () =>
        {
            _down = true;
            _done = false;
            SetProcess(true);
        };
        ButtonUp += () => _down = false;
        FocusExited += () => _down = false;
        // The fill shows the press. The usual pressed wash on top of it would make the label hard to read.
        var bare = Ui.LiveBox(() => Ui.Box(new Color(1, 1, 1, 0), padX: 18, padY: 8));
        AddThemeStyleboxOverride("pressed", bare);
        AddThemeStyleboxOverride("hover_pressed", bare);
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        if (_done) { return; }

        if (_down)
        {
            _progress = Math.Min(1.0, _progress + delta / HoldSeconds);
            DrawFill();
            if (_progress >= 1.0)
            {
                _done = true;
                _down = false;
                SetProcess(false);
                Held?.Invoke();
            }
            return;
        }

        _progress = Math.Max(0.0, _progress - delta * DrainRate);
        DrawFill();
        if (_progress <= 0.0) { SetProcess(false); }
    }

    private void DrawFill()
    {
        var face = new Rect2(Vector2.Zero, Size).Grow(SelectionIndicator.RaiseGrow);
        _cut.Visible = _progress > 0.0;
        _cut.Position = face.Position;
        _cut.Size = new Vector2(face.Size.X * (float)_progress, face.Size.Y);
        _fill.Size = face.Size;
    }
}
