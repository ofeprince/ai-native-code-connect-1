using System.ComponentModel.DataAnnotations;
using Frontend.Features.Posts.Application;

namespace Frontend.Tests.Features.Posts.Application;

public class FeedFilterTests
{
    [Fact]
    public void Builds_escaped_queries_for_the_page_and_the_api()
    {
        var filter = FeedFilter.From(" C# & CSS ", ["React", " ", "Front-end"], "popular", 2);

        Assert.Equal("?search=C%23%20%26%20CSS&tags=React&tags=Front-end&sort=popular&pagina=2", filter.ToPageQuery());
        Assert.Equal("?search=C%23%20%26%20CSS&tags=React&tags=Front-end&sort=popular&page=2", filter.ToApiQuery());
    }

    [Fact]
    public void Ignores_empty_or_unknown_values()
    {
        var filter = FeedFilter.From("  ", null, "qualquer", -1);

        Assert.Equal("", filter.ToPageQuery());
        Assert.False(filter.IsFiltered);
    }

    [Theory]
    [InlineData("Ana Souza Lima", "AL")]
    [InlineData("julio", "J")]
    public void Initials_stand_for_the_avatar(string name, string initials) =>
        Assert.Equal(initials, PostFormat.Initials(name));

    [Fact]
    public void Publish_input_splits_tags_and_limits_them()
    {
        var input = new PublishInput { Title = "t", Description = "d", Tags = " React, css ,react,, " };

        Assert.Equal(["React", "css"], input.TagList());
        input.Tags = "a,b,c,d,e,f";
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(input, new ValidationContext(input), errors, true));
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(PublishInput.Tags)));
    }
}
