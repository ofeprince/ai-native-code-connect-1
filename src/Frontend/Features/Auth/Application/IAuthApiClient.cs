namespace Frontend.Features.Auth.Application;

public enum RegisterResult
{
    Success,
    EmailAlreadyRegistered,
    Unavailable,
}

public enum LoginResult
{
    Success,
    InvalidCredentials,
    Unavailable,
}

public sealed record SessionToken(string AccessToken, TimeSpan ExpiresIn);

/// <summary>The token is present only on success.</summary>
public sealed record LoginResponse(LoginResult Result, SessionToken? Token = null);

public interface IAuthApiClient
{
    Task<RegisterResult> RegisterAsync(string name, string email, string password, CancellationToken cancellationToken);

    Task<LoginResponse> LoginAsync(string email, string password, CancellationToken cancellationToken);
}
