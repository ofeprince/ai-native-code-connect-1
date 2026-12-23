using Backend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Features.Auth.Presentation;

[ApiController]
[Route("api/sessions")]
public sealed class SessionsController(AuthenticateUser authenticateUser) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SessionResponse>> Create(CreateSessionRequest request) =>
        await authenticateUser.ExecuteAsync(request.Email, request.Password)
            ? new SessionResponse("Login realizado com sucesso")
            : Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Email ou senha inválidos.");
}
