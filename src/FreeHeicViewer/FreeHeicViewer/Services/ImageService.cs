using System.IO;
using System.Windows.Media.Imaging;
using ImageMagick;

namespace FreeHeicViewer.Services;

/// <summary>
/// Loads HEIC / HEIF / AVIF images using ImageMagick (Magick.NET)
/// and converts them to WPF-compatible BitmapSource objects.
/// </summary>
public static class ImageService
{
    /// <summary>
    /// Supported image file extensions.
    /// </summary>
    private static readonly HashSet<string> HeicExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".heic", ".heif", ".heics", ".heifs", ".hif", ".avif"
        };

    /// <summary>
    /// Load any supported image and return a frozen BitmapSource (thread-safe).
    /// Falls back to WPF's built-in decoder for non-HEIC formats.
    /// </summary>
    public static BitmapSource LoadImage(string filePath)
    {
        var ext = Path.GetExtension(filePath);

        if (HeicExtensions.Contains(ext))
        {
            return LoadWithMagick(filePath);
        }

        // For standard formats (png, jpg, …) use WPF's built-in decoder
        return LoadWithWpf(filePath);
    }

    /// <summary>
    /// Convert the source image to the format implied by the output extension
    /// and save to disk.
    /// </summary>
    public static void ConvertAndSave(string sourcePath, string destPath)
    {
        using var image = new MagickImage(sourcePath);
        image.AutoOrient();

        var ext = Path.GetExtension(destPath).ToLowerInvariant();
        var format = ext switch
        {
            ".png"  => MagickFormat.Png,
            ".jpg" or ".jpeg" => MagickFormat.Jpeg,
            ".bmp"  => MagickFormat.Bmp,
            ".tiff" or ".tif" => MagickFormat.Tiff,
            ".webp" => MagickFormat.WebP,
            _       => MagickFormat.Png
        };

        if (format == MagickFormat.Jpeg)
        {
            image.Quality = 95;
        }

        image.Write(destPath, format);
    }

    // ──────────────────────────────────────────────────────────────────
    //  Private helpers
    // ──────────────────────────────────────────────────────────────────

    private static BitmapSource LoadWithMagick(string filePath)
    {
        using var image = new MagickImage(filePath);
        image.AutoOrient();       // honour EXIF rotation (iPhone photos)

        // Cap extremely large images to avoid out-of-memory
        const int MaxDim = 16384;
        if (image.Width > MaxDim || image.Height > MaxDim)
        {
            var geo = new MagickGeometry(MaxDim, MaxDim)
            {
                IgnoreAspectRatio = false
            };
            image.Resize(geo);
        }

        // Fastest path: write to BMP in memory → decode with WPF
        using var ms = new MemoryStream();
        image.Write(ms, MagickFormat.Bmp);
        ms.Position = 0;

        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.EndInit();
        bmp.Freeze();   // make cross-thread safe

        return bmp;
    }

    private static BitmapSource LoadWithWpf(string filePath)
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.UriSource = new Uri(filePath, UriKind.Absolute);
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }
}
