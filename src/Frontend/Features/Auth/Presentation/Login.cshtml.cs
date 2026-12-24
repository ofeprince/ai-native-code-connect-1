using Frontend.Features.Auth.Application;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Auth.Presentation;

public class LoginModel(IAuthApiClient api, IUserSession session) : PageModel
{
    public const string SuccessMessage = "Login realizado com sucesso";
    public const string InvalidCredentialsMessage = "Email ou senha inválidos.";

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    /// <summary>Set by the sign-up page before redirecting here.</summary>
    [TempData]
    public string? RegistrationMessage { get; set; }

    /// <summary>Shown by the page the user lands on after logging in.</summary>
    [TempData]
    public string? FlashMessage { get; set; }

    public string? StatusMessage { get; private set; }

    /// <summary>Failures are announced as alerts.</summary>
    public bool IsFailure { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var response = await api.LoginAsync(Input.EmailOrUsername, Input.Password, cancellationToken);
        if (response is { Result: LoginResult.Success, Token: { } token })
        {
            await session.StartAsync(token, Input.RememberMe);
            FlashMessage = SuccessMessage;

            // Only local addresses, so a crafted link cannot send the user elsewhere after logging in.
            return LocalRedirect(
                !string.IsNullOrEmpty(returnUrl) && RedirectHttpResult.IsLocalUrl(returnUrl) ? returnUrl : "/feed");
        }

        IsFailure = true;
        StatusMessage = response.Result == LoginResult.InvalidCredentials
            ? InvalidCredentialsMessage
            : AuthMessages.ServiceUnavailable;

        return Page();
    }
}
