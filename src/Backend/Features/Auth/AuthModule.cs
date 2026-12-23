using Backend.Features.Auth.Application;
using Backend.Features.Auth.Infrastructure;

namespace Backend.Features.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthFeature(this IServiceCollection services) =>
        services
            .AddSingleton(provider => new AuthDatabase(
                provider.GetRequiredService<IConfiguration>()["Auth:DatabaseName"] ?? "auth"))
            .AddSingleton<IUserRepository, SqliteUserRepository>()
            .AddSingleton<IPasswordHasher, PasswordHasher>()
            .AddScoped<RegisterUser>()
            .AddScoped<AuthenticateUser>()
            .AddScoped<GetUser>();
}
