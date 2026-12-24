using Backend.Features.Posts.Infrastructure;
using SkiaSharp;

namespace Backend.Tests.Features.Posts.Infrastructure;

public class SkiaThumbnailProcessorTests
{
    private readonly SkiaThumbnailProcessor _processor = new();

    public static byte[] Image(int width, int height, SKEncodedImageFormat format = SKEncodedImageFormat.Png)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    [Fact]
    public void Creates_cropped_webp_versions_in_both_widths()
    {
        var thumbnails = _processor.Process(Image(800, 800));

        Assert.NotNull(thumbnails);
        Assert.Equal([480, 960], thumbnails.Select(thumbnail => thumbnail.Width));
        foreach (var thumbnail in thumbnails)
        {
            using var codec = SKCodec.Create(new MemoryStream(thumbnail.Content));
            Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
            Assert.Equal(thumbnail.Width, codec.Info.Width);
            Assert.Equal(thumbnail.Width * 9 / 16, codec.Info.Height);
            Assert.NotEmpty(thumbnail.Hash);
        }
    }

    [Fact]
    public void Rejects_what_is_not_an_accepted_image()
    {
        Assert.Null(_processor.Process([1, 2, 3, 4]));
        Assert.Null(_processor.Process("<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray()));
        Assert.Null(_processor.Process(Image(10, 10, SKEncodedImageFormat.Png)[..20]));
    }

    [Fact]
    public void Rejects_images_with_too_many_pixels()
    {
        Assert.Null(_processor.Process(Image(8000, 5001)));
    }
}
