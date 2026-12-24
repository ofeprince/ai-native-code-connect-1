using Frontend.Features.Auth.Application;
using Frontend.Features.Auth.Presentation;
using Microsoft.AspNetCore.Mvc;

namespace Frontend.Tests.Features.Auth.Presentation;

public class LoginModelTests
{
    private sealed class FakeSession : IUserSession
    {
        public (SessionToken Token, bool Persistent)? Started { get; private set; }

        public bool Ended { get; private set; }

        public Task StartAsync(SessionToken token, bool persistent)
        {
            Started = (token, persistent);
            return Task.CompletedTask;
        }

        public Task EndAsync()
        {
            Ended = true;
            return Task.CompletedTask;
        }
    }

    private readonly FakeSession _session = new();

    private LoginModel Model(LoginResult result = LoginResult.Success) =>
        new(new FakeAuthApiClient { LoginResult = result }, _session);

    [Theory]
    [InlineData(null, "/feed")]
    [InlineData("", "/feed")]
    [InlineData("/posts/new", "/posts/new")]
    [InlineData("https://example.com", "/feed")]
    [InlineData("//example.com", "/feed")]
    [InlineData("/\\example.com", "/feed")]
    public async Task Successful_login_starts_a_session_and_only_returns_to_local_pages(string? returnUrl, string expected)
    {
        var model = Model();
        model.Input.RememberMe = true;

        var result = await model.OnPostAsync(returnUrl, CancellationToken.None);

        Assert.Equal(expected, Assert.IsType<LocalRedirectResult>(result).Url);
        Assert.True(_session.Started?.Persistent);
        Assert.Equal(LoginModel.SuccessMessage, model.FlashMessage);
    }

    [Theory]
    [InlineData(LoginResult.InvalidCredentials, "Email ou senha inválidos.")]
    [InlineData(LoginResult.Unavailable, "Serviço indisponível. Tente novamente mais tarde.")]
    public async Task Failed_login_stays_on_the_page_without_a_session(LoginResult outcome, string message)
    {
        var model = Model(outcome);

        await model.OnPostAsync(null, CancellationToken.None);

        Assert.Equal(message, model.StatusMessage);
        Assert.True(model.IsFailure);
        Assert.Null(_session.Started);
    }

    [Fact]
    public async Task Post_with_invalid_input_does_not_call_the_api()
    {
        var api = new FakeAuthApiClient();
        var model = new LoginModel(api, _session);
        model.ModelState.AddModelError("Input.Password", "Informe sua senha.");

        await model.OnPostAsync(null, CancellationToken.None);

        Assert.Equal(0, api.Calls);
        Assert.Null(model.StatusMessage);
    }

    [Fact]
    public async Task Logout_ends_the_session_and_returns_to_the_feed()
    {
        var result = await new LogoutModel(_session).OnPostAsync();

        Assert.True(_session.Ended);
        Assert.Equal("/feed", Assert.IsType<LocalRedirectResult>(result).Url);
    }
}
