using Backend.Features.Auth.Application;
using Backend.Features.Auth.Domain;
using Dapper;
using Npgsql;

namespace Backend.Features.Auth.Infrastructure;

public sealed class PostgresUserRepository(AuthDatabase database) : IUserRepository
{
    private const string SelectUser =
        "SELECT id AS Id, name AS Name, email AS Email, password_hash AS PasswordHash FROM auth.users";

    public async Task<bool> TryAddAsync(User user)
    {
        await using var connection = await database.OpenAsync();

        try
        {
            await connection.ExecuteAsync(
                "INSERT INTO auth.users (id, name, email, password_hash) VALUES (@Id, @Name, @Email, @PasswordHash)",
                user);
            return true;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return false;
        }
    }

    public Task<User?> FindByEmailAsync(string email) =>
        FindAsync($"{SelectUser} WHERE email = @email", new { email });

    public Task<User?> FindByIdAsync(Guid id) =>
        FindAsync($"{SelectUser} WHERE id = @id", new { id });

    private async Task<User?> FindAsync(string sql, object parameters)
    {
        await using var connection = await database.OpenAsync();

        return await connection.QuerySingleOrDefaultAsync<User>(sql, parameters);
    }
}
