namespace Backend.Features.Health.Presentation;

/// <summary>Resultado de uma verificação.</summary>
/// <param name="Name" example="auth-database">Nome da verificação.</param>
/// <param name="Status" example="Healthy"><c>Healthy</c>, <c>Degraded</c> ou <c>Unhealthy</c>.</param>
/// <param name="DurationMs" example="1.2">Tempo da verificação, em milissegundos.</param>
public sealed record HealthCheckResponse(string Name, string Status, double DurationMs);

/// <summary>Saúde da API.</summary>
/// <param name="Status" example="Healthy">O pior estado entre as verificações.</param>
/// <param name="TotalDurationMs" example="1.5">Tempo total, em milissegundos.</param>
/// <param name="Checks">Verificações executadas.</param>
public sealed record HealthResponse(string Status, double TotalDurationMs, IReadOnlyList<HealthCheckResponse> Checks);
