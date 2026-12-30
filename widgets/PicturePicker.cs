using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace FishUI;

/// <summary>
/// Picks a picture file with a controller: folders and pictures in a list, and a preview of the one
/// that has focus. It opens in the folder of the current picture, or in the user's Pictures folder.
/// </summary>
public partial class PicturePicker : Overlay
{
    private const int ListWidth = 560;
    private const int ListHeight = 620;
    private const int PreviewWidth = 640;
    private const int PreviewHeight = 360;
    private const double PreviewDelay = 0.15;

    private readonly TaskCompletionSource<string> _result = new();
    private readonly string _title;
    private readonly string _current;
    private readonly List<Button> _buttons = new();
    private Label _place;
    private Label _message;
    private VBoxContainer _list;
    private ScrollContainer _scroll;
    private TextureRect _preview;
    private string _folder;
    private string _answer;
    private int _previewRequest;
    private int _selected;

    /// <summary>Completes with the path of the picture, or null when cancelled.</summary>
    public Task<string> Result => _result.Task;

    public PicturePicker() { }

    /// <param name="current">The picture in use now, if there is one.</param>
    public PicturePicker(string title, string current = null)
    {
        _title = title;
        // The same spelling the folder listing uses, so the two can be compared.
        _current = string.IsNullOrEmpty(current) ? null : Path.GetFullPath(current);
    }

    protected override void Build(PanelContainer panel)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(Ui.Pad(column, 4, 16, 28, 14));
        column.AddChild(Ui.Pad(Ui.Label(_title, variation: "TitleLabel"), 28, 0, 0, 0));
        _place = Ui.Label("", variation: "CaptionLabel");
        _place.ClipText = true;
        _place.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        column.AddChild(Ui.Pad(_place, 28, 0, 0, 4));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);

        _scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever,
            CustomMinimumSize = new Vector2(ListWidth, ListHeight),
        };
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 5);
        var content = Ui.Pad(_list, Ui.SelectionRoom, Ui.SelectionRoom, Ui.SelectionRoom, Ui.SelectionRoom);
        _scroll.AddChild(content);
        FocusScroller.KeepVisible(_scroll, content, 60, vertical: true);
        row.AddChild(_scroll);

        var side = new Control { CustomMinimumSize = new Vector2(PreviewWidth, PreviewHeight), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _preview = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        };
        side.AddChild(_preview);
        Ui.Fill(_preview);
        _message = Ui.Label("", variation: "CaptionLabel");
        _message.HorizontalAlignment = HorizontalAlignment.Center;
        _message.VerticalAlignment = VerticalAlignment.Center;
        side.AddChild(_message);
        Ui.Fill(_message);
        row.AddChild(side);

        Show(StartFolder(), _current);
    }

    private string StartFolder()
    {
        var pictures = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures);
        var home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
        foreach (var folder in new[] { Path.GetDirectoryName(_current), pictures, home })
        {
            if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder)) { return folder; }
        }
        return Directory.GetCurrentDirectory();
    }

    /// <summary>Lists a folder, with focus on one of its entries. A null folder lists the drives.</summary>
    private void Show(string folder, string focus)
    {
        _folder = folder;
        foreach (var button in _buttons)
        {
            _list.RemoveChild(button);
            button.QueueFree();
        }
        _buttons.Clear();
        _place.Text = folder ?? "Drives";
        ShowPreview(null);

        // Up from a Windows drive is the list of drives. A Linux root has nothing above it.
        var parent = folder == null ? null : Directory.GetParent(folder)?.FullName;
        if (parent != null || (folder != null && OperatingSystem.IsWindows())) { AddEntry("Up One Folder", null, () => Show(parent, folder)); }

        var selected = 0;
        void Entry(string label, string path, bool isPicture)
        {
            if (path == focus) { selected = _buttons.Count; }
            AddEntry(label, isPicture ? path : null, isPicture ? () => Choose(path) : () => Show(path, null));
        }

        var pictures = 0;
        try
        {
            var folders = folder == null
                ? DriveInfo.GetDrives().Where(drive => drive.IsReady).Select(drive => (drive.Name, drive.RootDirectory.FullName))
                : new DirectoryInfo(folder).EnumerateDirectories().Where(IsShown).OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase).Select(entry => (entry.Name, entry.FullName));
            foreach (var (name, path) in folders.ToList()) { Entry($"{name.TrimEnd('\\', '/')}/", path, false); }
            if (folder != null)
            {
                var files = new DirectoryInfo(folder).EnumerateFiles().Where(file => IsShown(file) && PictureFile.IsPicture(file.Name));
                foreach (var file in files.OrderBy(file => file.Name, StringComparer.CurrentCultureIgnoreCase).ToList())
                {
                    Entry(file.Name, file.FullName, true);
                    pictures++;
                }
            }
            _message.Text = folder != null && pictures == 0 ? "No pictures in this folder" : "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _message.Text = "This folder can't be opened";
        }

        Ui.ConfineVertical(_buttons);
        _selected = selected;
        FocusDefault();
    }

    private static bool IsShown(FileSystemInfo entry) =>
        (entry.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !entry.Name.StartsWith('.');

    private void AddEntry(string label, string picture, Action pressed)
    {
        var button = Ui.Button(label, pressed);
        button.Alignment = HorizontalAlignment.Left;
        button.ClipText = true;
        button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        button.FocusEntered += () => ShowPreview(picture);
        _list.AddChild(button);
        _buttons.Add(button);
    }

    private async void ShowPreview(string path)
    {
        var request = ++_previewRequest;
        if (path == null)
        {
            _preview.Texture = null;
            return;
        }
        // Moving quickly through a folder loads only the picture it stops on.
        await ToSignal(GetTree().CreateTimer(PreviewDelay), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(this) || request != _previewRequest) { return; }
        var picture = await PictureFile.LoadAsync(path, PreviewWidth, PreviewHeight);
        if (!IsInstanceValid(this) || request != _previewRequest) { return; }
        _preview.Texture = picture;
        _message.Text = picture == null ? "This picture can't be opened" : "";
    }

    private void Choose(string path)
    {
        _answer = path;
        Dismiss();
    }

    public override void FocusDefault()
    {
        if (_buttons.Count > 0) { _buttons[Math.Min(_selected, _buttons.Count - 1)].GrabFocus(); }
    }

    public override void OnDismissed()
    {
        _previewRequest++;
        _result.TrySetResult(_answer);
    }
}
