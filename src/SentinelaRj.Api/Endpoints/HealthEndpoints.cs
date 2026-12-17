using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Application.RiskIntelligence.Queries;

namespace SentinelaRj.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/health", async (
            GetHealthStatusHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithTags("Saúde e Metadados")
        .WithName("GetHealth")
        .WithSummary("Verifica saúde da API e cobertura da base ISP-RJ")
        .WithDescription("Retorna status do serviço, total de registros carregados no SQLite, total de municípios (92) e janela temporal da base ISP-RJ.")
        .Produces<HealthStatusResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }
}
