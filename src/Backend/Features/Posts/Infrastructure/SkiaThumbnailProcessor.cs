using System.Security.Cryptography;
using Backend.Features.Posts.Application;
using Backend.Features.Posts.Domain;
using SkiaSharp;

namespace Backend.Features.Posts.Infrastructure;

/// <summary>
/// Turns an uploaded image into the WebP versions that are stored: cropped to 16:9 and re-encoded,
/// which also drops metadata and anything hidden in the original file.
/// </summary>
public sealed class SkiaThumbnailProcessor : IThumbnailProcessor
{
    // Decoding allocates 4 bytes per pixel, so the size is checked before it happens.
    private const long MaxPixels = 40_000_000;
    private const int Quality = 80;

    public IReadOnlyList<Thumbnail>? Process(byte[] image)
    {
        using var stream = new SKMemoryStream(image);
        using var codec = SKCodec.Create(stream);
        if (codec is null
            || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp)
            || (long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            return null;
        }

        using var decoded = new SKBitmap(codec.Info.Width, codec.Info.Height);
        if (codec.GetPixels(decoded.Info, decoded.GetPixels()) != SKCodecResult.Success)
        {
            return null;
        }

        using var upright = Upright(decoded, codec.EncodedOrigin);
        using var source = SKImage.FromBitmap(upright);
        var crop = CenterCrop(upright.Width, upright.Height, 16f / 9);

        return [.. Thumbnail.Widths.Select(width => Resize(source, crop, width))];
    }

    private static Thumbnail Resize(SKImage source, SKRect crop, int width)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, width * 9 / 16));
        surface.Canvas.DrawImage(
            source,
            crop,
            SKRect.Create(width, width * 9 / 16),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var snapshot = surface.Snapshot();
        using var data = snapshot.Encode(SKEncodedImageFormat.Webp, Quality);
        var content = data.ToArray();

        return new Thumbnail(width, content, Convert.ToHexStringLower(SHA256.HashData(content))[..16]);
    }

    private static SKRect CenterCrop(int width, int height, float ratio)
    {
        var cropWidth = Math.Min(width, height * ratio);
        var cropHeight = cropWidth / ratio;

        return SKRect.Create((width - cropWidth) / 2, (height - cropHeight) / 2, cropWidth, cropHeight);
    }

    /// <summary>Applies the camera orientation, which re-encoding would otherwise lose.</summary>
    private static SKBitmap Upright(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        var (degrees, swaps) = origin switch
        {
            SKEncodedOrigin.BottomRight => (180, false),
            SKEncodedOrigin.RightTop => (90, true),
            SKEncodedOrigin.LeftBottom => (270, true),
            _ => (0, false),
        };
        if (degrees == 0)
        {
            return bitmap.Copy();
        }

        var rotated = new SKBitmap(swaps ? bitmap.Height : bitmap.Width, swaps ? bitmap.Width : bitmap.Height);
        using var canvas = new SKCanvas(rotated);
        canvas.Translate(rotated.Width / 2f, rotated.Height / 2f);
        canvas.RotateDegrees(degrees);
        using var image = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(image, -bitmap.Width / 2f, -bitmap.Height / 2f, new SKSamplingOptions(SKFilterMode.Nearest));

        return rotated;
    }
}
