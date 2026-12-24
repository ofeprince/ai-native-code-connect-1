using Dapper;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Backend.Features.Auth.Infrastructure;

public sealed class AuthDatabaseHealthCheck(AuthDatabase database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var connection = database.Open();
        await connection.ExecuteScalarAsync<long>(
            new CommandDefinition("SELECT COUNT(*) FROM Users", cancellationToken: cancellationToken));

        return HealthCheckResult.Healthy();
    }
}
