using Backend.Features.Posts.Domain;

namespace Backend.Features.Posts.Application;

public enum PostSort
{
    Recent,
    Popular,
}

public sealed record PostQuery(string? Search, IReadOnlyList<string> Tags, PostSort Sort, int Page, int PageSize);

/// <summary>A post with its counters, as seen by one viewer.</summary>
public sealed record PostSummary(Post Post, int Likes, int Comments, bool LikedByMe, string? ThumbnailVersion);

public sealed record PostPage(IReadOnlyList<PostSummary> Items, int Total);

public interface IPostRepository
{
    Task<PostPage> SearchAsync(PostQuery query, Guid? viewerId, CancellationToken cancellationToken);

    Task<PostSummary?> FindAsync(Guid id, Guid? viewerId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Saves the post and its images together. Does nothing when the id already exists.</summary>
    Task AddAsync(Post post, IReadOnlyList<Thumbnail> thumbnails, CancellationToken cancellationToken);

    Task<Thumbnail?> FindThumbnailAsync(Guid postId, int width, CancellationToken cancellationToken);

    /// <summary>Returns false when the post does not exist. Repeating the call changes nothing.</summary>
    Task<bool> SetLikeAsync(Guid postId, Guid userId, bool liked, CancellationToken cancellationToken);

    /// <summary>Returns false when the post does not exist.</summary>
    Task<bool> TryAddCommentAsync(Comment comment, CancellationToken cancellationToken);

    Task<IReadOnlyList<Comment>> ListCommentsAsync(Guid postId, CancellationToken cancellationToken);

    /// <summary>Most used tags first.</summary>
    Task<IReadOnlyList<string>> ListTagsAsync(int limit, CancellationToken cancellationToken);
}
