using Dapper;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Backend.Shared.Postgres;

/// <summary>Creates the tables of a domain before the API starts serving requests.</summary>
public sealed class DatabaseInitializer<TDatabase>(TDatabase database) : IHostedService
    where TDatabase : PostgresDatabase
{
    public Task StartAsync(CancellationToken cancellationToken) => database.CreateSchemaAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class DatabaseHealthCheck<TDatabase>(TDatabase database) : IHealthCheck
    where TDatabase : PostgresDatabase
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(database.HealthSql, cancellationToken: cancellationToken));

        return HealthCheckResult.Healthy();
    }
}

public static class DatabaseRegistration
{
    /// <summary>
    /// Registers the database of a domain, configured by <c>ConnectionStrings:{name}</c>,
    /// with its initializer and health check.
    /// </summary>
    public static IServiceCollection AddDomainDatabase<TDatabase>(
        this IServiceCollection services,
        string name,
        Func<string, TDatabase> create)
        where TDatabase : PostgresDatabase
    {
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck<TDatabase>>(
            $"{name.ToLowerInvariant()}-database", timeout: TimeSpan.FromSeconds(5));

        return services
            .AddSingleton(provider => create(ConnectionString(provider.GetRequiredService<IConfiguration>(), name)))
            .AddHostedService<DatabaseInitializer<TDatabase>>();
    }

    // The value holds the database password, so it is never part of an error message.
    private static string ConnectionString(IConfiguration configuration, string name) =>
        configuration.GetConnectionString(name) is { Length: > 0 } connectionString
            ? connectionString
            : throw new InvalidOperationException(
                $"Configure 'ConnectionStrings:{name}' " +
                $"(environment variable 'ConnectionStrings__{name}' or user-secrets).");
}
