using System.Net.Mime;
using Backend.Features.Posts.Application;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Features.Posts.Presentation;

/// <summary>Tags usadas nos posts.</summary>
[ApiController]
[Route("api/tags")]
[Tags("Tags")]
public sealed class TagsController(ListTags listTags) : ControllerBase
{
    /// <summary>Lista as tags mais usadas.</summary>
    /// <remarks>Endpoint público, usado pelos filtros do feed.</remarks>
    /// <response code="200">Tags, da mais usada para a menos usada.</response>
    [HttpGet]
    [ProducesResponseType<string[]>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<string[]>> List(CancellationToken cancellationToken) =>
        (await listTags.ExecuteAsync(cancellationToken)).ToArray();
}
