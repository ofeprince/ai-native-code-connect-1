using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Backend.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backend.Tests.Shared.OpenApi;

public class OpenApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string DocumentUrl = "/swagger/v1/swagger.json";

    private readonly WebApplicationFactory<Program> _factory = factory
        .WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Auth", TestDatabase.Create()));

    private async Task<JsonElement> DocumentAsync() =>
        JsonDocument.Parse(await _factory.CreateClient().GetStringAsync(DocumentUrl)).RootElement;

    [Theory]
    [InlineData("/api/users", "post", "201,400,409")]
    [InlineData("/api/sessions", "post", "200,400,401")]
    [InlineData("/api/users/{id}", "get", "200,401,403,404")]
    [InlineData("/api/health", "get", "200,503")]
    public async Task Every_endpoint_is_described_with_its_responses(string path, string method, string statuses)
    {
        var operation = (await DocumentAsync()).GetProperty("paths").GetProperty(path).GetProperty(method);

        Assert.NotEmpty(operation.GetProperty("summary").GetString()!);
        Assert.NotEmpty(operation.GetProperty("description").GetString()!);
        var responses = operation.GetProperty("responses").EnumerateObject().ToList();
        Assert.Equal(statuses.Split(','), responses.Select(response => response.Name).Order());
        Assert.All(responses, response => Assert.NotEmpty(response.Value.GetProperty("description").GetString()!));
    }

    [Fact]
    public async Task Only_the_protected_endpoint_requires_a_bearer_token()
    {
        var document = await DocumentAsync();

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        var secured =
            from path in document.GetProperty("paths").EnumerateObject()
            from operation in path.Value.EnumerateObject()
            where operation.Value.TryGetProperty("security", out var security)
                && security.EnumerateArray().Any(item => item.TryGetProperty("Bearer", out _))
            select $"{operation.Name} {path.Name}";
        Assert.Equal(["get /api/users/{id}"], secured);
    }

    [Fact]
    public async Task Document_has_a_title_and_described_tags()
    {
        var document = await DocumentAsync();

        Assert.NotEmpty(document.GetProperty("info").GetProperty("title").GetString()!);
        Assert.NotEmpty(document.GetProperty("info").GetProperty("description").GetString()!);
        var tags = document.GetProperty("tags").EnumerateArray().ToList();
        Assert.Equal(["Saúde", "Sessões", "Usuários"], tags.Select(tag => tag.GetProperty("name").GetString()).Order());
        Assert.All(tags, tag => Assert.NotEmpty(tag.GetProperty("description").GetString()!));
    }

    [Theory]
    [InlineData("/swagger/index.html")]
    [InlineData(DocumentUrl)]
    public async Task Swagger_is_not_exposed_in_production(string url)
    {
        using var production = _factory.WithWebHostBuilder(host => host
            .UseEnvironment("Production")
            .UseSetting("Auth:Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));

        var response = await production.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
