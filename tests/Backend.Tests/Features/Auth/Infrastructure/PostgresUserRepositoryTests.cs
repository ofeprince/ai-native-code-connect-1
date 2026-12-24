using Backend.Features.Auth.Domain;
using Backend.Features.Auth.Infrastructure;
using Backend.Tests.Shared;

namespace Backend.Tests.Features.Auth.Infrastructure;

public sealed class PostgresUserRepositoryTests : IAsyncLifetime
{
    private readonly string _connectionString = TestDatabase.Create();
    private readonly AuthDatabase _database;
    private readonly PostgresUserRepository _users;

    public PostgresUserRepositoryTests()
    {
        _database = new AuthDatabase(_connectionString);
        _users = new PostgresUserRepository(_database);
    }

    public Task InitializeAsync() => _database.CreateSchemaAsync();

    public async Task DisposeAsync() => await _database.DisposeAsync();

    [Fact]
    public async Task Added_user_can_be_found_by_email_and_id()
    {
        var user = User.Create("Ana", "ana@example.com", "hash");

        Assert.True(await _users.TryAddAsync(user));

        Assert.Equal(user, await _users.FindByEmailAsync("ana@example.com"));
        Assert.Equal(user, await _users.FindByIdAsync(user.Id));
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

    [Fact]
    public async Task Users_outlive_the_application_instance_that_added_them()
    {
        var user = User.Create("Ana", "ana@example.com", "hash");
        await _users.TryAddAsync(user);

        await using var restarted = new AuthDatabase(_connectionString);
        await restarted.CreateSchemaAsync();

        Assert.Equal(user, await new PostgresUserRepository(restarted).FindByIdAsync(user.Id));
    }

    [Fact]
    public async Task Schema_can_be_created_again_by_several_instances_at_once()
    {
        await using var other = new AuthDatabase(TestDatabase.Create());

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => other.CreateSchemaAsync()));
    }
}
