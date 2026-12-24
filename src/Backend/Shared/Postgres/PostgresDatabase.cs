using Dapper;
using Npgsql;

namespace Backend.Shared.Postgres;

/// <summary>PostgreSQL database of one domain. Each domain owns its own schema and tables.</summary>
public abstract class PostgresDatabase(string connectionString) : IAsyncDisposable, IDisposable
{
    private readonly NpgsqlDataSource _dataSource = NpgsqlDataSource.Create(connectionString);

    /// <summary>Name of the schema owned by the domain.</summary>
    protected abstract string Schema { get; }

    /// <summary>Idempotent SQL that creates the schema and its tables.</summary>
    protected abstract string CreateSchemaSql { get; }

    /// <summary>Cheap query that fails when the tables cannot be read.</summary>
    public abstract string HealthSql { get; }

    public ValueTask<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken = default) =>
        _dataSource.OpenConnectionAsync(cancellationToken);

    public async Task CreateSchemaAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // The advisory lock serializes instances starting together: "IF NOT EXISTS" alone can still collide.
        await connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_xact_lock(hashtext(@key))",
            new { key = $"{Schema}.schema" },
            transaction,
            cancellationToken: cancellationToken));
        await connection.ExecuteAsync(
            new CommandDefinition(CreateSchemaSql, transaction: transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return _dataSource.DisposeAsync();
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _dataSource.Dispose();
    }
}
