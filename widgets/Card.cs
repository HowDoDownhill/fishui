using System;
using System.Threading.Tasks;
using Godot;

namespace FishUI;

public enum CardShape { Poster, Landscape, Square }

/// <summary>
/// A focusable tile: artwork, title, subtitle, a progress bar and a corner badge. The artwork fills
/// the card edge to edge inside rounded corners. Every card has a drop shadow and a glass shine on
/// its top left corner. The selected card lifts, its shadow grows with it and the shine shifts.
/// An app can subclass it to carry its own item.
/// </summary>
public partial class Card : Button
{
    // The artwork reaches the card's edges.
    private const int Padding = 0;
    private const int TextInset = 2;
    private const int TextHeight = 62;
    private const int ShadowSize = 9;
    private const int ShadowDrop = 4;
    private const float LiftScale = 1.06f;
    private const double LiftSeconds = 0.12;

    /// <summary>
    /// How far a card's shadow reaches above and below it. A scrolling container needs
    /// at least this much padding around its cards, or it clips the shadow to a hard edge.
    /// </summary>
    public const int ShadowAbove = ShadowSize - ShadowDrop + 2;
    public const int ShadowBelow = ShadowSize + ShadowDrop + 2;

    /// <summary>
    /// How far a selected card of this size grows past its own top and bottom as it lifts. A
    /// scrolling container adds this to the shadow's room, or it cuts the lifted card off.
    /// </summary>
    public static int LiftRoom(Vector2 cardSize) => Mathf.CeilToInt(cardSize.Y * (LiftScale - 1.0f) * 0.5f);

    /// <summary>Anything the app wants to find again when the card is pressed.</summary>
    public object Payload { get; set; }

    /// <summary>Fetches the artwork. LoadImage awaits it; a null result leaves the placeholder initial.</summary>
    public Func<Task<Texture2D>> ImageSource { get; set; }

    public string Title { get; private set; }
    public string Subtitle { get; private set; }

    /// <summary>The artwork now showing, or null while the placeholder initial is.</summary>
    public Texture2D Image => IsInstanceValid(_image) ? _image.Texture : null;

    // Everything the card draws sits in here, so the selected card can grow without its container
    // resetting the scale.
    private Control _body;
    private Tween _lift;
    private CardShine _shine;

    private TextureRect _image;
    private Panel _panel;
    private bool _requested;

    public Card() { }

    /// <param name="width">Artwork width in 1080p units. The height follows from the shape.</param>
    /// <param name="progress">A percentage from 0 to 100 drawn as a bar along the artwork's lower edge. Zero hides it.</param>
    /// <param name="badge">Short text for the artwork's top right corner, such as a count.</param>
    /// <param name="showText">False leaves out the title and subtitle, for a denser wall of artwork.</param>
    public Card(string title, string subtitle, CardShape shape, int width, double progress = 0, string badge = null, bool showText = true)
    {
        Build(title, subtitle, shape, width, progress, badge, showText);
    }

    public static Vector2 ImageSize(CardShape shape, int width) => shape switch
    {
        CardShape.Poster => new Vector2(width, width * 1.5f),
        CardShape.Landscape => new Vector2(width, width * 9f / 16f),
        _ => new Vector2(width, width),
    };

    private const float BarInset = 14;
    private const float BarHeight = 6;

    private static Panel Bar(Vector2 position, float length, System.Func<Color> color)
    {
        var bar = new Panel { Position = position, Size = new Vector2(length, BarHeight), MouseFilter = MouseFilterEnum.Ignore };
        bar.AddThemeStyleboxOverride("panel", Ui.LiveBox(() => Ui.Box(color(), Ui.Rounded((int)(BarHeight / 2)))));
        return bar;
    }

    private static StyleBoxFlat ShadowBox()
    {
        var box = Ui.Box(new Color(0, 0, 0, 0), Ui.CardRadius);
        box.ShadowColor = new Color(0, 0, 0, Appearance.IsLight ? 0.2f : 0.45f);
        box.ShadowSize = ShadowSize;
        box.ShadowOffset = new Vector2(0, ShadowDrop);
        return box;
    }

