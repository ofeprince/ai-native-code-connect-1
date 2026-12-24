using Backend.Shared.Postgres;

namespace Backend.Features.Auth.Infrastructure;

/// <summary>PostgreSQL database of the Auth domain. Its tables live in the <c>auth</c> schema.</summary>
public sealed class AuthDatabase(string connectionString) : PostgresDatabase(connectionString)
{
    protected override string Schema => "auth";

    public override string HealthSql => "SELECT EXISTS (SELECT 1 FROM auth.users)";

    protected override string CreateSchemaSql =>
        """
        CREATE SCHEMA IF NOT EXISTS auth;

        CREATE TABLE IF NOT EXISTS auth.users (
            id uuid PRIMARY KEY,
            name text NOT NULL,
            email text NOT NULL UNIQUE,
            password_hash text NOT NULL
        );
        """;
}
