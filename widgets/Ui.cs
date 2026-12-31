using System.Collections.Generic;
using Godot;

namespace FishUI;

/// <summary>
/// Builders for controls made in code. The look comes from the FishUI theme resource and its type
/// variations, frosted mica panels, controller glyphs, and the Appearance palette colours.
/// </summary>
public static class Ui
{
    private const string MicaMaterialPath = FishPaths.MicaMaterial;

    /// <summary>Left and right content margin, in 1080p units.</summary>
    public const int Margin = 60;

    /// <summary>Gap between the window edge and a panel.</summary>
    public const int PanelGap = 10;

    /// <summary>Left and right padding inside the top bar and footer.</summary>
    public const int ChromePad = 28;

    /// <summary>Corner radius of buttons, keys and other small boxes. It follows the style.</summary>
    public static int Radius => Appearance.Corners.Button;

    /// <summary>
    /// Room to leave around the buttons inside a scrolling list. A selected button rises a little past
    /// its own edges and casts a shadow, and the list would cut both off.
    /// </summary>
    public const int SelectionRoom = 10;

    /// <summary>Corner radius of panels and overlays. It follows the style.</summary>
    public static int PanelRadius => Appearance.Corners.Panel;

    /// <summary>Corner radius of cards and covers. It follows the style.</summary>
    public static int CardRadius => Appearance.Corners.Card;

    /// <summary>A corner radius of its own for a small piece, such as a badge or a bar. A square style makes it 0.</summary>
    public static int Rounded(int radius) => Radius > 0 ? radius : 0;

    public static Color Text => Appearance.Text;
    public static Color TextDim => Appearance.CaptionText;
    public static Color Accent => Appearance.Accent;
    public static Color AccentDim => new(Appearance.Accent, 0.35f);
    public static Color Surface => Appearance.Overlay(0.07f, 0.06f);
    public static Color SurfaceHi => Appearance.Overlay(0.14f, 0.1f);

    public static ShaderMaterial Mica => GD.Load<ShaderMaterial>(MicaMaterialPath);

    /// <summary>
    /// A box as the style and palette are now. Wrap it in LiveBox when it stays on screen while the
    /// appearance changes.
    /// </summary>
    /// <param name="radius">The corner radius. Without one it is Ui.Radius.</param>
    public static StyleBoxFlat Box(Color bg, int? radius = null, int border = 0, Color? borderColor = null, int padX = 0, int padY = 0, int expand = 0)
    {
        var box = new StyleBoxFlat { BgColor = bg, BorderColor = borderColor ?? Colors.White, AntiAliasing = true };
        box.SetCornerRadiusAll(radius ?? Radius);
        box.SetBorderWidthAll(border);
        box.SetExpandMarginAll(expand);
        box.ContentMarginLeft = padX;
        box.ContentMarginRight = padX;
        box.ContentMarginTop = padY;
        box.ContentMarginBottom = padY;
        return box;
    }

    /// <summary>
    /// A box that follows the style and palette while it is in use. The function builds it from the
    /// current values, now and again after every change: LiveBox(() => Box(Surface, CardRadius)).
    /// </summary>
    public static StyleBoxFlat LiveBox(System.Func<StyleBoxFlat> build)
    {
        var box = build();
        LiveBoxes.Add(box, live => LiveBoxes.Copy(build(), live));
        return box;
    }

    /// <summary>
    /// Restyles a box the app already has, such as one from a scene, now and after every change of the
    /// appearance. The function sets only what should follow: Follow(box, b => b.SetCornerRadiusAll(PanelRadius)).
    /// </summary>
    public static void Follow(StyleBoxFlat box, System.Action<StyleBoxFlat> restyle)
    {
        restyle(box);
        LiveBoxes.Add(box, restyle);
    }

    /// <summary>
    /// Gives a box the current style's card shadow, for an app that draws its own cards. Keep it up to
    /// date with Follow(box, StyleCardShadow). CardShine and CardRing draw the rest of the card's look.
    /// </summary>
    public static void StyleCardShadow(StyleBoxFlat box) => StyleCardShadow(box, StyleParts.CardShadowSize);

    /// <summary>The same with the app's own size for the soft shadow. Outline and Retro have none and ignore it.</summary>
    public static void StyleCardShadow(StyleBoxFlat box, int size) => StyleParts.CardShadow(box, size);

