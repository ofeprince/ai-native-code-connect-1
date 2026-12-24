using Backend.Features.Posts.Domain;
using Backend.Shared.Identity;

namespace Backend.Features.Posts.Application;

public sealed class AddComment(IPostRepository posts, TimeProvider timeProvider)
{
    /// <summary>Returns null when the post does not exist.</summary>
    public async Task<Comment?> ExecuteAsync(
        Guid postId,
        UserIdentity author,
        string body,
        CancellationToken cancellationToken)
    {
        var comment = Comment.Create(postId, author.Id, author.Name, body, timeProvider.GetUtcNow());

        return await posts.TryAddCommentAsync(comment, cancellationToken) ? comment : null;
    }
}
