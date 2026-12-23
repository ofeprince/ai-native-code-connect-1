using Backend.Features.Auth.Domain;

namespace Backend.Features.Auth.Application;

public sealed class RegisterUser(IUserRepository users, IPasswordHasher hasher)
{
    /// <summary>Returns null when the email is already in use.</summary>
    public async Task<User?> ExecuteAsync(string name, string email, string password)
    {
        var user = User.Create(name, email, hasher.Hash(password));

        return await users.TryAddAsync(user) ? user : null;
    }
}
