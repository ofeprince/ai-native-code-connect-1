using Frontend.Features.Posts.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Frontend.Features.Posts.Presentation;

[Authorize]
// Above the 5 MB image limit, so a slightly larger file gets a message instead of a bare error.
[RequestSizeLimit(MaxRequestBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
public class NewModel(IPostsApiClient api) : PostsPageModel(api)
{
    private const long MaxRequestBytes = 3 * PublishInput.MaxImageBytes;

    public const string PublishedMessage = "Projeto publicado.";
    public const string RejectedMessage = "Não foi possível publicar. Confira os dados e use uma imagem JPEG, PNG ou WebP.";

    [BindProperty]
    public PublishInput Input { get; set; } = new();

    [TempData]
    public string? FlashMessage { get; set; }

    public string? StatusMessage { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await Api.PublishAsync(
            new NewPost(Input.Title, Input.Description, Input.TagList(), Input.Image), cancellationToken);
        switch (result.Status)
        {
            case ApiStatus.Success:
                FlashMessage = PublishedMessage;
                return LocalRedirect($"/posts/{result.Value}");
            case ApiStatus.Unauthorized:
                return await SessionExpiredAsync("/posts/new");
            default:
                StatusMessage = result.Status == ApiStatus.Invalid ? RejectedMessage : ActionFailedMessage;
                return Page();
        }
    }
}
