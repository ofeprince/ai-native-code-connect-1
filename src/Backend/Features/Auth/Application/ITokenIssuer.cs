using Backend.Features.Auth.Domain;

namespace Backend.Features.Auth.Application;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public interface ITokenIssuer
{
    AccessToken Issue(User user);
}
