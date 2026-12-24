namespace Frontend.Features.Auth.Application;

/// <summary>The signed in session of the current visitor.</summary>
public interface IUserSession
{
    Task StartAsync(SessionToken token, bool persistent);

    Task EndAsync();
}
