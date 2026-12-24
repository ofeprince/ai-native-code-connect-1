using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Frontend.Features.Posts.Application;

namespace Frontend.Features.Posts.Infrastructure;

public sealed class PostsApiClient(HttpClient http) : IPostsApiClient
{
    public Task<ApiResult<PostPage>> SearchAsync(FeedFilter filter, CancellationToken cancellationToken) =>
        GetAsync<PostPage>($"api/posts{filter.ToApiQuery()}", cancellationToken);

    public Task<ApiResult<IReadOnlyList<string>>> TagsAsync(CancellationToken cancellationToken) =>
        GetAsync<IReadOnlyList<string>>("api/tags", cancellationToken);

    public Task<ApiResult<PostItem>> FindAsync(Guid id, CancellationToken cancellationToken) =>
        GetAsync<PostItem>($"api/posts/{id}", cancellationToken);

    public Task<ApiResult<IReadOnlyList<CommentItem>>> CommentsAsync(Guid id, CancellationToken cancellationToken) =>
        GetAsync<IReadOnlyList<CommentItem>>($"api/posts/{id}/comments", cancellationToken);

    public async Task<ApiStatus> SetLikeAsync(Guid id, bool liked, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            liked ? HttpMethod.Put : HttpMethod.Delete, $"api/posts/{id}/likes/me");
        using var response = await SendAsync(request, cancellationToken);

        return Status(response);
    }

    public async Task<ApiStatus> CommentAsync(Guid id, string body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/posts/{id}/comments")
        {
            Content = JsonContent.Create(new { body }),
        };
        using var response = await SendAsync(request, cancellationToken);

        return Status(response);
    }

    public async Task<ApiResult<Guid>> PublishAsync(NewPost post, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(post.Title), "title" },
            { new StringContent(post.Description), "description" },
        };
        foreach (var tag in post.Tags)
        {
            form.Add(new StringContent(tag), "tags");
        }

        if (post.Image is { Length: > 0 } image)
        {
            form.Add(new StreamContent(image.OpenReadStream()), "image", "image");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/posts") { Content = form };
        using var response = await SendAsync(request, cancellationToken);
        var status = Status(response);
        if (status != ApiStatus.Success)
        {
            return new(status, default);
        }

        var created = await response!.Content.ReadFromJsonAsync<PostItem>(cancellationToken);

        return new(status, created!.Id);
    }

    public async Task<ThumbnailFile?> ThumbnailAsync(Guid id, int width, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/posts/{id}/thumbnail?width={width}");
        using var response = await SendAsync(request, cancellationToken);

        return response is { IsSuccessStatusCode: true }
            ? new ThumbnailFile(
                await response.Content.ReadAsByteArrayAsync(cancellationToken),
                response.Content.Headers.ContentType?.MediaType ?? "image/webp",
                response.Headers.ETag?.Tag)
            : null;
    }

    private async Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = await SendAsync(request, cancellationToken);
        var status = Status(response);

        if (status != ApiStatus.Success)
        {
            return new(status, default);
        }

        try
        {
            return new(status, await response!.Content.ReadFromJsonAsync<T>(cancellationToken));
        }
        catch (JsonException)
        {
            return new(ApiStatus.Unavailable, default);
        }
    }

    private static ApiStatus Status(HttpResponseMessage? response) => response?.StatusCode switch
    {
        HttpStatusCode.OK or HttpStatusCode.Created or HttpStatusCode.NoContent => ApiStatus.Success,
        HttpStatusCode.NotFound => ApiStatus.NotFound,
        HttpStatusCode.Unauthorized => ApiStatus.Unauthorized,
        HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge => ApiStatus.Invalid,
        _ => ApiStatus.Unavailable,
    };

    /// <summary>Returns null when the backend could not be reached.</summary>
    private async Task<HttpResponseMessage?> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout.
            return null;
        }
    }
}
