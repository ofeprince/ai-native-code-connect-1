using Backend.Features.Auth.Domain;
using Backend.Features.Auth.Infrastructure;

namespace Backend.Tests.Features.Auth.Infrastructure;

public sealed class SqliteUserRepositoryTests : IDisposable
{
    private readonly AuthDatabase _database = new(Guid.NewGuid().ToString());
    private readonly SqliteUserRepository _users;

    public SqliteUserRepositoryTests() => _users = new SqliteUserRepository(_database);

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Added_user_can_be_found_by_email_and_id()
    {
        var user = User.Create("Ana", "ana@example.com", "hash");

        Assert.True(await _users.TryAddAsync(user));

        Assert.Equivalent(user, await _users.FindByEmailAsync("ana@example.com"));
        Assert.Equivalent(user, await _users.FindByIdAsync(user.Id));
    }

    [Fact]
    public async Task Second_user_with_the_same_email_is_not_added()
    {
        await _users.TryAddAsync(User.Create("Ana", "ana@example.com", "hash"));

        Assert.False(await _users.TryAddAsync(User.Create("Bia", "ana@example.com", "hash")));
    }

    [Fact]
    public async Task Unknown_user_is_not_found()
    {
        Assert.Null(await _users.FindByEmailAsync("ninguem@example.com"));
        Assert.Null(await _users.FindByIdAsync(Guid.NewGuid()));
    }
}
