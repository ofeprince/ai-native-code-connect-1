using Backend.Features.Auth.Domain;

namespace Backend.Features.Auth.Application;

public sealed class AuthenticateUser(IUserRepository users, IPasswordHasher hasher, ITokenIssuer tokens)
{
    /// <summary>Returns null when the email or the password is wrong.</summary>
    public async Task<AccessToken?> ExecuteAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(User.NormalizeEmail(email));

        return user is not null && hasher.Verify(user.PasswordHash, password) ? tokens.Issue(user) : null;
    }
}
