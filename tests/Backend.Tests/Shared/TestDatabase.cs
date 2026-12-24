using Npgsql;
using Testcontainers.PostgreSql;

namespace Backend.Tests.Shared;

/// <summary>
/// One disposable PostgreSQL container per test run, with a new database for each test.
/// Testcontainers removes the container when the run ends.
/// </summary>
public static class TestDatabase
{
    private static readonly Lazy<PostgreSqlContainer> Server = new(() =>
    {
        var container = new PostgreSqlBuilder("postgres:19").Build();
        container.StartAsync().GetAwaiter().GetResult();
        return container;
    });

    /// <summary>Returns the connection string of an empty database.</summary>
    public static string Create()
    {
        var name = $"test_{Guid.NewGuid():N}";

        using var connection = new NpgsqlConnection(Server.Value.GetConnectionString());
        connection.Open();
        using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        command.ExecuteNonQuery();

        return new NpgsqlConnectionStringBuilder(Server.Value.GetConnectionString()) { Database = name }
            .ConnectionString;
    }
}
