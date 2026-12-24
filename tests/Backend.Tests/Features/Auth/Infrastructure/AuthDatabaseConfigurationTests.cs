using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backend.Tests.Features.Auth.Infrastructure;

public sealed class AuthDatabaseConfigurationTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public void Api_does_not_start_without_a_connection_string()
    {
        using var factory = _factory.WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Posts", "Host=localhost")
            .UseSetting("ConnectionStrings:Auth", ""));

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("ConnectionStrings:Auth", exception.Message);
    }
}
