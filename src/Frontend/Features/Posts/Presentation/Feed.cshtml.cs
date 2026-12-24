using Frontend.Features.Posts.Application;
using Microsoft.AspNetCore.Mvc;

namespace Frontend.Features.Posts.Presentation;

public class FeedModel(IPostsApiClient api) : PostsPageModel(api)
{
    public FeedFilter Filter { get; private set; } = FeedFilter.From(null, null, null, 1);

    /// <summary>Null when the posts could not be loaded.</summary>
    public PostPage? Posts { get; private set; }

    /// <summary>The most used tags, plus the selected ones.</summary>
    public IReadOnlyList<string> Tags { get; private set; } = [];

    public string FeedUrl(FeedFilter filter) => $"/feed{filter.ToPageQuery()}";

    public async Task OnGetAsync(
        [FromQuery] string? search,
        [FromQuery] string[]? tags,
        [FromQuery] string? sort,
        [FromQuery] int pagina,
        CancellationToken cancellationToken)
    {
        Filter = FeedFilter.From(search, tags, sort, pagina);

        var posts = Api.SearchAsync(Filter, cancellationToken);
        var popularTags = Api.TagsAsync(cancellationToken);
        Posts = (await posts).Value;
        var known = (await popularTags).Value ?? [];
        Tags = [.. known, .. Filter.Tags.Where(tag => !known.Contains(tag, StringComparer.OrdinalIgnoreCase))];
    }
}
