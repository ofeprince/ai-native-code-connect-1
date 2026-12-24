using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;

namespace Frontend.Shared.Identity;

public static class SessionTokens
{
    /// <summary>Name under which the backend token is kept in the session.</summary>
    public const string AccessToken = "access_token";
}

/// <summary>Sends the token of the current session, if there is one, with each call to the backend.</summary>
public sealed class AccessTokenHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (accessor.HttpContext is { User.Identity.IsAuthenticated: true } context
            && await context.GetTokenAsync(SessionTokens.AccessToken) is { } token)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
