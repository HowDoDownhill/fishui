using Godot;

namespace FishUI;

/// <summary>
/// The picture behind the whole window when the background is Palettes.Artwork: a movie's backdrop or a
/// game's key art. Call Display whenever the picture should change, such as when a card takes focus.
/// It waits for the selection to settle, then fades. The app loads the picture, and 1920 by 1080 or
/// larger looks best. Under any other background, or the Simple style, the picture is kept and not drawn.
/// It also holds the user's own picture for the Palettes.Wallpaper background: set WallpaperPath.
/// </summary>
public static class ArtBackground
{
    private const double SettleSeconds = 0.25;
    private const double FadeSeconds = 0.7;
    private const int WallpaperWidth = 3840;
    private const int WallpaperHeight = 2160;

    private static Texture2D _from;
    private static Texture2D _to;
    private static Texture2D _next;
    private static float _fade = 1.0f;
    private static bool _fading;
    private static Tween _tween;
    private static string _wallpaperPath;
    private static string _loadedPath;
    private static Texture2D _wallpaper;

    static ArtBackground()
    {
        Appearance.Changed += Refresh;
    }

    /// <summary>The picture showing, or the one being faded to.</summary>
    public static Texture2D Current => _to;

    /// <summary>Whether the pictures are on screen now. An app can skip loading them when they are not.</summary>
    public static bool Showing => Appearance.BackgroundName == Palettes.Artwork && !Appearance.IsSimple;

    /// <summary>
    /// The picture file for the Wallpaper background. The app saves this setting and sets it before
    /// applying the appearance. The file is read only while that background is on screen. A missing
    /// file leaves the palette's own gradient.
    /// </summary>
    public static string WallpaperPath
    {
        get => _wallpaperPath;
        set
        {
            _wallpaperPath = value;
            Refresh();
        }
    }

    private static bool ShowingWallpaper => Appearance.BackgroundName == Palettes.Wallpaper && !Appearance.IsSimple;

    private static async void LoadWallpaper(string path)
    {
        _loadedPath = path;
        var picture = string.IsNullOrEmpty(path) ? null : await PictureFile.LoadAsync(path, WallpaperWidth, WallpaperHeight);
        // Another picture or background may have been chosen while this one loaded.
        if (_loadedPath != path) { return; }
        _wallpaper = picture;
        Refresh();
    }

    /// <summary>Fades to a picture. Null fades to the palette's own gradient.</summary>
    public static void Display(Texture2D art)
    {
        _next = art;
        // A fade under way finishes first, then goes on to the newest picture.
        if (_fading) { return; }
        _tween?.Kill();
        if (art == _to) { return; }
        if (!Showing || Engine.GetMainLoop() is not SceneTree tree)
        {
            _from = null;
            _to = art;
            _fade = 1.0f;
            Refresh();
            return;
        }
        _tween = tree.CreateTween();
        _tween.TweenInterval(SettleSeconds);
        _tween.TweenCallback(Callable.From(Begin));
    }

    private static void Begin()
    {
        if (_next == _to) { return; }
        _from = _to;
        _to = _next;
        _fading = true;
        SetFade(0.0f);
        Refresh();
        _tween = ((SceneTree)Engine.GetMainLoop()).CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _tween.TweenMethod(Callable.From<float>(SetFade), 0.0f, 1.0f, FadeSeconds);
        _tween.TweenCallback(Callable.From(Finish));
    }

    private static void Finish()
    {
        _fading = false;
        // Lets go of the old picture, which can be tens of megabytes.
        _from = null;
        Refresh();
        if (_next != _to) { Display(_next); }
    }

    private static void SetFade(float value)
    {
        _fade = value;
        if (Showing) { Appearance.BackgroundMaterial?.SetShaderParameter("fade", value); }
    }

    private static void Refresh()
    {
        var material = Appearance.BackgroundMaterial;
        if (material == null) { return; }
        // Dark text needs a paler picture than light text needs a dark one.
        material.SetShaderParameter("art_dim", Appearance.IsLight ? 0.62f : 0.45f);
        if (ShowingWallpaper)
        {
            if (_loadedPath != (_wallpaperPath ?? "")) { LoadWallpaper(_wallpaperPath ?? ""); }
            material.SetShaderParameter("art_from", default(Variant));
            material.SetShaderParameter("art_to", _wallpaper != null ? _wallpaper : default(Variant));
            material.SetShaderParameter("has_to", _wallpaper != null ? 1.0f : 0.0f);
            material.SetShaderParameter("fade", 1.0f);
            material.SetShaderParameter("art_drift", 0.0f);
            return;
        }
        // Lets go of the wallpaper while another background is in use.
        _wallpaper = null;
        _loadedPath = null;

        var showing = Showing;
        material.SetShaderParameter("art_drift", 1.0f);
        material.SetShaderParameter("art_from", showing && _from != null ? _from : default(Variant));
        material.SetShaderParameter("art_to", showing && _to != null ? _to : default(Variant));
        material.SetShaderParameter("has_from", _from != null ? 1.0f : 0.0f);
        material.SetShaderParameter("has_to", _to != null ? 1.0f : 0.0f);
        material.SetShaderParameter("fade", _fade);
    }
}
