using System.Text.RegularExpressions;

namespace Frontend.Tests.Features.Auth.Presentation;

internal static class HtmlAssert
{
    /// <summary>Returns the opening tag of the only element with the given id.</summary>
    public static string TagById(string html, string id) =>
        Assert.Single(Regex.Matches(html, $"<[a-z]+\\b[^>]*\\sid=\"{Regex.Escape(id)}\"[^>]*>")).Value;

    public static void Required(string tag) => Assert.Matches("\\srequired(=|\\s|/|>)", tag);

    public static void NotRequired(string tag) => Assert.DoesNotMatch("\\srequired(=|\\s|/|>)", tag);
}
