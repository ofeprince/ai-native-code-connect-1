using Frontend.Features.Posts.Application;
using Frontend.Features.Posts.Infrastructure;
using Frontend.Shared.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Posts;

public static class PostsModule
{
    public static IServiceCollection AddPostsFeature(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<AccessTokenHandler>();
        services.AddHttpClient<IPostsApiClient, PostsApiClient>((provider, client) =>
            {
                var baseUrl = provider.GetRequiredService<IConfiguration>()["Backend:BaseUrl"]
                    ?? throw new InvalidOperationException("Missing configuration 'Backend:BaseUrl'.");
                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(15);
            })
            .AddHttpMessageHandler<AccessTokenHandler>();

        return services.Configure<RazorPagesOptions>(options =>
            options.Conventions.AddPageRoute("/Posts/Presentation/Feed", ""));
    }
}
