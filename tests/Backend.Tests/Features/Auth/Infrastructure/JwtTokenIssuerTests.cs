using System.Text;
using Backend.Features.Auth.Domain;
using Backend.Features.Auth.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Backend.Tests.Features.Auth.Infrastructure;

public sealed class JwtTokenIssuerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly JwtTokenIssuer _issuer = new(
        Options.Create(new JwtSettings
        {
            Issuer = "emissor",
            Audience = "audiencia",
            ExpirationMinutes = 15,
            SigningKey = new string('k', 32),
        }),
        new FixedClock());

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void Token_identifies_the_user_by_id_and_name_only()
    {
        var user = User.Create("Ana Souza", "ana@example.com", "hash");

        var token = new JsonWebToken(_issuer.Issue(user).Value);

        Assert.Equal(user.Id.ToString(), token.Subject);
        Assert.Equal("emissor", token.Issuer);
        Assert.Equal("audiencia", Assert.Single(token.Audiences));
        Assert.Equal("HS256", token.Alg);
        Assert.NotEmpty(token.Id);
        var payload = Encoding.UTF8.GetString(Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(token.EncodedPayload));
        Assert.Equal("Ana Souza", token.GetClaim("name").Value);
        Assert.DoesNotContain("example.com", payload);
    }

    [Fact]
    public void Token_expires_after_the_configured_time()
    {
        var token = _issuer.Issue(User.Create("Ana", "ana@example.com", "hash"));

        Assert.Equal(Now.AddMinutes(15), token.ExpiresAt);
        Assert.Equal(Now.AddMinutes(15).UtcDateTime, new JsonWebToken(token.Value).ValidTo);
    }
}
