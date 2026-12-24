namespace Frontend.Features.Posts.Application;

public sealed record PostItem(
    Guid Id,
    string Title,
    string Description,
    IReadOnlyList<string> Tags,
    string AuthorName,
    DateTimeOffset CreatedAt,
    int Likes,
    int Comments,
    bool LikedByMe,
    string? ThumbnailVersion);

public sealed record PostPage(IReadOnlyList<PostItem> Items, int Total, int Page, int PageSize)
{
    public int PageCount => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)Total / PageSize);
}

public sealed record CommentItem(string AuthorName, string Body, DateTimeOffset CreatedAt);

public sealed record NewPost(string Title, string Description, IReadOnlyList<string> Tags, IFormFile? Image);

public sealed record ThumbnailFile(byte[] Content, string ContentType, string? ETag);

public static class PostFormat
{
    /// <summary>First letters of the first and last names, used in place of a photo.</summary>
    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return words.Length switch
        {
            0 => "?",
            1 => words[0][..1].ToUpperInvariant(),
            _ => $"{words[0][0]}{words[^1][0]}".ToUpperInvariant(),
        };
    }
}
