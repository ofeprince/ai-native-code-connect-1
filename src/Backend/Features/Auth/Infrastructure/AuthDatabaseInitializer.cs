namespace Backend.Features.Auth.Infrastructure;

/// <summary>Creates the tables before the API starts serving requests.</summary>
public sealed class AuthDatabaseInitializer(AuthDatabase database) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => database.CreateSchemaAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