    /// <summary>Builds the card. A subclass with its own constructor calls this once.</summary>
    protected void Build(string title, string subtitle, CardShape shape, int width, double progress = 0, string badge = null, bool showText = true)
    {
        Title = title;
        Subtitle = subtitle;
        var imageSize = ImageSize(shape, width);
        CustomMinimumSize = imageSize + new Vector2(Padding * 2, Padding * 2 + (showText ? TextHeight : 0));
        FocusMode = FocusModeEnum.All;
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
        {
            AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        _body = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_body);
        Ui.Fill(_body);

        var shadow = new Panel { ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore };
        shadow.AddThemeStyleboxOverride("panel", Ui.LiveBox(ShadowBox));
        // The shadow sits under the artwork alone. The title and subtitle lift with it and carry none.
        shadow.Position = new Vector2(Padding, Padding);
        shadow.Size = imageSize;
        _body.AddChild(shadow);

        _panel = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        _panel.AddThemeStyleboxOverride("panel", Ui.LiveBox(() => Ui.Box(new Color(0, 0, 0, Appearance.IsLight ? 0.07f : 0.25f), Ui.CardRadius)));
        // The dark backing sits behind the artwork alone, where it shows until the image arrives.
        _panel.Position = new Vector2(Padding, Padding);
        _panel.Size = imageSize;
        _body.AddChild(_panel);

        var origin = new Vector2(Padding, Padding);
        var initial = Ui.Label(string.IsNullOrEmpty(title) ? "" : title[..1].ToUpperInvariant(), 72, variation: "MutedLabel");
        initial.Position = origin;
        initial.Size = imageSize;
        initial.Modulate = new Color(1, 1, 1, 0.35f);
        initial.HorizontalAlignment = HorizontalAlignment.Center;
        initial.VerticalAlignment = VerticalAlignment.Center;
        _body.AddChild(initial);

        // The artwork and its progress bar are cut to the card's rounded corners.
        var clip = new Panel { ClipChildren = ClipChildrenMode.Only, Position = origin, Size = imageSize, MouseFilter = MouseFilterEnum.Ignore };
        clip.AddThemeStyleboxOverride("panel", Ui.LiveBox(() => Ui.Box(Colors.White, Ui.CardRadius)));
        _body.AddChild(clip);

        _image = new TextureRect
        {
            Size = imageSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        clip.AddChild(_image);

        if (showText)
        {
            _body.AddChild(TextLine(title, 22, null, Padding + imageSize.Y + 6, width));
            _body.AddChild(TextLine(subtitle, 19, "CaptionLabel", Padding + imageSize.Y + 34, width));
        }

        if (progress > 0)
        {
            // Set in from the edges, so its round ends stay clear of the card's corners.
            var bar = new Vector2(BarInset, imageSize.Y - BarInset - BarHeight);
            var length = width - BarInset * 2;
            var watched = Math.Max(BarHeight, length * (float)(Math.Min(progress, 100) / 100.0));
            clip.AddChild(Bar(bar, length, () => new Color(0, 0, 0, 0.6f)));
            clip.AddChild(Bar(bar, watched, () => Ui.Accent));
        }
        if (!string.IsNullOrEmpty(badge)) { _body.AddChild(Badge(badge, width)); }

        // Last in the clip, so the light lies over the progress bar as well.
        _shine = CardShine.Attach(this, clip);

        FocusEntered += () => SetSelected(true);
        FocusExited += () => SetSelected(false);
    }

    /// <summary>
    /// The selected card grows a little, and its shadow with it.
    /// </summary>
    private void SetSelected(bool selected)
    {
        _shine.Selected = selected;

        _body.PivotOffset = Size / 2.0f;
        _lift?.Kill();
        _lift = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _lift.TweenProperty(_body, "scale", selected ? new Vector2(LiftScale, LiftScale) : Vector2.One, LiftSeconds);
    }

    private static Label TextLine(string text, int size, string variation, float y, int width)
    {
        // Clipping goes first: an unclipped label refuses to be narrower than its text.
        var label = Ui.Label(text, size, variation: variation);
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.Position = new Vector2(Padding + TextInset, y);
        label.Size = new Vector2(width - TextInset * 2, size + 10);
        return label;
    }

    private static Control Badge(string text, int width)
    {
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", Ui.LiveBox(() => Ui.Box(new Color(0, 0, 0, 0.75f), Ui.Radius, 1, Ui.Accent, 8, 1)));
        panel.AddChild(Ui.Label(text, 18, Colors.White));
        panel.Position = new Vector2(Padding + width - 8 - (24 + text.Length * 11), Padding + 8);
        return panel;
    }

    /// <summary>Shows artwork the app already has.</summary>
    public void SetImage(Texture2D texture)
    {
        if (IsInstanceValid(_image)) { _image.Texture = texture; }
    }

    /// <summary>Requests the artwork from ImageSource. Safe to call more than once.</summary>
    public async void LoadImage()
    {
        if (_requested || ImageSource == null) { return; }
        _requested = true;
        var texture = await ImageSource();
        if (!IsInstanceValid(this) || !_requested) { return; }
        _image.Texture = texture;
    }

    /// <summary>Drops the artwork so a long grid does not keep every image in video memory.</summary>
    public void UnloadImage()
    {
        if (!_requested) { return; }
        _requested = false;
        _image.Texture = null;
    }
}
