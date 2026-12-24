using System.Net;
using System.Net.Http.Json;
using Frontend.Features.Auth.Application;

namespace Frontend.Features.Auth.Infrastructure;

public sealed class AuthApiClient(HttpClient http) : IAuthApiClient
{
    public async Task<RegisterResult> RegisterAsync(string name, string email, string password, CancellationToken cancellationToken)
    {
        using var response = await SendAsync("api/users", new { name, email, password }, cancellationToken);

        return response?.StatusCode switch
        {
            HttpStatusCode.Created => RegisterResult.Success,
            HttpStatusCode.Conflict => RegisterResult.EmailAlreadyRegistered,
            _ => RegisterResult.Unavailable,
        };
    }

    public async Task<LoginResponse> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        using var response = await SendAsync("api/sessions", new { email, password }, cancellationToken);

        if (response?.StatusCode == HttpStatusCode.Unauthorized)
        {
            return new LoginResponse(LoginResult.InvalidCredentials);
        }

        if (response?.StatusCode != HttpStatusCode.OK)
        {
            return new LoginResponse(LoginResult.Unavailable);
        }

        var session = await response.Content.ReadFromJsonAsync<Session>(cancellationToken);

        return session is { AccessToken.Length: > 0 }
            ? new LoginResponse(
                LoginResult.Success,
                new SessionToken(session.AccessToken, TimeSpan.FromSeconds(session.ExpiresIn)))
            : new LoginResponse(LoginResult.Unavailable);
    }

    private sealed record Session(string AccessToken, int ExpiresIn);

    /// <summary>Returns null when the backend could not be reached.</summary>
    private async Task<HttpResponseMessage?> SendAsync(string path, object body, CancellationToken cancellationToken)
    {
        try
        {
            return await http.PostAsJsonAsync(path, body, cancellationToken);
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
