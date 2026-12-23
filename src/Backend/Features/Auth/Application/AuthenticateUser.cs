using Backend.Features.Auth.Domain;

namespace Backend.Features.Auth.Application;

public sealed class AuthenticateUser(IUserRepository users, IPasswordHasher hasher)
{
    public async Task<bool> ExecuteAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(User.NormalizeEmail(email));

        return user is not null && hasher.Verify(user.PasswordHash, password);
    }
}
