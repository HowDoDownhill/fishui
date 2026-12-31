using System.Collections.Generic;
using System.Linq;
using Godot;

namespace FishUI;

public enum MessageKind { Info, Done, Problem }

/// <summary>
/// Messages that need no answer: a download that finished, a list that was refreshed, something that
/// went wrong. They slide in at the top right, stack, and leave by themselves. Nothing here takes
/// focus or input. A message's time only runs while the window is in front, so one that arrives
/// during a game is still there when the player comes back. AppShell has a feed built in. An app
/// with its own scenes adds one over its page.
/// </summary>
public partial class MessageFeed : Control
{
    private const float Width = 480;
    private const float Gap = 12;
    private const int MostAtOnce = 4;
    private const float Speed = 14;

    // The newest message is first, at the top.
    private readonly List<FeedMessage> _shown = new();
    private readonly Queue<FeedMessage> _waiting = new();

    /// <summary>Distance from the top of the window, which keeps messages clear of a top bar.</summary>
    public float TopInset = 104;

    public float RightInset = 24;

    public override void _EnterTree()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Ui.Fill(this);
    }

    /// <summary>Shows a message for a few seconds. Call it on the main thread.</summary>
    /// <param name="key">A later message with the same key takes the place of this one.</param>
    public FeedMessage Post(string title, string text = null, MessageKind kind = MessageKind.Info, string key = null)
    {
        var message = Find(key);
        if (message != null)
        {
            message.Finish(title, text, kind);
            return message;
        }
        return Add(new FeedMessage(title, text, kind, key, false));
    }

    /// <summary>Shows a message for work that is still going on. It stays until its Finish is called.</summary>
    public FeedMessage Begin(string title, string text = null, string key = null)
    {
        Find(key)?.Dismiss();
        return Add(new FeedMessage(title, text, MessageKind.Info, key, true));
    }

    private FeedMessage Find(string key) =>
        key == null ? null : _shown.Concat(_waiting).FirstOrDefault(message => message.Key == key && !message.Leaving);

    private FeedMessage Add(FeedMessage message)
    {
        _waiting.Enqueue(message);
        return message;
    }

    public override void _Process(double delta)
    {
        while (_waiting.Count > 0 && _shown.Count < MostAtOnce)
        {
            var next = _waiting.Dequeue();
            if (next.Leaving)
            {
                next.Free();
                continue;
            }
            _shown.Insert(0, next);
            AddChild(next);
            next.Position = new Vector2(Size.X, TopInset);
        }
        if (_shown.Count == 0) { return; }

        var inFront = GetWindow().HasFocus();
        var step = 1 - Mathf.Exp(-Speed * (float)delta);
        var y = TopInset;
        foreach (var message in _shown.ToArray())
        {
            // The text wraps to the width, so its height settles over the first frames.
            message.Size = new Vector2(Width, message.GetCombinedMinimumSize().Y);
            if (inFront) { message.Age(delta); }

            var x = message.Leaving ? Size.X + Gap * 2 : Size.X - Width - RightInset;
            message.Position = message.Position.Lerp(new Vector2(x, message.Leaving ? message.Position.Y : y), step);
            if (!message.Leaving) { y += message.Size.Y + Gap; }
            else if (message.Position.X >= Size.X)
            {
                _shown.Remove(message);
                message.QueueFree();
            }
        }
    }

    public override void _ExitTree()
    {
        foreach (var message in _waiting) { message.Free(); }
        _waiting.Clear();
    }
}

/// <summary>One message in a MessageFeed.</summary>
public partial class FeedMessage : PanelContainer
{
    private const double Seconds = 5;
    private const double ProblemSeconds = 8;

    private readonly Label _title;
    private readonly Label _text;
    private readonly Panel _mark;
    private double _left;
    private bool _working;

    public string Key { get; }

    /// <summary>Whether the message is on its way out.</summary>
    public bool Leaving { get; private set; }

    public FeedMessage() { }

    internal FeedMessage(string title, string text, MessageKind kind, string key, bool working)
    {
        Key = key;
        MouseFilter = MouseFilterEnum.Ignore;
        Ui.Raise(this);
        FreshBackdrop.Attach(this);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 16);
        _mark = new Panel { CustomMinimumSize = new Vector2(5, 0), MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(_mark);
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 2);
        _title = Line(24, null);
        _text = Line(20, "CaptionLabel");
        column.AddChild(_title);
        column.AddChild(_text);
        row.AddChild(column);
        AddChild(Ui.Pad(row, 16, 14, 20, 14));

        Write(title, text, kind);
        _working = working;
    }

    private static Label Line(int size, string variation)
    {
        var label = Ui.Label("", size, variation: variation);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.MouseFilter = MouseFilterEnum.Ignore;
        return label;
    }

    /// <summary>Changes the text of a message that is still going on.</summary>
    public void Update(string title, string text = null)
    {
        if (!Leaving && IsInstanceValid(this)) { Write(title, text, MessageKind.Info); }
    }

    /// <summary>Turns the message into its result, which leaves by itself.</summary>
    public void Finish(string title, string text = null, MessageKind kind = MessageKind.Done)
    {
        if (Leaving || !IsInstanceValid(this)) { return; }
        _working = false;
        Write(title, text, kind);
    }

    public void Dismiss() => Leaving = true;

    internal void Age(double delta)
    {
        if (_working || Leaving) { return; }
        _left -= delta;
        if (_left <= 0) { Leaving = true; }
    }

    private void Write(string title, string text, MessageKind kind)
    {
        _title.Text = title ?? "";
        _text.Text = text ?? "";
        _text.Visible = !string.IsNullOrEmpty(text);
        _left = kind == MessageKind.Problem ? ProblemSeconds : Seconds;
        var color = kind switch
        {
            MessageKind.Done => new Color("5fc77a"),
            MessageKind.Problem => new Color("e5605e"),
            _ => Ui.Accent,
        };
        _mark.AddThemeStyleboxOverride("panel", Ui.LiveBox(() => Ui.Box(color, Ui.Rounded(3))));
    }
}
