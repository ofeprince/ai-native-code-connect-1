using System.Net;
using System.Text.RegularExpressions;
using Frontend.Features.Auth.Application;
using Frontend.Features.Posts.Application;
using Frontend.Tests.Features.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Frontend.Tests.Features.Auth.Presentation;

namespace Frontend.Tests.Features.Posts.Presentation;

public class PostsPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid Id = FakePostsApiClient.WithImage.Id;

    private HttpClient Client(FakePostsApiClient? posts = null) => factory
        .WithWebHostBuilder(host => host.ConfigureTestServices(services =>
        {
            services.AddSingleton<IAuthApiClient>(new FakeAuthApiClient());
            services.AddSingleton<IPostsApiClient>(posts ?? new FakePostsApiClient());
        }))
        .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task<string> Html(HttpClient client, string url) =>
        WebUtility.HtmlDecode(await client.GetStringAsync(url));

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string page, string url, params (string Name, string Value)[] fields)
    {
        var token = Regex.Match(
            await client.GetStringAsync(page),
            "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        return await client.PostAsync(url, new FormUrlEncodedContent(fields
            .Append(("__RequestVerificationToken", token))
            .Select(field => KeyValuePair.Create(field.Item1, field.Item2))));
    }

    private static async Task<HttpClient> SignedIn(HttpClient client)
    {
        var response = await PostFormAsync(
            client, "/login", "/login", ("Input.EmailOrUsername", "ana@example.com"), ("Input.Password", "12345678"));
        Assert.Equal("/feed", response.Headers.Location?.ToString());

        return client;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/feed")]
    public async Task Visitors_see_the_feed_but_cannot_interact(string url)
    {
        var html = await Html(Client(), url);

        Assert.Contains("Com imagem", html);
        Assert.Contains("Entrar", html);
        Assert.DoesNotContain("handler=Like", html);
        Assert.DoesNotContain(">Sair<", html);
        Assert.Single(Regex.Matches(html, "<main[ >]"));
        Assert.Single(Regex.Matches(html, "<h1[ >]"));
        Assert.Matches("<meta name=\"description\" content=\"[^\"]{20,}\"", html);
        Assert.DoesNotContain("href=\"#\"", html);
    }

    [Fact]
    public async Task Fonts_are_preloaded_from_the_addresses_the_stylesheet_uses()
    {
        var client = Client();

        var html = await Html(client, "/feed");
        var css = await client.GetStringAsync("/css/site.css");

        var used = Regex.Matches(css, "url\\(\"\\.\\.(/fonts/[^\"]+)\"\\)").Select(match => match.Groups[1].Value);
        var preloaded = Regex.Matches(html, "<link rel=\"preload\" href=\"([^\"]+)\" as=\"font\"").Select(match => match.Groups[1].Value);
        Assert.Equal(used, preloaded);
    }

    [Fact]
    public async Task Missing_thumbnails_use_the_placeholder()
    {
        var client = Client();

        var html = await Html(client, "/feed");

        Assert.Contains($"src=\"/posts/{Id}/thumbnail?width=480&v=abc123\"", html);
        Assert.Contains("fetchpriority=\"high\"", html);
        Assert.Matches("src=\"/images/posts/placeholder(\\.[a-z0-9]+)?\\.svg\"", html);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/images/posts/placeholder.svg")).StatusCode);
    }

    [Fact]
    public async Task Search_is_a_form_that_the_backend_answers_with_the_applied_filters()
    {
        var posts = new FakePostsApiClient();

        var html = await Html(Client(posts), "/feed?search=api&tags=CSS&sort=popular&pagina=2");

        Assert.Contains("search ?search=api&tags=CSS&sort=popular&page=2", posts.Calls);
        Assert.Contains("role=\"search\"", html);
        Assert.Matches("<label[^>]*for=\"search\"", html);
        Assert.Matches("<input[^>]*name=\"search\"[^>]*value=\"api\"", html);
        Assert.Matches("<input[^>]*value=\"CSS\"[^>]*checked", html);
        Assert.Contains("Limpar tudo", html);
        Assert.Contains("aria-current=\"page\"", html);
    }

    [Theory]
    [InlineData(ApiStatus.Unavailable, "role=\"alert\"")]
    [InlineData(ApiStatus.Success, "role=\"status\"")]
    public async Task Failure_and_empty_states_are_announced(ApiStatus status, string role)
    {
        var html = await Html(Client(new FakePostsApiClient { Status = status, Posts = [] }), "/feed");

        Assert.Contains($"class=\"notice\" {role}", html);
    }

    [Fact]
    public async Task Signed_in_users_can_like_and_log_out()
    {
        var posts = new FakePostsApiClient();
        var client = await SignedIn(Client(posts));

        var html = await Html(client, "/feed");
        Assert.Contains("Login realizado com sucesso", html);
        Assert.Contains("handler=Like", html);
        Assert.Contains("aria-pressed=\"true\"", html);
        Assert.Contains("Sair", html);

        var like = await PostFormAsync(
            client, "/feed", "/feed?handler=Like", ("id", Id.ToString()), ("liked", "true"), ("returnUrl", "/feed?sort=popular"));
        Assert.Equal($"/feed?sort=popular#post-{Id}", like.Headers.Location?.ToString());
        Assert.Contains($"like {Id} True", posts.Calls);

        var logout = await PostFormAsync(client, "/feed", "/logout");
        Assert.Equal("/feed", logout.Headers.Location?.ToString());
        Assert.DoesNotContain("handler=Like", await Html(client, "/feed"));
    }

    [Fact]
    public async Task Logout_without_the_antiforgery_token_is_rejected()
    {
        var client = await SignedIn(Client());

        var response = await client.PostAsync("/logout", new FormUrlEncodedContent([]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Session_cookie_is_protected_and_does_not_carry_the_token()
    {
        var response = await PostFormAsync(
            Client(), "/login", "/login", ("Input.EmailOrUsername", "ana@example.com"), ("Input.Password", "12345678"));

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("codeconnect.session="));
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=lax", cookie);
        // Only the session key travels: the ticket with the token stays on the server.
        Assert.True(cookie.Split(';')[0].Length < 400, cookie);
    }

    [Fact]
    public async Task Publishing_requires_login()
    {
        var response = await Client().GetAsync("/posts/new");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/login?returnUrl=%2Fposts%2Fnew", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Publish_form_explains_and_validates_its_fields()
    {
        var posts = new FakePostsApiClient();
        var client = await SignedIn(Client(posts));

        var html = await Html(client, "/posts/new");
        HtmlAssert.Required(HtmlAssert.TagById(html, "Input_Title"));
        HtmlAssert.Required(HtmlAssert.TagById(html, "Input_Description"));
        Assert.Contains("enctype=\"multipart/form-data\"", html);

        var invalid = WebUtility.HtmlDecode(await (await PostFormAsync(
            client, "/posts/new", "/posts/new", ("Input.Title", ""))).Content.ReadAsStringAsync());
        Assert.Contains("aria-invalid=\"true\"", HtmlAssert.TagById(invalid, "Input_Description"));
        Assert.DoesNotContain(posts.Calls, call => call.StartsWith("publish"));

        var published = await PostFormAsync(
            client, "/posts/new", "/posts/new",
            ("Input.Title", "Novo"), ("Input.Description", "Texto"), ("Input.Tags", "React, CSS"));
        Assert.Equal($"/posts/{Id}", published.Headers.Location?.ToString());
        Assert.Contains("publish Novo [React,CSS]", posts.Calls);
    }

    [Fact]
    public async Task Details_list_comments_and_invite_visitors_to_log_in()
    {
        var html = await Html(Client(), $"/posts/{Id}");

        Assert.Contains("Muito bom!", html);
        Assert.Contains("Entre para comentar", html);
        Assert.DoesNotContain("handler=Comment", html);
    }

    [Fact]
    public async Task Signed_in_users_can_comment()
    {
        var posts = new FakePostsApiClient();
        var client = await SignedIn(Client(posts));

        var response = await PostFormAsync(
            client, $"/posts/{Id}", $"/posts/{Id}?handler=Comment", ("Comment.Body", "Parabéns"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains($"comment {Id} Parabéns", posts.Calls);
    }

    [Fact]
    public async Task Expired_token_ends_the_session()
    {
        var client = await SignedIn(Client(new FakePostsApiClient { Status = ApiStatus.Unauthorized }));

        var response = await PostFormAsync(
            client, "/login", "/feed?handler=Like", ("id", Id.ToString()), ("liked", "true"));

        Assert.StartsWith("/login", response.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/posts/new")).StatusCode);
    }

    [Fact]
    public async Task Unknown_post_returns_404()
    {
        var response = await Client(new FakePostsApiClient { Status = ApiStatus.NotFound }).GetAsync($"/posts/{Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Thumbnails_are_forwarded_with_cache_headers()
    {
        var client = Client();

        var response = await client.GetAsync($"/posts/{Id}/thumbnail?width=480");

        Assert.Equal("image/webp", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", response.Headers.CacheControl?.ToString());
        Assert.Equal("\"abc123\"", response.Headers.ETag?.Tag);
        var missing = await client.GetAsync($"/posts/{FakePostsApiClient.WithoutImage.Id}/thumbnail?width=480");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
