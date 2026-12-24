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

    [Fact]
    public async Task Get_marks_required_fields_and_explains_the_password_rule()
    {
        var html = WebUtility.HtmlDecode(await CreateClient().GetStringAsync("/register"));

        HtmlAssert.Required(HtmlAssert.TagById(html, "Input_Name"));
        HtmlAssert.Required(HtmlAssert.TagById(html, "Input_Email"));
        var password = HtmlAssert.TagById(html, "Input_Password");
        HtmlAssert.Required(password);
        Assert.Contains("aria-describedby=\"password-hint\"", password);
        HtmlAssert.TagById(html, "password-hint");
        Assert.Contains("Mínimo de 8 caracteres.", html);
        Assert.Contains("Nome, email e senha são obrigatórios.", html);
        HtmlAssert.NotRequired(HtmlAssert.TagById(html, "Input_RememberMe"));
    }

    [Fact]
    public async Task Invalid_password_keeps_the_hint_and_adds_the_error()
    {
        var html = await PostAsync(CreateClient(), new()
        {
            ["Input.Name"] = "Ana",
            ["Input.Email"] = "ana@example.com",
            ["Input.Password"] = "123",
        });

        var password = HtmlAssert.TagById(html, "Input_Password");
        Assert.Contains("aria-describedby=\"password-hint Input_Password-error\"", password);
        Assert.Contains("aria-invalid=\"true\"", password);
        Assert.Contains("autofocus", password);
        Assert.DoesNotContain("aria-invalid", HtmlAssert.TagById(html, "Input_Name"));
    }
}
