using Frontend.Features.Auth.Application;

namespace Frontend.Tests.Features.Auth;

internal sealed class FakeAuthApiClient : IAuthApiClient
{
    public RegisterResult RegisterResult { get; init; } = RegisterResult.Success;

    public LoginResult LoginResult { get; init; } = LoginResult.Success;

    public int Calls { get; private set; }

    public Task<RegisterResult> RegisterAsync(string name, string email, string password, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(RegisterResult);
    }

    public Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(LoginResult);
    }
}
