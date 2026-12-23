using Backend.Features.Auth.Domain;

namespace Backend.Features.Auth.Application;

public interface IUserRepository
{
    /// <summary>Returns false when the email is already in use.</summary>
    Task<bool> TryAddAsync(User user);

    Task<User?> FindByEmailAsync(string email);

    Task<User?> FindByIdAsync(Guid id);
}
