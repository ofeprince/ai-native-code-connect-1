using Dapper;
using Microsoft.Data.Sqlite;

namespace Backend.Features.Auth.Infrastructure;

/// <summary>
/// In-memory SQLite database. It only exists while a connection is open,
/// so one is kept open for as long as this instance lives.
/// </summary>
public sealed class AuthDatabase : IDisposable
{
    private readonly string _connectionString;
    private readonly SqliteConnection _keepAlive;

    public AuthDatabase(string name)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = name,
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
        }.ToString();

        _keepAlive = Open();
        _keepAlive.Execute(
            """
            CREATE TABLE IF NOT EXISTS Users (
                Id TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL
            )
            """);
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public void Dispose() => _keepAlive.Dispose();
}
