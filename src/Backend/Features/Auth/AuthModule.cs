using System.Security.Cryptography;
using System.Text;
using Backend.Features.Auth.Application;
using Backend.Features.Auth.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Features.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthFeature(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddHealthChecks().AddCheck<AuthDatabaseHealthCheck>("auth-database");
        services.AddJwtAuthentication();

        return services
            .AddSingleton(provider => new AuthDatabase(
                provider.GetRequiredService<IConfiguration>()["Auth:DatabaseName"] ?? "auth"))
            .AddSingleton<IUserRepository, SqliteUserRepository>()
            .AddSingleton<IPasswordHasher, PasswordHasher>()
            .AddSingleton<ITokenIssuer, JwtTokenIssuer>()
            .AddScoped<RegisterUser>()
            .AddScoped<AuthenticateUser>()
            .AddScoped<GetUser>();
    }

    private static void AddJwtAuthentication(this IServiceCollection services)
    {
        // Used only in Development when no key is configured. Tokens stop being valid on restart,
        // just like the users they belong to, since the database is in memory.
        var developmentKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(JwtSettings.MinimumKeyBytes));

        services
            .AddOptions<JwtSettings>()
            .BindConfiguration(JwtSettings.Section)
            .PostConfigure<IHostEnvironment>((settings, environment) =>
            {
                if (environment.IsDevelopment() && string.IsNullOrEmpty(settings.SigningKey))
                {
                    settings.SigningKey = developmentKey;
                }
            })
            .Validate(
                settings => Encoding.UTF8.GetByteCount(settings.SigningKey) >= JwtSettings.MinimumKeyBytes,
                $"Configure 'Auth:Jwt:SigningKey' with at least {JwtSettings.MinimumKeyBytes} bytes " +
                "(environment variable 'Auth__Jwt__SigningKey' or user-secrets).")
            .Validate(
                settings => settings is { Issuer.Length: > 0, Audience.Length: > 0, ExpirationMinutes: > 0 },
                "Configure 'Auth:Jwt' with Issuer, Audience and a positive ExpirationMinutes.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddAuthorization();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((bearer, options) =>
            {
                var settings = options.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = settings.Issuer,
                    ValidAudience = settings.Audience,
                    IssuerSigningKey = JwtTokenIssuer.CreateKey(settings.SigningKey),
                    ValidAlgorithms = [JwtTokenIssuer.Algorithm],
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });
    }
}
