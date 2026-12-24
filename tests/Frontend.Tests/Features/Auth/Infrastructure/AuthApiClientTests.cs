using System.Net;
using System.Text;
using Frontend.Features.Auth.Application;
using Frontend.Features.Auth.Infrastructure;

namespace Frontend.Tests.Features.Auth.Infrastructure;

public class AuthApiClientTests
{
    private sealed class StubHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        public string? Path { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Path = request.RequestUri!.AbsolutePath;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return respond();
        }
    }

    private static AuthApiClient CreateClient(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://backend.test") });

    [Theory]
    [InlineData(HttpStatusCode.Created, RegisterResult.Success)]
    [InlineData(HttpStatusCode.Conflict, RegisterResult.EmailAlreadyRegistered)]
    [InlineData(HttpStatusCode.InternalServerError, RegisterResult.Unavailable)]
    public async Task Register_maps_the_response_status(HttpStatusCode status, RegisterResult expected)
    {
        var handler = new StubHandler(() => new HttpResponseMessage(status));

        var result = await CreateClient(handler).RegisterAsync("Ana", "ana@example.com", "12345678", CancellationToken.None);

        Assert.Equal(expected, result);
        Assert.Equal("/api/users", handler.Path);
        Assert.Equal("""{"name":"Ana","email":"ana@example.com","password":"12345678"}""", handler.Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, LoginResult.Success)]
    [InlineData(HttpStatusCode.Unauthorized, LoginResult.InvalidCredentials)]
    [InlineData(HttpStatusCode.InternalServerError, LoginResult.Unavailable)]
    public async Task Login_maps_the_response_status(HttpStatusCode status, LoginResult expected)
    {
        var handler = new StubHandler(() => new HttpResponseMessage(status)
        {
            Content = new StringContent("""{"accessToken":"abc","expiresIn":3600}""", Encoding.UTF8, "application/json"),
        });

        var response = await CreateClient(handler).LoginAsync("ana@example.com", "12345678", CancellationToken.None);

        Assert.Equal(expected, response.Result);
        Assert.Equal(
            expected == LoginResult.Success ? new SessionToken("abc", TimeSpan.FromHours(1)) : null,
            response.Token);
        Assert.Equal("/api/sessions", handler.Path);
        Assert.Equal("""{"email":"ana@example.com","password":"12345678"}""", handler.Body);
    }

    public static TheoryData<Exception> ConnectionFailures => new()
    {
        new HttpRequestException("refused"),
        new TaskCanceledException("timeout"),
    };

    [Theory]
    [MemberData(nameof(ConnectionFailures))]
    public async Task Connection_failure_means_unavailable(Exception failure)
    {
        var client = CreateClient(new StubHandler(() => throw failure));

        Assert.Equal(LoginResult.Unavailable, (await client.LoginAsync("a@b.com", "12345678", CancellationToken.None)).Result);
        Assert.Equal(RegisterResult.Unavailable, await client.RegisterAsync("Ana", "a@b.com", "12345678", CancellationToken.None));
    }
}
