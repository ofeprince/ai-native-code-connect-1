using Frontend.Features.Posts.Application;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Posts.Presentation;

/// <summary>What the pages that interact with posts have in common.</summary>
public abstract class PostsPageModel(IPostsApiClient api) : PageModel
{
    public const string ActionFailedMessage = "Não foi possível concluir a ação. Tente novamente.";

    protected IPostsApiClient Api => api;

    [TempData]
    public string? FlashError { get; set; }

    public async Task<IActionResult> OnPostLikeAsync(
        Guid id,
        bool liked,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        var target = !string.IsNullOrEmpty(returnUrl) && RedirectHttpResult.IsLocalUrl(returnUrl) ? returnUrl : "/feed";
        if (User.Identity?.IsAuthenticated != true)
        {
            return ToLogin(target);
        }

        var status = await api.SetLikeAsync(id, liked, cancellationToken);
        if (status == ApiStatus.Unauthorized)
        {
            return await SessionExpiredAsync(target);
        }

        if (status != ApiStatus.Success)
        {
            FlashError = ActionFailedMessage;
        }

        return LocalRedirect($"{target}#post-{id}");
    }

    /// <summary>The backend no longer accepts the token: the session is useless.</summary>
    protected async Task<IActionResult> SessionExpiredAsync(string returnUrl)
    {
        await HttpContext.SignOutAsync();

        return ToLogin(returnUrl);
    }

    private LocalRedirectResult ToLogin(string returnUrl) =>
        LocalRedirect($"/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
}

/// <summary>A post as shown by <c>_PostCard</c>.</summary>
public sealed record PostCard(PostItem Post, string ReturnUrl, bool Priority = false, bool IsDetails = false);
