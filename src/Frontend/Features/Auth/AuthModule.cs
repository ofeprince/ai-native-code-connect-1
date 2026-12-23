using Frontend.Features.Auth.Application;
using Frontend.Features.Auth.Infrastructure;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthFeature(this IServiceCollection services)
    {
        services.AddHttpClient<IAuthApiClient, AuthApiClient>((provider, client) =>
        {
            var baseUrl = provider.GetRequiredService<IConfiguration>()["Backend:BaseUrl"]
                ?? throw new InvalidOperationException("Missing configuration 'Backend:BaseUrl'.");
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        return services.Configure<RazorPagesOptions>(options =>
            options.Conventions.AddPageRoute("/Auth/Presentation/Login", ""));
    }
}
