using Backend.Features.Auth.Application;
using Backend.Features.Auth.Infrastructure;
using Backend.Tests.Shared;
using Microsoft.Extensions.Options;

namespace Backend.Tests.Features.Auth.Application;

public sealed class AuthUseCasesTests : IAsyncLifetime
{
    private readonly AuthDatabase _database = new(TestDatabase.Create());
    private readonly PostgresUserRepository _users;
    private readonly PasswordHasher _hasher = new();
    private readonly RegisterUser _register;
    private readonly AuthenticateUser _authenticate;

    public AuthUseCasesTests()
    {
        _users = new PostgresUserRepository(_database);
        _register = new RegisterUser(_users, _hasher);
        var tokens = new JwtTokenIssuer(
            Options.Create(new JwtSettings { SigningKey = new string('k', 32) }),
            TimeProvider.System);
        _authenticate = new AuthenticateUser(_users, _hasher, tokens);
    }

    public Task InitializeAsync() => _database.CreateSchemaAsync();

    public async Task DisposeAsync() => await _database.DisposeAsync();

    [Fact]
    public async Task Register_stores_a_hash_and_a_normalized_email()
    {
        var user = await _register.ExecuteAsync(" Ana Souza ", "  Ana@Example.COM ", "senha-segura");

        Assert.NotNull(user);
        Assert.Equal("Ana Souza", user.Name);
        Assert.Equal("ana@example.com", user.Email);
        Assert.NotEqual("senha-segura", user.PasswordHash);
    }

    [Fact]
    public async Task Register_rejects_an_email_already_in_use_ignoring_case()
    {
        await _register.ExecuteAsync("Ana", "ana@example.com", "senha-segura");

        var duplicate = await _register.ExecuteAsync("Outra", "ANA@example.com", "outra-senha");

        Assert.Null(duplicate);
    }

    [Theory]
    [InlineData("ana@example.com", "senha-segura", true)]
    [InlineData(" ANA@example.com ", "senha-segura", true)]
    [InlineData("ana@example.com", "senha-errada", false)]
    [InlineData("bia@example.com", "senha-segura", false)]
    public async Task Authenticate_checks_email_and_password(string email, string password, bool expected)
    {
        await _register.ExecuteAsync("Ana", "ana@example.com", "senha-segura");

        Assert.Equal(expected, await _authenticate.ExecuteAsync(email, password) is not null);
    }
}
