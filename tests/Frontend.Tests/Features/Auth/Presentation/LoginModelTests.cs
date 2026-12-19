using Frontend.Features.Auth.Presentation;

namespace Frontend.Tests.Features.Auth.Presentation;

public class LoginModelTests
{
    [Fact]
    public void Post_with_valid_input_warns_that_authentication_is_unavailable()
    {
        var model = new LoginModel();

        model.OnPost();

        Assert.Equal(LoginModel.AuthenticationUnavailableMessage, model.StatusMessage);
    }

    [Fact]
    public void Post_with_invalid_input_shows_no_status_message()
    {
        var model = new LoginModel();
        model.ModelState.AddModelError("Input.Password", "Informe sua senha.");

        model.OnPost();

        Assert.Null(model.StatusMessage);
    }
}
