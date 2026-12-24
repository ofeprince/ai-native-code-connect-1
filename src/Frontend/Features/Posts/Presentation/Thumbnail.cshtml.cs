using Frontend.Features.Posts.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Net.Http.Headers;

namespace Frontend.Features.Posts.Presentation;

/// <summary>Forwards post images, since browsers do not reach the backend.</summary>
public class ThumbnailModel(IPostsApiClient api) : PageModel
{
    public async Task<IActionResult> OnGetAsync(Guid id, int width, CancellationToken cancellationToken)
    {
        var file = await api.ThumbnailAsync(id, width, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        // The address carries the version of the image, so the copy never goes stale.
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";

        return new FileContentResult(file.Content, file.ContentType)
        {
            EntityTag = file.ETag is null ? null : new EntityTagHeaderValue(file.ETag),
        };
    }
}
