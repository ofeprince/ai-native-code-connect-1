using Frontend.Features.Auth.Application;
using Frontend.Features.Auth.Presentation;

namespace Frontend.Tests.Features.Auth.Presentation;

public class LoginModelTests
{
    [Theory]
    [InlineData(LoginResult.Success, "Login realizado com sucesso")]
    [InlineData(LoginResult.InvalidCredentials, "Email ou senha inválidos.")]
    [InlineData(LoginResult.Unavailable, "Serviço indisponível. Tente novamente mais tarde.")]
    public async Task Post_shows_the_outcome_of_the_authentication(LoginResult result, string message)
    {
        var model = new LoginModel(new FakeAuthApiClient { LoginResult = result });

        await model.OnPostAsync(CancellationToken.None);

        Assert.Equal(message, model.StatusMessage);
    }

    [Fact]
    public async Task Post_with_invalid_input_does_not_call_the_api()
    {
        var api = new FakeAuthApiClient();
        var model = new LoginModel(api);
        model.ModelState.AddModelError("Input.Password", "Informe sua senha.");

        await model.OnPostAsync(CancellationToken.None);

        Assert.Equal(0, api.Calls);
        Assert.Null(model.StatusMessage);
    }
}
