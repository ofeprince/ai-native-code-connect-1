using System.ComponentModel.DataAnnotations;

namespace Backend.Features.Auth.Presentation;

public sealed class RegisterUserRequest
{
    [Required]
    public string Name { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; init; } = string.Empty;
}

public sealed class CreateSessionRequest
{
    [Required]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

public sealed record UserResponse(Guid Id, string Name);

public sealed record SessionResponse(string Message);
