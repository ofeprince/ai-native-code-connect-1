using System.Security.Cryptography;
using Backend.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Backend.Tests.Features.Auth.Infrastructure;

public sealed class JwtSettingsTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();

    public void Dispose() => _factory.Dispose();

    private WebApplicationFactory<Program> Production(string signingKey) =>
        _factory.WithWebHostBuilder(host => host
            .UseEnvironment("Production")
            .UseSetting("ConnectionStrings:Auth", TestDatabase.Create())
            .UseSetting("ConnectionStrings:Posts", TestDatabase.Create())
            .UseSetting("Auth:Jwt:SigningKey", signingKey));

    [Theory]
    [InlineData("")]
    [InlineData("curta-demais")]
    public void Api_does_not_start_outside_development_without_a_strong_key(string signingKey)
    {
        using var factory = Production(signingKey);

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("Auth:Jwt:SigningKey", exception.Message);
    }

    [Fact]
    public void Api_starts_in_production_with_a_strong_key()
    {
        using var factory = Production(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

        Assert.NotNull(factory.CreateClient());
    }
}
