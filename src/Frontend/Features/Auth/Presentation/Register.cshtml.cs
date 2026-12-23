using Frontend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Features.Auth.Presentation;

public class RegisterModel(IAuthApiClient api) : PageModel
{
    public const string SuccessMessage = "Cadastro realizado com sucesso. Faça seu login.";
    public const string EmailInUseMessage = "Este email já está cadastrado.";

    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    /// <summary>Shown by the login page after the redirect.</summary>
    [TempData]
    public string? RegistrationMessage { get; set; }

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

        switch (await api.RegisterAsync(Input.Name, Input.Email, Input.Password, cancellationToken))
        {
            case RegisterResult.Success:
                RegistrationMessage = SuccessMessage;
                return LocalRedirect("/login");
            case RegisterResult.EmailAlreadyRegistered:
                ModelState.AddModelError($"{nameof(Input)}.{nameof(Input.Email)}", EmailInUseMessage);
                return Page();
            default:
                StatusMessage = AuthMessages.ServiceUnavailable;
                return Page();
        }
    }
}
