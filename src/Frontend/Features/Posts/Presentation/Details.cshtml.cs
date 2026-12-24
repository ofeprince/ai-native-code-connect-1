using Frontend.Features.Posts.Application;
using Microsoft.AspNetCore.Mvc;

namespace Frontend.Features.Posts.Presentation;

public class DetailsModel(IPostsApiClient api) : PostsPageModel(api)
{
    public const string CommentedMessage = "Comentário publicado.";

    [BindProperty]
    public CommentInput Comment { get; set; } = new();

    [TempData]
    public string? FlashMessage { get; set; }

    /// <summary>Null when it could not be loaded.</summary>
    public PostItem? Post { get; private set; }

    public IReadOnlyList<CommentItem>? Comments { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var post = await Api.FindAsync(id, cancellationToken);
        if (post.Status == ApiStatus.NotFound)
        {
            return NotFound();
        }

        Post = post.Value;
        Comments = (await Api.CommentsAsync(id, cancellationToken)).Value;

        return Page();
    }

    public async Task<IActionResult> OnPostCommentAsync(Guid id, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return await SessionExpiredAsync($"/posts/{id}");
        }

        if (!ModelState.IsValid)
        {
            return await OnGetAsync(id, cancellationToken);
        }

        var status = await Api.CommentAsync(id, Comment.Body, cancellationToken);
        switch (status)
        {
            case ApiStatus.Success:
                FlashMessage = CommentedMessage;
                return LocalRedirect($"/posts/{id}#comentarios");
            case ApiStatus.Unauthorized:
                return await SessionExpiredAsync($"/posts/{id}");
            default:
                ModelState.AddModelError($"{nameof(Comment)}.{nameof(Comment.Body)}", ActionFailedMessage);
                return await OnGetAsync(id, cancellationToken);
        }
    }
}
