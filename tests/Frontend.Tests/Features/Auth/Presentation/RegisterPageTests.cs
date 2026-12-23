using System.Net;
using System.Text.RegularExpressions;
using Frontend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Frontend.Tests.Features.Auth.Presentation;

public class RegisterPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient CreateClient() => factory
        .WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.AddSingleton<IAuthApiClient>(new FakeAuthApiClient())))
        .CreateClient();

    private static async Task<string> PostAsync(HttpClient client, Dictionary<string, string> fields)
    {
        var page = await client.GetStringAsync("/register");
        fields["__RequestVerificationToken"] =
            Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        var response = await client.PostAsync("/register", new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_renders_the_register_form_inside_the_auth_layout()
    {
        var html = await CreateClient().GetStringAsync("/register");

        Assert.Contains("class=\"auth-card auth-card--register\"", html);
        Assert.Contains("/images/auth/register", html);
        Assert.Contains("name=\"Input.Name\"", html);
        Assert.Contains("name=\"Input.Email\"", html);
        Assert.Contains("name=\"Input.Password\"", html);
        Assert.Contains("name=\"Input.RememberMe\"", html);
        Assert.Contains("href=\"/login\"", html);
    }

    [Fact]
    public async Task Post_with_empty_fields_shows_validation_messages()
    {
        var html = await PostAsync(CreateClient(), []);

        Assert.Contains("Informe seu nome.", html);
        Assert.Contains("Informe seu email.", html);
        Assert.Contains("Informe sua senha.", html);
    }

    [Fact]
    public async Task Successful_registration_lands_on_login_with_the_message_once()
    {
        var client = CreateClient();

        var html = await PostAsync(client, new()
        {
            ["Input.Name"] = "Ana",
            ["Input.Email"] = "ana@example.com",
            ["Input.Password"] = "12345678",
        });

        Assert.Contains("Cadastro realizado com sucesso. Faça seu login.", html);
        var reloaded = WebUtility.HtmlDecode(await client.GetStringAsync("/login"));
        Assert.DoesNotContain("Cadastro realizado com sucesso", reloaded);
    }
}
