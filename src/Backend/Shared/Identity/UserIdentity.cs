using System.Security.Claims;

namespace Backend.Shared.Identity;

/// <summary>Claim names of the access token, shared by who issues and who reads it.</summary>
public static class IdentityClaims
{
    public const string Id = "sub";

    public const string Name = "name";
}

/// <summary>Who is making the request, as far as any domain needs to know.</summary>
public sealed record UserIdentity(Guid Id, string Name)
{
    /// <summary>Returns null when the token does not carry both the id and the name.</summary>
    public static UserIdentity? From(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(IdentityClaims.Id), out var id)
        && principal.FindFirstValue(IdentityClaims.Name) is { Length: > 0 } name
            ? new UserIdentity(id, name)
            : null;
}
