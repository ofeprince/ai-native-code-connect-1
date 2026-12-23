using Backend.Features.Auth.Application;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Features.Auth.Presentation;

[ApiController]
[Route("api/users")]
public sealed class UsersController(RegisterUser registerUser, GetUser getUser) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(RegisterUserRequest request)
    {
        var user = await registerUser.ExecuteAsync(request.Name, request.Email, request.Password);

        return user is null
            ? Problem(statusCode: StatusCodes.Status409Conflict, title: "Email já cadastrado.")
            : CreatedAtAction(nameof(GetById), new { id = user.Id }, new UserResponse(user.Id, user.Name));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserResponse>> GetById(Guid id)
    {
        var user = await getUser.ExecuteAsync(id);

        return user is null ? NotFound() : new UserResponse(user.Id, user.Name);
    }
}
