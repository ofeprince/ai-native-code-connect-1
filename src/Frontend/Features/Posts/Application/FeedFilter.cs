namespace Frontend.Features.Posts.Application;

/// <summary>What the visitor asked the feed to show. It lives in the address, and the backend applies it.</summary>
public sealed record FeedFilter(string? Search, IReadOnlyList<string> Tags, bool Popular, int Page)
{
    public static FeedFilter From(string? search, IEnumerable<string?>? tags, string? sort, int page) =>
        new(
            string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            [.. (tags ?? []).OfType<string>().Select(tag => tag.Trim()).Where(tag => tag.Length > 0).Distinct()],
            sort == "popular",
            Math.Max(1, page));

    public bool IsFiltered => Search is not null || Tags.Count > 0;

    public bool HasTag(string tag) => Tags.Contains(tag, StringComparer.OrdinalIgnoreCase);

    public string ToPageQuery() => ToQuery("pagina");

    public string ToApiQuery() => ToQuery("page");

    // The frontend cannot use "page" in its addresses: Razor Pages reserves that name.
    private string ToQuery(string pageName)
    {
        var parts = new List<string>();
        if (Search is not null)
        {
            parts.Add($"search={Uri.EscapeDataString(Search)}");
        }

        parts.AddRange(Tags.Select(tag => $"tags={Uri.EscapeDataString(tag)}"));
        if (Popular)
        {
            parts.Add("sort=popular");
        }

        if (Page > 1)
        {
            parts.Add($"{pageName}={Page}");
        }

        return parts.Count == 0 ? string.Empty : $"?{string.Join('&', parts)}";
    }
}
