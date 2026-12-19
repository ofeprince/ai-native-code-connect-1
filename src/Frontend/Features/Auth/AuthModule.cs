using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthFeature(this IServiceCollection services) =>
        services.Configure<RazorPagesOptions>(options =>
            options.Conventions.AddPageRoute("/Auth/Presentation/Login", ""));
}
