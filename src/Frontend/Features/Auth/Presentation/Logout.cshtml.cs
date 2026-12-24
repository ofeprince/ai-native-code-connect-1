using Frontend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Auth.Presentation;

/// <summary>Logging out changes state, so only POST does it.</summary>
public class LogoutModel(IUserSession session) : PageModel
{
    public IActionResult OnGet() => LocalRedirect("/feed");

    public async Task<IActionResult> OnPostAsync()
    {
        await session.EndAsync();

        return LocalRedirect("/feed");
    }
}
