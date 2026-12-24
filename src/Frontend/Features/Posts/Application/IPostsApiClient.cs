namespace Frontend.Features.Posts.Application;

public enum ApiStatus
{
    Success,
    NotFound,
    Unauthorized,
    Invalid,
    Unavailable,
}

/// <summary>The value is present only on success.</summary>
public sealed record ApiResult<T>(ApiStatus Status, T? Value);

public interface IPostsApiClient
{
    Task<ApiResult<PostPage>> SearchAsync(FeedFilter filter, CancellationToken cancellationToken);

    Task<ApiResult<IReadOnlyList<string>>> TagsAsync(CancellationToken cancellationToken);

    Task<ApiResult<PostItem>> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<ApiResult<IReadOnlyList<CommentItem>>> CommentsAsync(Guid id, CancellationToken cancellationToken);

    Task<ApiStatus> SetLikeAsync(Guid id, bool liked, CancellationToken cancellationToken);

    Task<ApiStatus> CommentAsync(Guid id, string body, CancellationToken cancellationToken);

    /// <summary>The value is the id of the new post.</summary>
    Task<ApiResult<Guid>> PublishAsync(NewPost post, CancellationToken cancellationToken);

    /// <summary>Returns null when there is no image or it cannot be fetched.</summary>
    Task<ThumbnailFile?> ThumbnailAsync(Guid id, int width, CancellationToken cancellationToken);
}
