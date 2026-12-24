using System.Net.Mime;
using Backend.Features.Posts.Application;
using Backend.Shared.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Features.Posts.Presentation;

/// <summary>Curtidas do usuário autenticado.</summary>
[ApiController]
[Authorize]
[Route("api/posts/{id:guid}/likes/me")]
[Tags("Curtidas")]
public sealed class LikesController(SetLike setLike) : ControllerBase
{
    private const string ProblemJson = MediaTypeNames.Application.ProblemJson;

    /// <summary>Curte um post.</summary>
    /// <remarks>Repetir a chamada não muda nada.</remarks>
    /// <response code="204">O post está curtido.</response>
    /// <response code="404">Post não encontrado.</response>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public Task<IActionResult> Put(Guid id, CancellationToken cancellationToken) =>
        SetAsync(id, true, cancellationToken);

    /// <summary>Desfaz a curtida.</summary>
    /// <remarks>Repetir a chamada não muda nada.</remarks>
    /// <response code="204">O post não está curtido.</response>
    /// <response code="404">Post não encontrado.</response>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        SetAsync(id, false, cancellationToken);

    private async Task<IActionResult> SetAsync(Guid id, bool liked, CancellationToken cancellationToken) =>
        UserIdentity.From(User) is not { } user ? Unauthorized()
        : await setLike.ExecuteAsync(id, user.Id, liked, cancellationToken) ? NoContent()
        : NotFound();
}
