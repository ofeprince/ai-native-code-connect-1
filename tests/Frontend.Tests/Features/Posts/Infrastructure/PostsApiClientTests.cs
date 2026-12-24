using System.Net;
using System.Text;
using Frontend.Features.Posts.Application;
using Frontend.Features.Posts.Infrastructure;

namespace Frontend.Tests.Features.Posts.Infrastructure;

public class PostsApiClientTests
{
    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.PathAndQuery}");
            return Task.FromResult(respond());
        }
    }

    private static PostsApiClient Client(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://backend.test") });

    [Theory]
    [InlineData(HttpStatusCode.NoContent, ApiStatus.Success)]
    [InlineData(HttpStatusCode.Unauthorized, ApiStatus.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound, ApiStatus.NotFound)]
    [InlineData(HttpStatusCode.BadRequest, ApiStatus.Invalid)]
    [InlineData(HttpStatusCode.InternalServerError, ApiStatus.Unavailable)]
    public async Task Maps_the_response_status(HttpStatusCode status, ApiStatus expected)
    {
        var handler = new StubHandler(() => new HttpResponseMessage(status));
        var id = Guid.Empty;

        Assert.Equal(expected, await Client(handler).SetLikeAsync(id, true, CancellationToken.None));
        await Client(handler).SetLikeAsync(id, false, CancellationToken.None);
        Assert.Equal([$"PUT /api/posts/{id}/likes/me", $"DELETE /api/posts/{id}/likes/me"], handler.Requests);
    }

    [Fact]
    public async Task Search_sends_the_filters_and_reads_the_page()
    {
        var handler = new StubHandler(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"items":[],"total":7,"page":1,"pageSize":10}""", Encoding.UTF8, "application/json"),
        });

        var result = await Client(handler).SearchAsync(FeedFilter.From("api", ["CSS"], null, 1), CancellationToken.None);

        Assert.Equal(7, result.Value?.Total);
        Assert.Equal(["GET /api/posts?search=api&tags=CSS"], handler.Requests);
    }

    [Fact]
    public async Task Connection_failure_means_unavailable()
    {
        var client = Client(new StubHandler(() => throw new HttpRequestException("refused")));

        Assert.Equal(ApiStatus.Unavailable, (await client.FindAsync(Guid.Empty, CancellationToken.None)).Status);
        Assert.Null(await client.ThumbnailAsync(Guid.Empty, 480, CancellationToken.None));
    }
}
