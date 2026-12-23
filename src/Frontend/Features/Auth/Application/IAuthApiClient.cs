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

public interface IAuthApiClient
{
    Task<RegisterResult> RegisterAsync(string name, string email, string password, CancellationToken cancellationToken);

    Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken);
}
