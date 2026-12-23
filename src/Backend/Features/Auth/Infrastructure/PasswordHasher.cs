using Backend.Features.Auth.Application;
using Microsoft.AspNetCore.Identity;

namespace Backend.Features.Auth.Infrastructure;

public sealed class PasswordHasher : IPasswordHasher
{
    // The default implementation does not use the user instance.
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object User = new();

    public string Hash(string password) => _hasher.HashPassword(User, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(User, passwordHash, password) != PasswordVerificationResult.Failed;
}
