using System.Net.Mime;
using System.Security.Claims;
using Backend.Features.Auth.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Backend.Features.Auth.Presentation;

/// <summary>Cadastro e consulta de usuários.</summary>
[ApiController]
[Authorize]
[Route("api/users")]
[Tags("Usuários")]
public sealed class UsersController(RegisterUser registerUser, GetUser getUser) : ControllerBase
{
    private const string ProblemJson = MediaTypeNames.Application.ProblemJson;

    /// <summary>Cadastra um novo usuário.</summary>
    /// <remarks>Endpoint público. O cabeçalho <c>Location</c> da resposta aponta para o usuário criado.</remarks>
    /// <response code="201">Usuário criado.</response>
    /// <response code="400">Dados inválidos; o corpo indica os campos.</response>
    /// <response code="409">Email já cadastrado.</response>
    [HttpPost]
    [AllowAnonymous]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<ActionResult<UserResponse>> Create(RegisterUserRequest request)
    {
        var user = await registerUser.ExecuteAsync(request.Name, request.Email, request.Password);

        return user is null
            ? Problem(statusCode: StatusCodes.Status409Conflict, title: "Email já cadastrado.")
            : CreatedAtAction(nameof(GetById), new { id = user.Id }, new UserResponse(user.Id, user.Name));
    }

    /// <summary>Consulta os dados do próprio usuário.</summary>
    /// <remarks>Exige um token JWT, e o <c>id</c> precisa ser o do usuário autenticado.</remarks>
    /// <param name="id">Identificador do usuário autenticado.</param>
    /// <response code="200">Usuário encontrado.</response>
    /// <response code="403">O <c>id</c> pertence a outro usuário.</response>
    /// <response code="404">O usuário do token não existe mais.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<ActionResult<UserResponse>> GetById(Guid id)
    {
        // Checked before the lookup, so the answer does not reveal whether another id exists.
        if (User.FindFirstValue(JwtRegisteredClaimNames.Sub) != id.ToString())
        {
            return Forbid();
        }

        var user = await getUser.ExecuteAsync(id);

        return user is null ? NotFound() : new UserResponse(user.Id, user.Name);
    }
}
