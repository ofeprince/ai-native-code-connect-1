namespace Backend.Features.Posts.Domain;

/// <summary>One resized version of a post image, in WebP. <paramref name="Hash"/> identifies its content.</summary>
public sealed record Thumbnail(int Width, byte[] Content, string Hash)
{
    public static readonly IReadOnlyList<int> Widths = [480, 960];
}
