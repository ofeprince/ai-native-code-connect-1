using Frontend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Auth.Presentation;

public class LoginModel(IAuthApiClient api) : PageModel
{
    public const string SuccessMessage = "Login realizado com sucesso";
    public const string InvalidCredentialsMessage = "Email ou senha inválidos.";

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    /// <summary>Set by the sign-up page before redirecting here.</summary>
    [TempData]
    public string? RegistrationMessage { get; set; }

    public string? StatusMessage { get; private set; }

    /// <summary>Failures are announced as alerts; success is not.</summary>
    public bool IsFailure { get; private set; }

    public void OnGet()
    {
    }

    public async Task OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return;
        }

        var result = await api.LoginAsync(Input.EmailOrUsername, Input.Password, cancellationToken);
        IsFailure = result != LoginResult.Success;
        StatusMessage = result switch
        {
            LoginResult.Success => SuccessMessage,
            LoginResult.InvalidCredentials => InvalidCredentialsMessage,
            _ => AuthMessages.ServiceUnavailable,
        };
    }
}
