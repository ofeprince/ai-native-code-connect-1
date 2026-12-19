using System.ComponentModel.DataAnnotations;

namespace Frontend.Features.Auth.Application;

public sealed class LoginInput
{
    [Required(ErrorMessage = "Informe seu email ou usuário.")]
    [Display(Name = "Email ou usuário")]
    public string EmailOrUsername { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe sua senha.")]
    [DataType(DataType.Password)]
    [Display(Name = "Senha")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Lembrar-me")]
    public bool RememberMe { get; set; }
}
