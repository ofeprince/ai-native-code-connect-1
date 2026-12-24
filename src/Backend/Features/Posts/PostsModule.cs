using Backend.Features.Posts.Application;
using Backend.Features.Posts.Infrastructure;
using Backend.Shared.Postgres;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Backend.Features.Posts;

public static class PostsModule
{
    public static IServiceCollection AddPostsFeature(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddDomainDatabase("Posts", connectionString => new PostsDatabase(connectionString));

        // Hosted services start in registration order: the seeder needs the tables.
        return services
            .AddHostedService<PostsSeeder>()
            .AddSingleton<IPostRepository, PostgresPostRepository>()
            .AddSingleton<IThumbnailProcessor, SkiaThumbnailProcessor>()
            .AddScoped<SearchPosts>()
            .AddScoped<GetPost>()
            .AddScoped<PublishPost>()
            .AddScoped<GetThumbnail>()
            .AddScoped<SetLike>()
            .AddScoped<AddComment>()
            .AddScoped<ListComments>()
            .AddScoped<ListTags>();
    }
}
