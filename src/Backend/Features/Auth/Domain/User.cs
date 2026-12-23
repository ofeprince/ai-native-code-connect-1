namespace Backend.Features.Auth.Domain;

public sealed record User(Guid Id, string Name, string Email, string PasswordHash)
{
    public static User Create(string name, string email, string passwordHash) =>
        new(Guid.NewGuid(), name.Trim(), NormalizeEmail(email), passwordHash);

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
