using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Backend.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Tests.Features.Auth.Presentation;

public class AuthEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Generated per run: no key is ever written to the repository.
    private static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private readonly HttpClient _client = factory
        .WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Auth", TestDatabase.Create())
            .UseSetting("ConnectionStrings:Posts", TestDatabase.Create())
            .UseSetting("Auth:Jwt:SigningKey", SigningKey))
        .CreateClient();

    private sealed record Session(string Message, string AccessToken, string TokenType, int ExpiresIn);

    private Task<HttpResponseMessage> RegisterAsync(string name, string email, string password) =>
        _client.PostAsJsonAsync("/api/users", new { name, email, password });

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/sessions", new { email, password });

    private async Task<string> RegisterAndLoginAsync(string email)
    {
        await RegisterAsync("Ana", email, "senha-segura");
        var response = await LoginAsync(email, "senha-segura");

        return (await response.Content.ReadFromJsonAsync<Session>())!.AccessToken;
    }

    private Task<HttpResponseMessage> GetAsync(string? url, string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return _client.SendAsync(request);
    }

    private static string CreateToken(
        Guid subject,
        string? key = null,
        string issuer = "AiNativeCodeConnect",
        string audience = "AiNativeCodeConnect.Api",
        int expiresInMinutes = 5)
    {
        var expires = DateTime.UtcNow.AddMinutes(expiresInMinutes);

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = expires.AddHours(-1),
            NotBefore = expires.AddHours(-1),
            Expires = expires,
            Claims = new Dictionary<string, object> { ["sub"] = subject.ToString() },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key ?? SigningKey)),
                SecurityAlgorithms.HmacSha256),
        });
    }

    private static Guid IdFrom(Uri? location) => Guid.Parse(location!.ToString().Split('/')[^1]);

    [Fact]
    public async Task Register_returns_201_with_the_location_of_the_user()
    {
        var response = await RegisterAsync("Ana", "ana@example.com", "senha-segura");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var token = await RegisterAndLoginAsync("ana@example.com");
        var user = await GetAsync(response.Headers.Location?.ToString(), token);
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
        var id = Guid.NewGuid();

        var response = await GetAsync($"/api/users/{id}", CreateToken(id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reading_a_user_without_a_token_returns_401()
    {
        var response = await GetAsync($"/api/users/{Guid.NewGuid()}", token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.Single().Scheme);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("wrong key")]
    [InlineData("wrong issuer")]
    [InlineData("wrong audience")]
    [InlineData("unsigned")]
    public async Task Reading_a_user_with_an_invalid_token_returns_401(string problem)
    {
        var id = Guid.NewGuid();
        var token = problem switch
        {
            "expired" => CreateToken(id, expiresInMinutes: -5),
            "wrong key" => CreateToken(id, key: new string('x', 44)),
            "wrong issuer" => CreateToken(id, issuer: "outro"),
            "wrong audience" => CreateToken(id, audience: "outra"),
            _ => string.Join('.', CreateToken(id).Split('.')[..2]) + ".",
        };

        var response = await GetAsync($"/api/users/{id}", token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Reading_another_user_returns_403()
    {
        var other = await RegisterAsync("Bia", "bia@example.com", "senha-segura");
        var token = await RegisterAndLoginAsync("ana@example.com");

        var response = await GetAsync(other.Headers.Location?.ToString(), token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_with_a_registered_account_returns_a_token()
    {
        var registered = await RegisterAsync("Ana", "ana@example.com", "senha-segura");

        var response = await LoginAsync("ana@example.com", "senha-segura");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var session = (await response.Content.ReadFromJsonAsync<Session>(JsonSerializerOptions.Web))!;
        Assert.Equal("Login realizado com sucesso", session.Message);
        Assert.Equal("Bearer", session.TokenType);
        Assert.InRange(session.ExpiresIn, 3590, 3600);
        Assert.Equal(
            IdFrom(registered.Headers.Location).ToString(),
            new JsonWebToken(session.AccessToken).Subject);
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
