using Backend.Features.Posts.Domain;
using Backend.Shared.Identity;

namespace Backend.Features.Posts.Application;

public sealed class PublishPost(IPostRepository posts, IThumbnailProcessor processor, TimeProvider timeProvider)
{
    /// <summary>Returns null when the image is not accepted; nothing is saved then.</summary>
    public async Task<PostSummary?> ExecuteAsync(
        UserIdentity author,
        string title,
        string description,
        IEnumerable<string> tags,
        byte[]? image,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Thumbnail>? thumbnails = image is null ? [] : processor.Process(image);
        if (thumbnails is null)
        {
            return null;
        }

        var post = Post.Create(title, description, tags, author.Id, author.Name, timeProvider.GetUtcNow());
        await posts.AddAsync(post, thumbnails, cancellationToken);

        return new PostSummary(post, 0, 0, false, thumbnails.Count == 0 ? null : thumbnails[^1].Hash);
    }
}
