using System.Net;
using System.Text.RegularExpressions;
using Frontend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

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

    private async Task<string> PostAsync(Dictionary<string, string> fields, LoginResult result = LoginResult.Success)
    {
        var client = factory
            .WithWebHostBuilder(host => host.ConfigureTestServices(services =>
                services.AddSingleton<IAuthApiClient>(new FakeAuthApiClient { LoginResult = result })))
            .CreateClient();
        var page = await client.GetStringAsync("/login");
        fields["__RequestVerificationToken"] =
            Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

        var response = await client.PostAsync("/login", new FormUrlEncodedContent(fields));

        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    private static Dictionary<string, string> Credentials() => new()
    {
        ["Input.EmailOrUsername"] = "ana",
        ["Input.Password"] = "12345678",
    };

    [Fact]
    public async Task Get_marks_text_fields_as_required_without_errors()
    {
        var html = WebUtility.HtmlDecode(await factory.CreateClient().GetStringAsync("/login"));

        HtmlAssert.Required(HtmlAssert.TagById(html, "Input_EmailOrUsername"));
        HtmlAssert.Required(HtmlAssert.TagById(html, "Input_Password"));
        HtmlAssert.NotRequired(HtmlAssert.TagById(html, "Input_RememberMe"));
        Assert.Contains("Email ou usuário e senha são obrigatórios.", html);
        Assert.DoesNotContain("aria-invalid", html);
        Assert.DoesNotContain("autofocus", html);
    }

    [Fact]
    public async Task Invalid_fields_are_tied_to_their_messages_and_the_first_gets_focus()
    {
        // A browser sends every field, even when left empty.
        var html = await PostAsync(new()
        {
            ["Input.EmailOrUsername"] = "",
            ["Input.Password"] = "",
        });
        Assert.Matches("<span[^>]*id=\"Input_Password-error\"[^>]*>Informe sua senha\\.</span>", html);

        var user = HtmlAssert.TagById(html, "Input_EmailOrUsername");
        Assert.Contains("aria-invalid=\"true\"", user);
        Assert.Contains("aria-describedby=\"Input_EmailOrUsername-error\"", user);
        Assert.Contains("autofocus", user);
        var password = HtmlAssert.TagById(html, "Input_Password");
        Assert.Contains("aria-describedby=\"Input_Password-error\"", password);
        Assert.DoesNotContain("autofocus", password);
        HtmlAssert.TagById(html, "Input_EmailOrUsername-error");
        HtmlAssert.TagById(html, "Input_Password-error");
    }

    [Theory]
    [InlineData(LoginResult.InvalidCredentials)]
    [InlineData(LoginResult.Unavailable)]
    public async Task Failures_are_announced_as_alerts(LoginResult result)
    {
        var html = await PostAsync(Credentials(), result);

        Assert.Contains("class=\"auth-status auth-status--error\" role=\"alert\"", html);
    }

    [Fact]
    public async Task Success_is_announced_politely()
    {
        var html = await PostAsync(Credentials());

        Assert.Contains("class=\"auth-status\" role=\"status\"", html);
        Assert.DoesNotContain("role=\"alert\"", html);
    }

    [Fact]
    public async Task Unavailable_features_are_not_links_and_say_so()
    {
        var html = await factory.CreateClient().GetStringAsync("/login");

        Assert.DoesNotContain("href=\"#\"", html);
        Assert.Equal(3, Regex.Matches(html, "\\(em breve\\)").Count);
        HtmlAssert.TagById(html, "social-title");
        Assert.Contains("<ul aria-labelledby=\"social-title\">", html);
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/register")]
    public async Task Pages_have_a_description_and_a_favicon_and_use_only_local_assets(string url)
    {
        var client = factory.CreateClient();

        var html = await client.GetStringAsync(url);

        Assert.Matches("<meta name=\"description\" content=\"[^\"]{20,}\"", html);
        var favicon = Regex.Match(html, "<link rel=\"icon\" href=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(favicon);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(favicon)).StatusCode);
        Assert.DoesNotContain("fonts.googleapis.com", html);
        Assert.DoesNotContain("fonts.gstatic.com", html);
    }

    [Theory]
    [InlineData("/login", "login", 636)]
    [InlineData("/register", "register", 683)]
    public async Task Illustration_is_optimized_prioritized_and_sized(string url, string name, int height)
    {
        var client = factory.CreateClient();

        var html = await client.GetStringAsync(url);

        var image = Regex.Match(html, "<img class=\"auth-image\"[^>]*>").Value;
        Assert.Contains($"src=\"/images/auth/{name}.webp\"", image);
        Assert.Contains($"width=\"407\" height=\"{height}\"", image);
        Assert.Contains("fetchpriority=\"high\"", image);
        var response = await client.GetAsync($"/images/auth/{name}.webp");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
