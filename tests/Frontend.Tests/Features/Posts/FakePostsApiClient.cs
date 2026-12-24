using Frontend.Features.Posts.Application;

namespace Frontend.Tests.Features.Posts;

internal sealed class FakePostsApiClient : IPostsApiClient
{
    public static readonly PostItem WithImage = new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"), "Com imagem", "Descrição um", ["React"], "Ana Souza",
        DateTimeOffset.UnixEpoch, 3, 1, false, "abc123");

    public static readonly PostItem WithoutImage = new(
        Guid.Parse("22222222-2222-2222-2222-222222222222"), "Sem imagem", "Descrição dois", ["CSS"], "Bia",
        DateTimeOffset.UnixEpoch, 1, 0, true, null);

    public ApiStatus Status { get; init; } = ApiStatus.Success;

    public IReadOnlyList<PostItem> Posts { get; init; } = [WithImage, WithoutImage];

    public List<string> Calls { get; } = [];

    private Task<ApiResult<T>> Result<T>(T value, string call)
    {
        Calls.Add(call);
        return Task.FromResult(new ApiResult<T>(Status, Status == ApiStatus.Success ? value : default));
    }

    public Task<ApiResult<PostPage>> SearchAsync(FeedFilter filter, CancellationToken cancellationToken) =>
        Result(new PostPage(Posts, Posts.Count, filter.Page, 10), $"search {filter.ToApiQuery()}");

    public Task<ApiResult<IReadOnlyList<string>>> TagsAsync(CancellationToken cancellationToken) =>
        Result<IReadOnlyList<string>>(["React", "CSS"], "tags");

    public Task<ApiResult<PostItem>> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Result(Posts.FirstOrDefault(post => post.Id == id)!, $"find {id}");

    public Task<ApiResult<IReadOnlyList<CommentItem>>> CommentsAsync(Guid id, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<CommentItem>>(
            [new CommentItem("Márcia", "Muito bom!", DateTimeOffset.UnixEpoch)], $"comments {id}");

    public Task<ApiStatus> SetLikeAsync(Guid id, bool liked, CancellationToken cancellationToken)
    {
        Calls.Add($"like {id} {liked}");
        return Task.FromResult(Status);
    }

    public Task<ApiStatus> CommentAsync(Guid id, string body, CancellationToken cancellationToken)
    {
        Calls.Add($"comment {id} {body}");
        return Task.FromResult(Status);
    }

    public Task<ApiResult<Guid>> PublishAsync(NewPost post, CancellationToken cancellationToken) =>
        Result(WithImage.Id, $"publish {post.Title} [{string.Join(",", post.Tags)}]");

    public Task<ThumbnailFile?> ThumbnailAsync(Guid id, int width, CancellationToken cancellationToken) =>
        Task.FromResult(id == WithImage.Id ? new ThumbnailFile([1, 2, 3], "image/webp", "\"abc123\"") : null);
}
