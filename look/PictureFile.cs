using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;

namespace FishUI;

/// <summary>Reads pictures from anywhere on the device, away from the main thread.</summary>
public static class PictureFile
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".bmp" };

    public static bool IsPicture(string path) => Extensions.Contains(Path.GetExtension(path));

    /// <summary>
    /// Loads a picture, made smaller when it is larger than needed to cover the given size. Null when
    /// the file is missing or is not a picture. Call it from the main thread.
    /// </summary>
    public static async Task<Texture2D> LoadAsync(string path, int coverWidth, int coverHeight)
    {
        var image = await Task.Run(() => Read(path, coverWidth, coverHeight));
        return image == null ? null : ImageTexture.CreateFromImage(image);
    }

    private static Image Read(string path, int coverWidth, int coverHeight)
    {
        try
        {
            if (!File.Exists(path)) { return null; }
            var image = Image.LoadFromFile(path);
            if (image == null || image.IsEmpty()) { return null; }
            var scale = Math.Max(coverWidth / (double)image.GetWidth(), coverHeight / (double)image.GetHeight());
            if (scale < 1.0)
            {
                image.Resize(Math.Max(1, (int)Math.Round(image.GetWidth() * scale)), Math.Max(1, (int)Math.Round(image.GetHeight() * scale)), Image.Interpolation.Lanczos);
            }
            image.GenerateMipmaps();
            return image;
        }
        catch (Exception e)
        {
            GD.PushWarning($"Could not read the picture: {e.Message}");
            return null;
        }
    }
}