    /// <summary>Gives a box the current style's face for a card without a cover: Follow(box, StyleCardFace).</summary>
    public static void StyleCardFace(StyleBoxFlat box) => StyleParts.CardFace(box);

    /// <summary>
    /// Marks a control that shows its own colours inside a selected item, such as a cover, a coloured
    /// label or a status dot. Retro darkens the item's text on its bar, and would turn these black.
    /// Everything inside the control keeps its colours too. It works when the control is added or marked
    /// while its item is selected. Leave its Modulate alone while the item is selected: the value from
    /// before comes back afterwards. Pictures that wear Appearance.LogoMaterial need no mark.
    /// </summary>
    public static void KeepColors(Control control) => KeptColors.Mark(control);

    /// <param name="variation">A theme type from app_theme.tres: DisplayLabel, TitleLabel, CaptionLabel, MutedLabel, AccentLabel, WarningLabel.</param>
    public static Label Label(string text, int size = 0, Color? color = null, string variation = null)
    {
        var label = new Label { Text = text ?? "", MouseFilter = Control.MouseFilterEnum.Ignore };
        if (variation != null) { label.ThemeTypeVariation = variation; }
        if (size > 0) { label.AddThemeFontSizeOverride("font_size", size); }
        if (color != null) { label.AddThemeColorOverride("font_color", color.Value); }
        return label;
    }

    /// <summary>
    /// The box behind the list button for the page or section being shown: a wash of the palette's
    /// accent, or the style's own marker.
    /// </summary>
    public static StyleBoxFlat CurrentMarker()
    {
        return LiveBox(StyleParts.Marker);
    }

    /// <summary>
    /// One of the library's line icons for a sidebar page: home, tv, film, collection, inbox,
    /// settings, grid, search, games or download.
    /// </summary>
    public static Texture2D NavIcon(string name) => GD.Load<Texture2D>($"{FishPaths.Assets}icons/nav/{name}.svg");

