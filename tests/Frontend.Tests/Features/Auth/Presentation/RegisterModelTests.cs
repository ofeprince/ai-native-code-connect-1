using Frontend.Features.Auth.Application;
using Frontend.Features.Auth.Presentation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Frontend.Tests.Features.Auth.Presentation;

public class RegisterModelTests
{
    [Fact]
    public async Task Successful_registration_redirects_to_login_with_a_message()
    {
        var model = new RegisterModel(new FakeAuthApiClient());

        var result = await model.OnPostAsync(CancellationToken.None);

        Assert.Equal("/login", Assert.IsType<LocalRedirectResult>(result).Url);
        Assert.Equal(RegisterModel.SuccessMessage, model.RegistrationMessage);
    }

    [Fact]
    public async Task Used_email_is_reported_on_the_email_field()
    {
        var model = new RegisterModel(new FakeAuthApiClient { RegisterResult = RegisterResult.EmailAlreadyRegistered });

        var result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        var error = Assert.Single(model.ModelState["Input.Email"]!.Errors);
        Assert.Equal("Este email já está cadastrado.", error.ErrorMessage);
    }

    [Fact]
    public async Task Unavailable_service_is_reported()
    {
        var model = new RegisterModel(new FakeAuthApiClient { RegisterResult = RegisterResult.Unavailable });

        var result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Serviço indisponível. Tente novamente mais tarde.", model.StatusMessage);
    }

    [Fact]
    public async Task Invalid_input_does_not_call_the_api()
    {
        var api = new FakeAuthApiClient();
        var model = new RegisterModel(api);
        model.ModelState.AddModelError("Input.Name", "Informe seu nome.");

        var result = await model.OnPostAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(0, api.Calls);
    }
}
