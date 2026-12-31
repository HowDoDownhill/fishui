using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace FishUI;

/// <summary>
/// The covers on the Palettes.CoverWall background: a wall of box art that drifts slowly behind the
/// whole window. When Showing is true and HasCovers is false, call Display with some of the library's
/// covers, 48 at most. They are drawn small, so thumbnails do. The covers are packed into one texture
/// away from the main thread and then let go. The wall is dropped when another background is chosen.
/// Without covers the wall shows blank cards in the palette's colours, and with only a few it mixes the two.
/// </summary>
public static class CoverWall
{
    /// <summary>The most covers the wall holds. Any after these are left out.</summary>
    public const int MostCovers = Columns * Rows;

    // Every cover gets a 3:4 cell of one texture. bg_cover_wall.gdshader reads the same grid.
    private const int Columns = 8;
    private const int Rows = 6;
    private const int CellWidth = 192;
    private const int CellHeight = 256;
    private const double FadeSeconds = 0.6;

    // With fewer covers than this the rest of the wall stays blank, so one game does not fill it.
    private const int FewestSlots = 14;

    private static ImageTexture _atlas;
    private static int _count;
    private static int _request;
    private static Tween _tween;

    static CoverWall()
    {
        Appearance.Changed += Refresh;
    }

    /// <summary>Whether the wall is on screen now. Display does nothing while it is not.</summary>
    public static bool Showing => Appearance.BackgroundName == Palettes.CoverWall && !Appearance.IsSimple;

    /// <summary>Whether the wall has covers, or is packing the ones it was given.</summary>
    public static bool HasCovers { get; private set; }

    /// <summary>Fills the wall with these covers, in place of any before. Leave the images alone until the wall shows them.</summary>
    public static async void Display(IReadOnlyList<Image> covers)
    {
        if (!Showing || covers == null || covers.Count == 0) { return; }
        var request = ++_request;
        HasCovers = true;
        await PackAsync(covers, request);
    }

    /// <summary>
    /// Fills the wall with covers the app already has as textures. Each is read back from the graphics
    /// card, one a frame. Images are cheaper where the app has them.
    /// </summary>
    public static async void Display(IReadOnlyList<Texture2D> covers)
    {
        if (!Showing || covers == null || covers.Count == 0 || Engine.GetMainLoop() is not SceneTree tree) { return; }
        var request = ++_request;
        HasCovers = true;
        var images = new List<Image>();
        for (var i = 0; i < covers.Count && images.Count < MostCovers; i++)
        {
            if (GodotObject.IsInstanceValid(covers[i]) && covers[i].GetImage() is { } image) { images.Add(image); }
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (request != _request) { return; }
        }
        await PackAsync(images, request);
    }

    private static async Task PackAsync(IReadOnlyList<Image> covers, int request)
    {
        var (sheet, count) = await Task.Run(() => Pack(covers));
        // Another background or other covers may have been chosen while these were packed.
        if (request != _request) { return; }
        if (count == 0)
        {
            HasCovers = false;
            return;
        }
        _atlas = ImageTexture.CreateFromImage(sheet);
        _count = count;
        SetShown(0.0f);
        Refresh();
        _tween?.Kill();
        _tween = ((SceneTree)Engine.GetMainLoop()).CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _tween.TweenMethod(Callable.From<float>(SetShown), 0.0f, 1.0f, FadeSeconds);
    }

    // A cover that is damaged or empty is skipped, so the cells in use stay side by side.
    private static (Image Sheet, int Count) Pack(IReadOnlyList<Image> covers)
    {
        var sheet = Image.CreateEmpty(Columns * CellWidth, Rows * CellHeight, false, Image.Format.Rgb8);
        var count = 0;
        for (var i = 0; i < covers.Count && count < MostCovers; i++)
        {
            if (Cell(covers[i]) is not { } cell) { continue; }
            var place = new Vector2I(count % Columns * CellWidth, count / Columns * CellHeight);
            sheet.BlitRect(cell, new Rect2I(0, 0, CellWidth, CellHeight), place);
            count++;
        }
        sheet.GenerateMipmaps();
        return (sheet, count);
    }

    // The middle of the cover at the cell's shape. Clear parts turn black, as they are on a dark card.
    private static Image Cell(Image cover)
    {
        if (cover == null || cover.IsEmpty()) { return null; }
        var image = (Image)cover.Duplicate();
        if (image.IsCompressed() && image.Decompress() != Error.Ok) { return null; }
        var size = image.GetSize();
        var width = Math.Clamp(size.Y * CellWidth / CellHeight, 1, size.X);
        var height = Math.Clamp(size.X * CellHeight / CellWidth, 1, size.Y);
        var part = image.GetRegion(new Rect2I((size.X - width) / 2, (size.Y - height) / 2, width, height));
        part.Resize(CellWidth, CellHeight, Image.Interpolation.Lanczos);
        part.Convert(Image.Format.Rgb8);
        return part;
    }

    private static void SetShown(float value) => Appearance.BackgroundMaterial?.SetShaderParameter("covers_shown", value);

    private static void Refresh()
    {
        if (!Showing && HasCovers)
        {
            _request++;
            _tween?.Kill();
            HasCovers = false;
            _atlas = null;
            _count = 0;
        }
        var material = Appearance.BackgroundMaterial;
        if (material == null) { return; }
        material.SetShaderParameter("covers", _atlas != null ? _atlas : default(Variant));
        material.SetShaderParameter("cover_count", _count);
        var slots = Math.Max(_count, FewestSlots);
        material.SetShaderParameter("cover_slots", slots);
        material.SetShaderParameter("row_step", RowStep(slots));
        // Dark text needs a paler wall than light text needs a dark one.
        material.SetShaderParameter("wall_dim", Appearance.IsLight ? 0.66f : 0.56f);
    }

    // How many covers further on each row of the wall starts. It shares no factor with the number of
    // covers, so every column runs through all of them before one comes round again.
    private static int RowStep(int count)
    {
        var step = Math.Max(1, (int)(count * 0.38));
        while (step > 1 && Factor(step, count) > 1) { step--; }
        return step;
    }

    private static int Factor(int a, int b) => b == 0 ? a : Factor(b, a % b);
}
