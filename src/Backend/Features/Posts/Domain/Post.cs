namespace Backend.Features.Posts.Domain;

public sealed record Post(
    Guid Id,
    string Title,
    string Description,
    IReadOnlyList<string> Tags,
    Guid AuthorId,
    string AuthorName,
    DateTimeOffset CreatedAt)
{
    public const int MaxTitleLength = 100;
    public const int MaxDescriptionLength = 1000;
    public const int MaxTags = 5;
    public const int MaxTagLength = 30;

    public static Post Create(
        string title,
        string description,
        IEnumerable<string> tags,
        Guid authorId,
        string authorName,
        DateTimeOffset createdAt) =>
        new(Guid.NewGuid(), title.Trim(), description.Trim(), NormalizeTags(tags), authorId, authorName, createdAt);

    /// <summary>Trims the tags and drops blank and repeated ones.</summary>
    public static IReadOnlyList<string> NormalizeTags(IEnumerable<string> tags) =>
        [.. tags.Select(tag => tag.Trim()).Where(tag => tag.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
}
