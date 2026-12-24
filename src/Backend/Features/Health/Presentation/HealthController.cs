using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Backend.Features.Health.Presentation;

/// <summary>Monitoramento da disponibilidade da API.</summary>
[ApiController]
[Route("api/health")]
[Tags("Saúde")]
public sealed class HealthController(HealthCheckService healthChecks) : ControllerBase
{
    /// <summary>Retorna a saúde da API e de suas dependências.</summary>
    /// <remarks>Endpoint público, para monitoramento. Não expõe detalhes de erros.</remarks>
    /// <response code="200">A API está disponível (<c>Healthy</c> ou <c>Degraded</c>).</response>
    /// <response code="503">Alguma dependência está indisponível (<c>Unhealthy</c>).</response>
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status503ServiceUnavailable, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var report = await healthChecks.CheckHealthAsync(cancellationToken);
        var response = new HealthResponse(
            report.Status.ToString(),
            report.TotalDuration.TotalMilliseconds,
            [.. report.Entries.Select(entry => new HealthCheckResponse(
                entry.Key,
                entry.Value.Status.ToString(),
                entry.Value.Duration.TotalMilliseconds))]);

        return report.Status == HealthStatus.Unhealthy
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, response)
            : response;
    }
}
