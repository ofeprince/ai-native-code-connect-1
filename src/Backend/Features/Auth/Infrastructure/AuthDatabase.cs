using Dapper;
using Npgsql;

namespace Backend.Features.Auth.Infrastructure;

/// <summary>PostgreSQL database of the Auth domain. Its tables live in the <c>auth</c> schema.</summary>
public sealed class AuthDatabase(string connectionString) : IAsyncDisposable, IDisposable
{
    // The advisory lock serializes instances starting together: "IF NOT EXISTS" alone can still collide.
    private const string CreateSchema =
        """
        SELECT pg_advisory_xact_lock(hashtext('auth.schema'));

        CREATE SCHEMA IF NOT EXISTS auth;

        CREATE TABLE IF NOT EXISTS auth.users (
            id uuid PRIMARY KEY,
            name text NOT NULL,
            email text NOT NULL UNIQUE,
            password_hash text NOT NULL
        );
        """;

    private readonly NpgsqlDataSource _dataSource = NpgsqlDataSource.Create(connectionString);

    public ValueTask<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken = default) =>
        _dataSource.OpenConnectionAsync(cancellationToken);

    public async Task CreateSchemaAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await connection.ExecuteAsync(
            new CommandDefinition(CreateSchema, transaction: transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => _dataSource.DisposeAsync();

    public void Dispose() => _dataSource.Dispose();
}
