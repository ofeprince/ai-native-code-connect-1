using System.Net.Mime;
using Backend.Features.Posts.Application;
using Backend.Shared.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Backend.Features.Posts.Presentation;

/// <summary>Posts do feed. A leitura é pública; publicar exige login.</summary>
[ApiController]
[Route("api/posts")]
[Tags("Posts")]
public sealed class PostsController(
    SearchPosts searchPosts,
    GetPost getPost,
    PublishPost publishPost,
    GetThumbnail getThumbnail) : ControllerBase
{
    private const string ProblemJson = MediaTypeNames.Application.ProblemJson;
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const long MaxRequestBytes = MaxImageBytes + 64 * 1024;

    /// <summary>Lista, pesquisa e filtra os posts.</summary>
    /// <remarks>Endpoint público. Com um token, <c>likedByMe</c> indica o que o usuário curtiu.</remarks>
    /// <response code="200">Página de posts.</response>
    /// <response code="400">Filtros inválidos.</response>
    [HttpGet]
    [ProducesResponseType<PostPageResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<ActionResult<PostPageResponse>> List(
        [FromQuery] ListPostsRequest request,
        CancellationToken cancellationToken)
    {
        var page = await searchPosts.ExecuteAsync(
            new PostQuery(request.Search, request.Tags, request.Sort, request.Page, request.PageSize),
            UserIdentity.From(User)?.Id,
            cancellationToken);

        return new PostPageResponse(
            [.. page.Items.Select(PostResponse.From)], page.Total, request.Page, request.PageSize);
    }

    /// <summary>Consulta um post.</summary>
    /// <remarks>Endpoint público.</remarks>
    /// <param name="id">Identificador do post.</param>
    /// <param name="cancellationToken">Cancelamento.</param>
    /// <response code="200">Post encontrado.</response>
    /// <response code="404">Post não encontrado.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<PostResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<ActionResult<PostResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var post = await getPost.ExecuteAsync(id, UserIdentity.From(User)?.Id, cancellationToken);

        return post is null ? NotFound() : PostResponse.From(post);
    }

    /// <summary>Publica um post.</summary>
    /// <remarks>A imagem é cortada em 16:9 e convertida para WebP.</remarks>
    /// <response code="201">Post publicado.</response>
    /// <response code="400">Dados ou imagem inválidos.</response>
    /// <response code="413">Requisição grande demais.</response>
    [HttpPost]
    [Authorize]
    [Consumes(MediaTypeNames.Multipart.FormData)]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<PostResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge, ProblemJson)]
    public async Task<ActionResult<PostResponse>> Create(
        [FromForm] PublishPostRequest request,
        CancellationToken cancellationToken)
    {
        if (UserIdentity.From(User) is not { } author)
        {
            return Unauthorized();
        }

        byte[]? image = null;
        if (request.Image is { Length: > 0 } file)
        {
            if (file.Length > MaxImageBytes)
            {
                return InvalidImage("A imagem deve ter no máximo 5 MB.");
            }

            using var buffer = new MemoryStream((int)file.Length);
            await file.CopyToAsync(buffer, cancellationToken);
            image = buffer.ToArray();
        }

        var post = await publishPost.ExecuteAsync(
            author, request.Title, request.Description, request.Tags.OfType<string>(), image, cancellationToken);

        return post is null
            ? InvalidImage("Envie uma imagem JPEG, PNG ou WebP válida.")
            : CreatedAtAction(nameof(GetById), new { id = post.Post.Id }, PostResponse.From(post));
    }

    /// <summary>Retorna a imagem de um post, em WebP.</summary>
    /// <remarks>Endpoint público. A resposta pode ser guardada em cache: use a versão do post na URL.</remarks>
    /// <param name="id">Identificador do post.</param>
    /// <param name="width">Largura desejada: 480 ou 960.</param>
    /// <param name="cancellationToken">Cancelamento.</param>
    /// <response code="200">Imagem.</response>
    /// <response code="304">A cópia em cache continua válida.</response>
    /// <response code="404">O post não tem imagem.</response>
    [HttpGet("{id:guid}/thumbnail")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/webp")]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetThumbnail(
        Guid id,
        [FromQuery] int width,
        CancellationToken cancellationToken)
    {
        var thumbnail = await getThumbnail.ExecuteAsync(id, width, cancellationToken);
        if (thumbnail is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=31536000, immutable";

        return File(
            thumbnail.Content,
            "image/webp",
            lastModified: null,
            entityTag: new EntityTagHeaderValue($"\"{thumbnail.Hash}\""));
    }

    private ActionResult InvalidImage(string message)
    {
        ModelState.AddModelError(nameof(PublishPostRequest.Image), message);

        return ValidationProblem(ModelState);
    }
}
