using System.ComponentModel.DataAnnotations;
using Frontend.Features.Auth.Application;

namespace Frontend.Tests.Features.Auth.Application;

public class LoginInputTests
{
    private static List<ValidationResult> Validate(LoginInput input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Filled_fields_are_valid()
    {
        var input = new LoginInput { EmailOrUsername = "usuario123", Password = "secret" };

        Assert.Empty(Validate(input));
    }

    [Theory]
    [InlineData("", "secret", nameof(LoginInput.EmailOrUsername))]
    [InlineData("   ", "secret", nameof(LoginInput.EmailOrUsername))]
    [InlineData("usuario123", "", nameof(LoginInput.Password))]
    public void Missing_field_is_reported(string user, string password, string invalidMember)
    {
        var input = new LoginInput { EmailOrUsername = user, Password = password };

        var result = Assert.Single(Validate(input));
        Assert.Contains(invalidMember, result.MemberNames);
    }
}
