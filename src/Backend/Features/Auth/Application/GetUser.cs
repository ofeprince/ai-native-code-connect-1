using Backend.Features.Auth.Domain;

namespace Backend.Features.Auth.Application;

public sealed class GetUser(IUserRepository users)
{
    public Task<User?> ExecuteAsync(Guid id) => users.FindByIdAsync(id);
}
