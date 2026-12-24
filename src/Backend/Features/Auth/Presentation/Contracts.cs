using System.ComponentModel.DataAnnotations;

namespace Backend.Features.Auth.Presentation;

/// <summary>Dados para criar uma conta.</summary>
public sealed class RegisterUserRequest
{
    /// <summary>Nome do usuário. Espaços no início e no fim são removidos.</summary>
    /// <example>Maria Exemplo</example>
    [Required]
    public string Name { get; init; } = string.Empty;

    /// <summary>Email, único no sistema. É salvo em minúsculas.</summary>
    /// <example>maria@example.com</example>
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    /// <summary>Senha com pelo menos 8 caracteres.</summary>
    /// <example>uma-senha-de-exemplo</example>
    [Required]
    [MinLength(8)]
    public string Password { get; init; } = string.Empty;
}

/// <summary>Credenciais de login.</summary>
public sealed class CreateSessionRequest
{
    /// <summary>Email usado no cadastro.</summary>
    /// <example>maria@example.com</example>
    [Required]
    public string Email { get; init; } = string.Empty;

    /// <summary>Senha da conta.</summary>
    /// <example>uma-senha-de-exemplo</example>
    [Required]
    public string Password { get; init; } = string.Empty;
}

/// <summary>Dados públicos de um usuário.</summary>
/// <param name="Id" example="3fa85f64-5717-4562-b3fc-2c963f66afa6">Identificador do usuário.</param>
/// <param name="Name" example="Maria Exemplo">Nome do usuário.</param>
public sealed record UserResponse(Guid Id, string Name);

/// <summary>Sessão criada.</summary>
/// <param name="Message" example="Login realizado com sucesso">Mensagem para o usuário.</param>
/// <param name="AccessToken" example="eyJhbGciOiJIUzI1NiIs...">Token JWT a enviar no cabeçalho Authorization.</param>
/// <param name="TokenType" example="Bearer">Esquema de autenticação do token.</param>
/// <param name="ExpiresIn" example="3600">Validade do token, em segundos.</param>
public sealed record SessionResponse(string Message, string AccessToken, string TokenType, int ExpiresIn);
