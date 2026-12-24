using System.Net.Mime;
using Backend.Features.Posts.Application;
using Backend.Shared.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Features.Posts.Presentation;

/// <summary>Comentários de um post. A leitura é pública; comentar exige login.</summary>
[ApiController]
[Route("api/posts/{id:guid}/comments")]
[Tags("Comentários")]
public sealed class CommentsController(ListComments listComments, AddComment addComment) : ControllerBase
{
    private const string ProblemJson = MediaTypeNames.Application.ProblemJson;

    /// <summary>Lista os comentários, do mais antigo ao mais novo.</summary>
    /// <remarks>Endpoint público.</remarks>
    /// <response code="200">Comentários do post.</response>
    /// <response code="404">Post não encontrado.</response>
    [HttpGet]
    [ProducesResponseType<CommentResponse[]>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<ActionResult<CommentResponse[]>> List(Guid id, CancellationToken cancellationToken)
    {
        var comments = await listComments.ExecuteAsync(id, cancellationToken);

        return comments is null ? NotFound() : comments.Select(CommentResponse.From).ToArray();
    }

    /// <summary>Comenta um post.</summary>
    /// <remarks>O comentário leva o nome do usuário do token.</remarks>
    /// <response code="201">Comentário criado.</response>
    /// <response code="400">Comentário vazio ou longo demais.</response>
    /// <response code="404">Post não encontrado.</response>
    [HttpPost]
    [Authorize]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<CommentResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<ActionResult<CommentResponse>> Create(
        Guid id,
        CreateCommentRequest request,
        CancellationToken cancellationToken)
    {
        if (UserIdentity.From(User) is not { } author)
        {
            return Unauthorized();
        }

        var comment = await addComment.ExecuteAsync(id, author, request.Body, cancellationToken);

        return comment is null
            ? NotFound()
            : CreatedAtAction(nameof(List), new { id }, CommentResponse.From(comment));
    }
}
