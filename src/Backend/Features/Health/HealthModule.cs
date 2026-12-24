namespace Backend.Features.Health;

public static class HealthModule
{
    public static IServiceCollection AddHealthFeature(this IServiceCollection services)
    {
        // Each domain registers its own checks; this slice only reports them.
        services.AddHealthChecks();

        return services;
    }
}
