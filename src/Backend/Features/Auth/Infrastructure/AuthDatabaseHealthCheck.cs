using Dapper;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Backend.Features.Auth.Infrastructure;

public sealed class AuthDatabaseHealthCheck(AuthDatabase database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM auth.users)", cancellationToken: cancellationToken));

        return HealthCheckResult.Healthy();
    }
}
