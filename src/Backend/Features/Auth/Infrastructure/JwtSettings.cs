namespace Backend.Features.Auth.Infrastructure;

public sealed class JwtSettings
{
    public const string Section = "Auth:Jwt";

    /// <summary>HS256 needs a key at least as long as its 256-bit hash.</summary>
    public const int MinimumKeyBytes = 32;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int ExpirationMinutes { get; set; } = 60;

    /// <summary>Secret. Comes from user-secrets or environment variables, never from a committed file.</summary>
    public string SigningKey { get; set; } = string.Empty;
}
