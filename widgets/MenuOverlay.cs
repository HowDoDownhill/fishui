using System;
using System.Collections.Generic;
using Godot;

namespace FishUI;

/// <summary>A modal list of choices, used for the Start menu and track pickers.</summary>
public partial class MenuOverlay : Overlay
{
    // Lines the text up with the buttons' labels.
    private const int TextInset = 18 + Ui.SelectionRoom;

    private readonly List<Control> _buttons = new();
    private readonly string _title;
    private readonly IReadOnlyList<(string Label, Action Action)> _items;
    private readonly int _initial;
    private readonly Action _dismissed;
    private readonly string _body;
    private bool _chosen;
    private Label _note;

    /// <summary>A line or two for each choice, shown under the list while that choice has focus.</summary>
    public IReadOnlyList<string> Notes { get; init; }

    /// <summary>The choices that can't be picked now. They are dimmed and keep focus, so their note can say why.</summary>
    public IReadOnlyCollection<int> Unavailable { get; init; }

    public MenuOverlay() { }

    /// <param name="dismissed">Called when the menu closes without a choice.</param>
    /// <param name="body">Text shown between the title and the choices, for a question that needs explaining.</param>
    public MenuOverlay(string title, IReadOnlyList<(string Label, Action Action)> items, int selected = 0, Action dismissed = null, string body = null)
    {
        _dismissed = dismissed;
        _body = body;
        _title = title;
        _items = items;
        _initial = Math.Clamp(selected, 0, Math.Max(0, items.Count - 1));
    }

    protected override void Build(PanelContainer panel)
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(560, 0) };
        column.AddThemeConstantOverride("separation", 8);
        panel.AddChild(Ui.Pad(column, 14 - Ui.SelectionRoom, 16, 14 - Ui.SelectionRoom, 16 - Ui.SelectionRoom));
        column.AddChild(Ui.Pad(Ui.Label(_title, variation: "TitleLabel"), TextInset, 0, TextInset, 0));
        if (!string.IsNullOrEmpty(_body))
        {
            var body = Ui.Label(_body, 24);
            body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            body.CustomMinimumSize = new Vector2(680, 0);
            column.AddChild(Ui.Pad(body, TextInset, 0, TextInset, 4));
        }

        var scroll = new ScrollContainer
        {
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = _items.Count > 10 ? ScrollContainer.ScrollMode.Auto : ScrollContainer.ScrollMode.ShowNever,
            CustomMinimumSize = new Vector2(0, Math.Min(_items.Count, 10) * 52 + 2 * Ui.SelectionRoom),
        };
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(Ui.Pad(list, Ui.SelectionRoom, Ui.SelectionRoom, Ui.SelectionRoom, Ui.SelectionRoom));
        column.AddChild(scroll);

        bool hasNotes = Notes != null && System.Linq.Enumerable.Any(Notes, note => !string.IsNullOrEmpty(note));
        if (hasNotes)
        {
            _note = Ui.Label("", 22);
            _note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _note.CustomMinimumSize = new Vector2(680, 96);
            _note.Modulate = new Color(1, 1, 1, 0.8f);
            column.AddChild(Ui.Pad(_note, TextInset, 0, TextInset, Ui.SelectionRoom));
        }

        for (int index = 0; index < _items.Count; index++)
        {
            var (label, action) = _items[index];
            bool unavailable = Unavailable != null && System.Linq.Enumerable.Contains(Unavailable, index);
            string note = hasNotes && index < Notes.Count ? Notes[index] ?? "" : "";
            var button = Ui.Button(label);
            button.Alignment = HorizontalAlignment.Left;
            button.ClipText = true;
            if (unavailable) { button.Modulate = new Color(1, 1, 1, 0.45f); }
            if (hasNotes) { button.FocusEntered += () => _note.Text = note; }
            button.Pressed += () =>
            {
                if (unavailable) { return; }
                _chosen = true;
                Dismiss();
                action?.Invoke();
            };
            list.AddChild(button);
            _buttons.Add(button);
        }
        Ui.ConfineVertical(_buttons);
    }

    public override void OnDismissed()
    {
        if (!_chosen) { _dismissed?.Invoke(); }
    }

    public override void FocusDefault()
    {
        if (_buttons.Count > 0) { _buttons[_initial].GrabFocus(); }
    }
}
