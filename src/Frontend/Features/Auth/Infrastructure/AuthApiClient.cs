using System.Net;
using System.Net.Http.Json;
using Frontend.Features.Auth.Application;

namespace Frontend.Features.Auth.Infrastructure;

public sealed class AuthApiClient(HttpClient http) : IAuthApiClient
{
    public async Task<RegisterResult> RegisterAsync(string name, string email, string password, CancellationToken cancellationToken) =>
        await PostAsync("api/users", new { name, email, password }, cancellationToken) switch
        {
            HttpStatusCode.Created => RegisterResult.Success,
            HttpStatusCode.Conflict => RegisterResult.EmailAlreadyRegistered,
            _ => RegisterResult.Unavailable,
        };

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken) =>
        await PostAsync("api/sessions", new { email, password }, cancellationToken) switch
        {
            HttpStatusCode.OK => LoginResult.Success,
            HttpStatusCode.Unauthorized => LoginResult.InvalidCredentials,
            _ => LoginResult.Unavailable,
        };

    /// <summary>Returns null when the backend could not be reached.</summary>
    private async Task<HttpStatusCode?> PostAsync(string path, object body, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(path, body, cancellationToken);
            return response.StatusCode;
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