    /// <summary>A list button: no box of its own, marked by the gliding selection highlight.</summary>
    public static Button Button(string text, System.Action pressed = null)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.All, ThemeTypeVariation = "ListButton" };
        if (pressed != null) { button.Pressed += pressed; }
        return button;
    }

    /// <summary>A list button with room around its text, for actions that sit directly on the background. It is bare until selected.</summary>
    public static Button ActionButton(string text, System.Action pressed = null)
    {
        var button = Button(text, pressed);
        button.AddThemeStyleboxOverride("normal", LiveBox(() => Box(new Color(1, 1, 1, 0), padX: 18, padY: 8)));
        button.AddThemeStyleboxOverride("hover", LiveBox(() => Box(SurfaceHi, padX: 18, padY: 8)));
        return button;
    }

    /// <summary>A footer prompt: the glyph for an input action beside its label. Clicking it performs the action.</summary>
    public static Button Hint(string action, string label, int fontSize = 0)
    {
        var button = PromptButton(label, fontSize);
        ControllerGlyph.Apply(button, action);
        button.Pressed += () =>
        {
            Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
            Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        };
        return button;
    }

    /// <summary>A footer prompt for a chord: the glyphs of its inputs side by side, then its label. Clicking it runs the action.</summary>
    public static Button ChordHint(string label, System.Action pressed, params PadInput[] parts)
    {
        var button = PromptButton(label, 0);
        ControllerGlyph.ApplyChord(button, parts);
        if (pressed != null) { button.Pressed += pressed; }
        return button;
    }

    /// <summary>A footer prompt for inputs that share one job, such as LT and RT: their glyphs side by side, then the label.</summary>
    public static Button GroupHint(string label, System.Action pressed, params PadInput[] parts)
    {
        var button = PromptButton(label, 0);
        ControllerGlyph.ApplyGroup(button, parts);
        if (pressed != null) { button.Pressed += pressed; }
        return button;
    }

    private static Button PromptButton(string label, int fontSize)
    {
        var button = new Button
        {
            Text = label,
            Flat = true,
            FocusMode = Control.FocusModeEnum.None,
            ThemeTypeVariation = "FlatButton",
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
        {
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }
        if (fontSize > 0) { button.AddThemeFontSizeOverride("font_size", fontSize); }
        return button;
    }

    /// <summary>A frosted panel with rounded corners and drop shadow, for content inside a page. Simple draws it flat.</summary>
    public static PanelContainer Panel(Control content = null, int padX = 24, int padY = 16)
    {
        var panel = new PanelContainer();
        Raise(panel);
        if (content != null) { panel.AddChild(Pad(content, padX, padY, padX, padY)); }
        return panel;
    }

    /// <summary>A bar that runs to the window edge: the wash behind the top bar, sidebar and footer.</summary>
    public static PanelContainer Chrome(Control content, int padX, int padY)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Appearance.ChromeStyle);
        panel.AddChild(Pad(content, padX, padY, padX, padY));
        return panel;
    }

    /// <summary>
    /// A frosted panel with rounded corners and drop shadow, for things that float over moving
    /// content, such as a toast or controls over a video. Simple draws it flat.
    /// </summary>
    public static PanelContainer MicaPanel(Control content = null, int padX = 24, int padY = 16)
    {
        var panel = new PanelContainer { Material = Mica };
        panel.AddThemeStyleboxOverride("panel", LiveBox(() => Box(Colors.Black, PanelRadius)));
        MicaShadow.Attach(panel, MicaShadow.DefaultColor);
        FreshBackdrop.Attach(panel);
        if (content != null) { panel.AddChild(Pad(content, padX, padY, padX, padY)); }
        return panel;
    }

    /// <summary>
    /// Gives a panel the raised look of the bars: frosted glass with rounded corners and a drop
    /// shadow. The Simple style draws it flat.
    /// </summary>
    public static void Raise(Control panel)
    {
        panel.Material = Mica;
        panel.AddThemeStyleboxOverride("panel", LiveBox(() => Box(Colors.Black, PanelRadius)));
        MicaShadow.Attach(panel, MicaShadow.DefaultColor);
    }

    /// <summary>The gap between a raised bar and the window edge.</summary>
    public const int BarInset = 10;

    /// <summary>
    /// A bar across the top or bottom of the window: a raised panel with rounded corners, set in
    /// from the window edge. Hide or show the control this returns.
    /// </summary>
    public static Control RaisedBar(Control content, int padX, int padY, bool top)
    {
        var panel = new PanelContainer();
        Raise(panel);
        panel.AddChild(Pad(content, padX, padY, padX, padY));
        return Pad(panel, BarInset, top ? BarInset : 0, BarInset, top ? 0 : BarInset);
    }

    /// <summary>The header bar at the top of a screen.</summary>
    public static Control Header(string title, params Control[] right)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 28);
        row.AddChild(Label(title, variation: "DisplayLabel"));
        row.AddChild(Spacer(expand: true));
        foreach (var control in right) { row.AddChild(control); }
        return RaisedBar(row, ChromePad, 12, top: true);
    }

    public static Control Spacer(int width = 0, int height = 0, bool expand = false)
    {
        var spacer = new Control { CustomMinimumSize = new Vector2(width, height), MouseFilter = Control.MouseFilterEnum.Ignore };
        if (expand)
        {
            spacer.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            spacer.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        }
        return spacer;
    }

    public static MarginContainer Pad(Control child, int left, int top, int right, int bottom)
    {
        var margin = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", left);
        margin.AddThemeConstantOverride("margin_top", top);
        margin.AddThemeConstantOverride("margin_right", right);
        margin.AddThemeConstantOverride("margin_bottom", bottom);
        if (child != null) { margin.AddChild(child); }
        return margin;
    }

    public static void Fill(Control control) => control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

    /// <summary>
    /// Keeps directional focus inside a vertical list: up from the first and down from the last wrap around,
    /// left and right stay put. Used by modal menus so focus cannot reach the screen underneath.
    /// </summary>
    public static void ConfineVertical(IReadOnlyList<Control> items)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var self = item.GetPath();
            item.FocusNeighborLeft = self;
            item.FocusNeighborRight = self;
            item.FocusNeighborTop = items[(i + items.Count - 1) % items.Count].GetPath();
            item.FocusNeighborBottom = items[(i + 1) % items.Count].GetPath();
            item.FocusPrevious = item.FocusNeighborTop;
            item.FocusNext = item.FocusNeighborBottom;
        }
    }

    public static string FormatTime(double seconds)
    {
        if (double.IsNaN(seconds) || seconds < 0) { seconds = 0; }
        var span = System.TimeSpan.FromSeconds(seconds);
        return span.TotalHours >= 1 ? $"{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}" : $"{span.Minutes}:{span.Seconds:00}";
    }
}
