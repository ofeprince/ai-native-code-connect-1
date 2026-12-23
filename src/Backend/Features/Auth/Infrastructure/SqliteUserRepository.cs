using Backend.Features.Auth.Application;
using Backend.Features.Auth.Domain;
using Dapper;
using Microsoft.Data.Sqlite;

namespace Backend.Features.Auth.Infrastructure;

public sealed class SqliteUserRepository(AuthDatabase database) : IUserRepository
{
    private const int UniqueConstraintViolation = 2067;
    private const string SelectUser = "SELECT Id, Name, Email, PasswordHash FROM Users";

    public async Task<bool> TryAddAsync(User user)
    {
        await using var connection = database.Open();

        try
        {
            await connection.ExecuteAsync(
                "INSERT INTO Users (Id, Name, Email, PasswordHash) VALUES (@Id, @Name, @Email, @PasswordHash)",
                new { Id = user.Id.ToString(), user.Name, user.Email, user.PasswordHash });
            return true;
        }
        catch (SqliteException exception) when (exception.SqliteExtendedErrorCode == UniqueConstraintViolation)
        {
            return false;
        }
    }

    public Task<User?> FindByEmailAsync(string email) =>
        FindAsync($"{SelectUser} WHERE Email = @email", new { email });

    public Task<User?> FindByIdAsync(Guid id) =>
        FindAsync($"{SelectUser} WHERE Id = @id", new { id = id.ToString() });

    private async Task<User?> FindAsync(string sql, object parameters)
    {
        await using var connection = database.Open();
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(sql, parameters);

        return row is null ? null : new User(Guid.Parse(row.Id), row.Name, row.Email, row.PasswordHash);
    }

    private sealed record UserRow(string Id, string Name, string Email, string PasswordHash);
}
