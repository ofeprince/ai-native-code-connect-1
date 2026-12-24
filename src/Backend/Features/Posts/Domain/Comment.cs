namespace Backend.Features.Posts.Domain;

public sealed record Comment(
    Guid Id,
    Guid PostId,
    Guid AuthorId,
    string AuthorName,
    string Body,
    DateTimeOffset CreatedAt)
{
    public const int MaxBodyLength = 500;

    public static Comment Create(Guid postId, Guid authorId, string authorName, string body, DateTimeOffset createdAt) =>
        new(Guid.NewGuid(), postId, authorId, authorName, body.Trim(), createdAt);
}
