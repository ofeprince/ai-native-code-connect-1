using Backend.Features.Posts.Domain;

namespace Backend.Tests.Features.Posts.Domain;

public class PostTests
{
    [Fact]
    public void Create_trims_texts_and_removes_blank_and_repeated_tags()
    {
        var post = Post.Create(
            " Título ", " Descrição ", [" React ", "react", "", "CSS"], Guid.NewGuid(), "Ana", DateTimeOffset.UtcNow);

        Assert.Equal("Título", post.Title);
        Assert.Equal("Descrição", post.Description);
        Assert.Equal(["React", "CSS"], post.Tags);
    }
}
