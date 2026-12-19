using Frontend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Auth.Presentation;

public class LoginModel : PageModel
{
    public const string AuthenticationUnavailableMessage = "A autenticação ainda não está disponível.";

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    public string? StatusMessage { get; private set; }

    public void OnGet()
    {
    }

    public void OnPost()
    {
        if (ModelState.IsValid)
        {
            // There is no authentication endpoint in the backend yet.
            StatusMessage = AuthenticationUnavailableMessage;
        }
    }
}
