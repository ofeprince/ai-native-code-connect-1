using Backend.Features.Posts.Domain;

namespace Backend.Features.Posts.Application;

public interface IThumbnailProcessor
{
    /// <summary>Returns null when the bytes are not an accepted image.</summary>
    IReadOnlyList<Thumbnail>? Process(byte[] image);
}
