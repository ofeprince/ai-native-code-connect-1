using System.Net.Mime;
using Backend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Features.Auth.Presentation;

/// <summary>Login: troca email e senha por um token JWT.</summary>
[ApiController]
[Route("api/sessions")]
[Tags("Sessões")]
public sealed class SessionsController(AuthenticateUser authenticateUser, TimeProvider timeProvider) : ControllerBase
{
    private const string ProblemJson = MediaTypeNames.Application.ProblemJson;

    /// <summary>Faz login e emite um token de acesso.</summary>
    /// <remarks>
    /// Endpoint público. Envie o token retornado em <c>Authorization: Bearer {token}</c>
    /// para acessar os endpoints protegidos.
    /// </remarks>
    /// <response code="200">Login realizado; o corpo contém o token.</response>
    /// <response code="400">Email ou senha não informados.</response>
    /// <response code="401">Email ou senha inválidos.</response>
    [HttpPost]
    [Consumes(MediaTypeNames.Application.Json)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, ProblemJson)]
    public async Task<ActionResult<SessionResponse>> Create(CreateSessionRequest request)
    {
        var token = await authenticateUser.ExecuteAsync(request.Email, request.Password);

        if (token is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Email ou senha inválidos.");
        }

        var expiresIn = (int)Math.Round((token.ExpiresAt - timeProvider.GetUtcNow()).TotalSeconds);

        return new SessionResponse("Login realizado com sucesso", token.Value, "Bearer", expiresIn);
    }
}
