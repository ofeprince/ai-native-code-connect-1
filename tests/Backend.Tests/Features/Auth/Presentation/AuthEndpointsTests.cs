using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backend.Tests.Features.Auth.Presentation;

public class AuthEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory
        .WithWebHostBuilder(host => host.UseSetting("Auth:DatabaseName", Guid.NewGuid().ToString()))
        .CreateClient();

    private Task<HttpResponseMessage> RegisterAsync(string name, string email, string password) =>
        _client.PostAsJsonAsync("/api/users", new { name, email, password });

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/sessions", new { email, password });

    [Fact]
    public async Task Register_returns_201_with_the_location_of_the_user()
    {
        var response = await RegisterAsync("Ana", "ana@example.com", "senha-segura");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await _client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, user.StatusCode);
        var body = await user.Content.ReadAsStringAsync();
        Assert.Contains("\"name\":\"Ana\"", body);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("", "ana@example.com", "senha-segura")]
    [InlineData("Ana", "nao-e-email", "senha-segura")]
    [InlineData("Ana", "ana@example.com", "1234567")]
    public async Task Register_with_invalid_data_returns_400(string name, string email, string password)
    {
        var response = await RegisterAsync(name, email, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Register_with_a_used_email_returns_409()
    {
        await RegisterAsync("Ana", "ana@example.com", "senha-segura");

        var response = await RegisterAsync("Ana", "ana@example.com", "senha-segura");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Unknown_user_returns_404()
    {
        var response = await _client.GetAsync($"/api/users/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_a_registered_account_returns_the_success_message()
    {
        await RegisterAsync("Ana", "ana@example.com", "senha-segura");

        var response = await LoginAsync("ana@example.com", "senha-segura");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("{\"message\":\"Login realizado com sucesso\"}", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("ana@example.com", "senha-errada")]
    [InlineData("bia@example.com", "senha-segura")]
    public async Task Login_with_wrong_credentials_returns_401(string email, string password)
    {
        await RegisterAsync("Ana", "ana@example.com", "senha-segura");

        var response = await LoginAsync(email, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_with_empty_fields_returns_400()
    {
        var response = await LoginAsync("", "");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
