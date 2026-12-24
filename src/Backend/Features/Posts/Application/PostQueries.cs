using Backend.Features.Posts.Domain;

namespace Backend.Features.Posts.Application;

public sealed class SearchPosts(IPostRepository posts)
{
    public Task<PostPage> ExecuteAsync(PostQuery query, Guid? viewerId, CancellationToken cancellationToken) =>
        posts.SearchAsync(
            query with
            {
                Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
                Tags = Post.NormalizeTags(query.Tags),
            },
            viewerId,
            cancellationToken);
}

public sealed class GetPost(IPostRepository posts)
{
    public Task<PostSummary?> ExecuteAsync(Guid id, Guid? viewerId, CancellationToken cancellationToken) =>
        posts.FindAsync(id, viewerId, cancellationToken);
}

public sealed class GetThumbnail(IPostRepository posts)
{
    /// <summary>Widths that do not exist get the closest larger version.</summary>
    public Task<Thumbnail?> ExecuteAsync(Guid postId, int width, CancellationToken cancellationToken) =>
        posts.FindThumbnailAsync(
            postId,
            Thumbnail.Widths.FirstOrDefault(available => available >= width, Thumbnail.Widths[^1]),
            cancellationToken);
}

public sealed class SetLike(IPostRepository posts)
{
    public Task<bool> ExecuteAsync(Guid postId, Guid userId, bool liked, CancellationToken cancellationToken) =>
        posts.SetLikeAsync(postId, userId, liked, cancellationToken);
}

public sealed class ListComments(IPostRepository posts)
{
    /// <summary>Returns null when the post does not exist.</summary>
    public async Task<IReadOnlyList<Comment>?> ExecuteAsync(Guid postId, CancellationToken cancellationToken) =>
        await posts.ExistsAsync(postId, cancellationToken)
            ? await posts.ListCommentsAsync(postId, cancellationToken)
            : null;
}

public sealed class ListTags(IPostRepository posts)
{
    private const int Limit = 8;

    public Task<IReadOnlyList<string>> ExecuteAsync(CancellationToken cancellationToken) =>
        posts.ListTagsAsync(Limit, cancellationToken);
}
