using System.Buffers.Text;
using System.Security.Claims;
using System.Text.Json;
using Frontend.Features.Auth.Application;
using Frontend.Shared.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Frontend.Features.Auth.Infrastructure;

public sealed class CookieUserSession(IHttpContextAccessor accessor, TimeProvider timeProvider) : IUserSession
{
    public Task StartAsync(SessionToken token, bool persistent)
    {
        var identity = new ClaimsIdentity(
            ReadClaims(token.AccessToken), CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties
        {
            IsPersistent = persistent,
            // The session ends with the token: there is nothing it could do afterwards.
            ExpiresUtc = timeProvider.GetUtcNow() + token.ExpiresIn,
            AllowRefresh = false,
        };
        properties.StoreTokens([new AuthenticationToken { Name = SessionTokens.AccessToken, Value = token.AccessToken }]);

        return Context.SignInAsync(new ClaimsPrincipal(identity), properties);
    }

    public Task EndAsync() => Context.SignOutAsync();

    private HttpContext Context =>
        accessor.HttpContext ?? throw new InvalidOperationException("No request in progress.");

    // The token comes straight from the backend over HTTP, which is who validates it on every call.
    private static IEnumerable<Claim> ReadClaims(string token)
    {
        using var payload = JsonDocument.Parse(Base64Url.DecodeFromChars(token.Split('.')[1]));

        return
        [
            new Claim(ClaimTypes.NameIdentifier, payload.RootElement.GetProperty("sub").GetString()!),
            new Claim(ClaimTypes.Name, payload.RootElement.GetProperty("name").GetString()!),
        ];
    }
}
