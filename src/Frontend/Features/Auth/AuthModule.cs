using Frontend.Features.Auth.Application;
using Frontend.Features.Auth.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection.Extensions;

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

        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSingleton<ITicketStore, SessionTicketStore>();
        services.AddScoped<IUserSession, CookieUserSession>();

        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "codeconnect.session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.IsEssential = true;
                options.LoginPath = "/login";
                options.ReturnUrlParameter = "returnUrl";
                options.SlidingExpiration = false;
            });
        services
            .AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<ITicketStore>((options, store) => options.SessionStore = store);
        services.AddAuthorization();

        return services;
    }
}
