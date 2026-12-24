using System.Net;
using System.Text.Json;
using Backend.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests.Features.Health;

public class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory = factory
        .WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Auth", TestDatabase.Create())
        .UseSetting("ConnectionStrings:Posts", TestDatabase.Create()));

    [Fact]
    public async Task Healthy_api_returns_200_with_each_check()
    {
        var response = await _factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", body.RootElement.GetProperty("status").GetString());
        var checks = body.RootElement.GetProperty("checks").EnumerateArray().ToList();
        Assert.Equal(["auth-database", "posts-database"], checks.Select(check => check.GetProperty("name").GetString()).Order());
        Assert.All(checks, check => Assert.Equal("Healthy", check.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Failing_check_returns_503_without_leaking_the_error()
    {
        var client = _factory
            .WithWebHostBuilder(host => host.ConfigureTestServices(services => services
                .AddHealthChecks()
                .AddCheck("broken", () => throw new InvalidOperationException("detalhe-interno"))))
            .CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"Unhealthy\"", body);
        Assert.Contains("\"name\":\"broken\"", body);
        Assert.DoesNotContain("detalhe-interno", body);
    }
}
