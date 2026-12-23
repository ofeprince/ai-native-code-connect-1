using System.ComponentModel.DataAnnotations;
using Frontend.Features.Auth.Application;

namespace Frontend.Tests.Features.Auth.Application;

public class RegisterInputTests
{
    private static List<ValidationResult> Validate(string name, string email, string password)
    {
        var input = new RegisterInput { Name = name, Email = email, Password = password };
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Filled_fields_are_valid()
    {
        Assert.Empty(Validate("Ana Souza", "ana@example.com", "12345678"));
    }

    [Theory]
    [InlineData("", "ana@example.com", "12345678", nameof(RegisterInput.Name))]
    [InlineData("Ana", "", "12345678", nameof(RegisterInput.Email))]
    [InlineData("Ana", "nao-e-email", "12345678", nameof(RegisterInput.Email))]
    [InlineData("Ana", "ana@example.com", "", nameof(RegisterInput.Password))]
    [InlineData("Ana", "ana@example.com", "1234567", nameof(RegisterInput.Password))]
    public void Invalid_field_is_reported(string name, string email, string password, string invalidMember)
    {
        var result = Assert.Single(Validate(name, email, password));

        Assert.Contains(invalidMember, result.MemberNames);
    }
}
