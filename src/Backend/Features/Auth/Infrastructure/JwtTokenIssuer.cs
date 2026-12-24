using System.Text;
using Backend.Features.Auth.Application;
using Backend.Features.Auth.Domain;
using Backend.Shared.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Features.Auth.Infrastructure;

public sealed class JwtTokenIssuer(IOptions<JwtSettings> options, TimeProvider timeProvider) : ITokenIssuer
{
    public const string Algorithm = SecurityAlgorithms.HmacSha256;

    public static SymmetricSecurityKey CreateKey(string signingKey) => new(Encoding.UTF8.GetBytes(signingKey));

    public AccessToken Issue(User user)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(settings.ExpirationMinutes);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            // Anyone holding the token can read it: only the display name goes in, never the email.
            Claims = new Dictionary<string, object>
            {
                [IdentityClaims.Id] = user.Id.ToString(),
                [IdentityClaims.Name] = user.Name,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            },
            SigningCredentials = new SigningCredentials(CreateKey(settings.SigningKey), Algorithm),
        });

        return new AccessToken(token, expiresAt);
    }
}
