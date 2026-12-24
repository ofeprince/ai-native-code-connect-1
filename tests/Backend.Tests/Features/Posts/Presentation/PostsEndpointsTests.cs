using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Backend.Tests.Features.Posts.Infrastructure;
using Backend.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backend.Tests.Features.Posts.Presentation;

public sealed class PostsEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private readonly WebApplicationFactory<Program> _factory = factory.WithWebHostBuilder(host => host
        .UseSetting("ConnectionStrings:Auth", TestDatabase.Create())
        .UseSetting("ConnectionStrings:Posts", TestDatabase.Create())
        .UseSetting("Auth:Jwt:SigningKey", SigningKey)
        .UseSetting("Posts:Seed", "false"));

    private async Task<HttpClient> SignedInAsync(string name = "Ana Souza", string email = "ana@example.com")
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/users", new { name, email, password = "senha-segura" });
        var response = await client.PostAsJsonAsync("/api/sessions", new { email, password = "senha-segura" });
        var session = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());

        return client;
    }

    private static MultipartFormDataContent Form(
        string title = "Meu projeto",
        string description = "Uma descrição",
        string[]? tags = null,
        byte[]? image = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title), "title" },
            { new StringContent(description), "description" },
        };
        foreach (var tag in tags ?? ["React"])
        {
            form.Add(new StringContent(tag), "tags");
        }

        if (image is not null)
        {
            form.Add(new ByteArrayContent(image), "image", "imagem.png");
        }

        return form;
    }

    private static async Task<JsonElement> PublishAsync(HttpClient client, MultipartFormDataContent form)
    {
        var response = await client.PostAsync("/api/posts", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Task<JsonElement> GetJsonAsync(HttpClient client, string url) =>
        client.GetFromJsonAsync<JsonElement>(url);

    private static IEnumerable<string?> Titles(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString());

    [Fact]
    public async Task Published_post_is_public_and_named_after_its_author()
    {
        var author = await SignedInAsync();
        await PublishAsync(author, Form());

        var post = (await GetJsonAsync(_factory.CreateClient(), "/api/posts")).GetProperty("items")[0];

        Assert.Equal("Ana Souza", post.GetProperty("authorName").GetString());
        Assert.False(post.GetProperty("likedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, post.GetProperty("thumbnailVersion").ValueKind);
    }

    [Theory]
    [InlineData("POST", "/api/posts")]
    [InlineData("PUT", "/api/posts/3fa85f64-5717-4562-b3fc-2c963f66afa6/likes/me")]
    [InlineData("DELETE", "/api/posts/3fa85f64-5717-4562-b3fc-2c963f66afa6/likes/me")]
    [InlineData("POST", "/api/posts/3fa85f64-5717-4562-b3fc-2c963f66afa6/comments")]
    public async Task Visitors_cannot_interact(string method, string url)
    {
        var response = await _factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("", "descrição", "React")]
    [InlineData("título", "", "React")]
    [InlineData("título", "descrição", "uma-tag-com-mais-de-trinta-caracteres")]
    public async Task Invalid_post_returns_400(string title, string description, string tag)
    {
        var client = await SignedInAsync();

        var response = await client.PostAsync("/api/posts", Form(title, description, [tag]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task File_that_is_not_an_image_returns_400_and_publishes_nothing()
    {
        var client = await SignedInAsync();

        var response = await client.PostAsync("/api/posts", Form(image: [1, 2, 3]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(Titles(await GetJsonAsync(client, "/api/posts")));
    }

    [Fact]
    public async Task Thumbnail_is_served_with_long_lived_cache_and_etag()
    {
        var client = await SignedInAsync();
        var post = await PublishAsync(client, Form(image: SkiaThumbnailProcessorTests.Image(1000, 700)));
        var url = $"/api/posts/{post.GetProperty("id").GetString()}/thumbnail?width=480";

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/webp", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", response.Headers.CacheControl?.ToString());
        Assert.NotEmpty(post.GetProperty("thumbnailVersion").GetString()!);
        var again = new HttpRequestMessage(HttpMethod.Get, url);
        again.Headers.IfNoneMatch.Add(response.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NotModified, (await client.SendAsync(again)).StatusCode);
    }

    [Fact]
    public async Task Missing_thumbnail_returns_404()
    {
        var client = await SignedInAsync();
        var post = await PublishAsync(client, Form());

        var response = await client.GetAsync($"/api/posts/{post.GetProperty("id").GetString()}/thumbnail?width=480");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Search_matches_title_description_and_tags_literally()
    {
        var client = await SignedInAsync();
        await PublishAsync(client, Form("Painel 100% acessível", "um", ["Front-end"]));
        await PublishAsync(client, Form("API", "serviço de pagamentos", ["Back-end"]));

        Assert.Equal(["Painel 100% acessível"], Titles(await GetJsonAsync(client, "/api/posts?search=ACESS")));
        Assert.Equal(["API"], Titles(await GetJsonAsync(client, "/api/posts?search=pagamentos")));
        Assert.Equal(["API"], Titles(await GetJsonAsync(client, "/api/posts?search=back-")));
        Assert.Equal(["Painel 100% acessível"], Titles(await GetJsonAsync(client, "/api/posts?search=%25")));
        Assert.Empty(Titles(await GetJsonAsync(client, "/api/posts?search=_PI")));
    }

    [Fact]
    public async Task Every_selected_tag_must_be_present_ignoring_case()
    {
        var client = await SignedInAsync();
        await PublishAsync(client, Form("Os dois", tags: ["React", "Acessibilidade"]));
        await PublishAsync(client, Form("Só React", tags: ["React"]));

        var page = await GetJsonAsync(client, "/api/posts?tags=react&tags=ACESSIBILIDADE");

        Assert.Equal(["Os dois"], Titles(page));
        var tags = await GetJsonAsync(client, "/api/tags");
        Assert.Equal("React", tags[0].GetString());
    }

    [Fact]
    public async Task Results_are_ordered_by_date_or_likes_and_paged()
    {
        var client = await SignedInAsync();
        var first = await PublishAsync(client, Form("Primeiro"));
        await PublishAsync(client, Form("Segundo"));
        await client.PutAsync($"/api/posts/{first.GetProperty("id").GetString()}/likes/me", null);

        Assert.Equal(["Segundo", "Primeiro"], Titles(await GetJsonAsync(client, "/api/posts")));
        Assert.Equal(["Primeiro", "Segundo"], Titles(await GetJsonAsync(client, "/api/posts?sort=popular")));
        var page = await GetJsonAsync(client, "/api/posts?page=2&pageSize=1");
        Assert.Equal(["Primeiro"], Titles(page));
        Assert.Equal(2, page.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/posts?pageSize=1000")).StatusCode);
    }

    [Fact]
    public async Task Liking_is_idempotent_and_can_be_undone()
    {
        var client = await SignedInAsync();
        var url = $"/api/posts/{(await PublishAsync(client, Form())).GetProperty("id").GetString()}";

        await client.PutAsync($"{url}/likes/me", null);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{url}/likes/me", null)).StatusCode);

        var liked = await GetJsonAsync(client, url);
        Assert.Equal(1, liked.GetProperty("likes").GetInt32());
        Assert.True(liked.GetProperty("likedByMe").GetBoolean());
        Assert.False((await GetJsonAsync(_factory.CreateClient(), url)).GetProperty("likedByMe").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{url}/likes/me")).StatusCode);
        Assert.Equal(0, (await GetJsonAsync(client, url)).GetProperty("likes").GetInt32());
    }

    [Fact]
    public async Task Comments_are_listed_in_order_with_their_authors()
    {
        var client = await SignedInAsync();
        var url = $"/api/posts/{(await PublishAsync(client, Form())).GetProperty("id").GetString()}";

        var created = await client.PostAsJsonAsync($"{url}/comments", new { body = " Muito bom! " });
        await client.PostAsJsonAsync($"{url}/comments", new { body = "Parabéns" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var comments = await GetJsonAsync(_factory.CreateClient(), $"{url}/comments");
        Assert.Equal(
            ["Muito bom!", "Parabéns"],
            comments.EnumerateArray().Select(comment => comment.GetProperty("body").GetString()));
        Assert.Equal("Ana Souza", comments[0].GetProperty("authorName").GetString());
        Assert.Equal(2, (await GetJsonAsync(client, url)).GetProperty("comments").GetInt32());
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync($"{url}/comments", new { body = "   " })).StatusCode);
    }

    [Fact]
    public async Task Unknown_post_returns_404()
    {
        var client = await SignedInAsync();
        var url = $"/api/posts/{Guid.NewGuid()}";

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{url}/comments")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsync($"{url}/likes/me", null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.PostAsJsonAsync($"{url}/comments", new { body = "oi" })).StatusCode);
    }

    [Fact]
    public async Task Seed_creates_posts_once_with_and_without_thumbnails()
    {
        var connectionString = TestDatabase.Create();
        var seeded = _factory.WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Posts", connectionString)
            .UseSetting("Posts:Seed", "true"));

        var first = await GetJsonAsync(seeded.CreateClient(), "/api/posts?pageSize=50");
        var restarted = _factory.WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Posts", connectionString)
            .UseSetting("Posts:Seed", "true"));
        var second = await GetJsonAsync(restarted.CreateClient(), "/api/posts?pageSize=50");

        Assert.Equal(12, first.GetProperty("total").GetInt32());
        Assert.Equal(12, second.GetProperty("total").GetInt32());
        var versions = first.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("thumbnailVersion").ValueKind)
            .ToList();
        Assert.Contains(JsonValueKind.Null, versions);
        Assert.Contains(JsonValueKind.String, versions);
    }
}
