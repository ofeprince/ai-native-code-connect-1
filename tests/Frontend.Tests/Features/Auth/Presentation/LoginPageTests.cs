using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Frontend.Tests.Features.Auth.Presentation;

public class LoginPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    public async Task Get_renders_the_login_form_inside_the_auth_layout(string url)
    {
        var client = factory.CreateClient();

        var html = await client.GetStringAsync(url);

        Assert.Contains("class=\"auth-card\"", html);
        Assert.Contains("/images/auth/login", html);
        Assert.Contains("name=\"Input.EmailOrUsername\"", html);
        Assert.Contains("name=\"Input.Password\"", html);
        Assert.Contains("name=\"Input.RememberMe\"", html);
        Assert.Contains("href=\"/register\"", html);
    }

    [Fact]
    public async Task Post_with_empty_fields_shows_validation_messages()
    {
        var client = factory.CreateClient();
        var page = await client.GetStringAsync("/login");
        var token = Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        var response = await client.PostAsync("/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
        }));
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Informe seu email ou usuário.", html);
        Assert.Contains("Informe sua senha.", html);
    }
}
