using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Application.RiskIntelligence.Queries;

namespace SentinelaRj.Api.Endpoints;

public static class RiskEndpoints
{
    public static IEndpointRouteBuilder MapRiskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1")
            .WithTags("Inteligência de Risco (ISP-RJ)");

        group.MapGet("/risco/municipio", async (
            string? municipio,
            string? perfil,
            int? meses,
            EvaluateMunicipalityRiskHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(municipio, perfil, meses, cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("EvaluateMunicipalityRisk")
        .WithSummary("Avalia o risco operacional de um município do RJ por perfil")
        .WithDescription("Calcula score explicável (0–100) combinando percentil estadual (60%), tendência recente (25%) e anomalia Z-score (15%). Perfis: entregador_moto, motorista_app, carga_comercio, cidadao_pedestre. Janela válida: 3 a 24 meses (padrão 6).")
        .Produces<MunicipalityRiskResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("/risco/corredor", async (
            EvaluateCorridorRequest? request,
            EvaluateCorridorRiskHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(request, cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("EvaluateCorridorRisk")
        .WithSummary("Avalia o risco consolidado de um corredor com 1 a 8 municípios")
        .WithDescription("Avalia cada município do trajeto conforme o perfil operacional, identifica o trecho mais crítico e consolida o score do corredor (60% máximo + 40% média).")
        .Produces<CorridorRiskResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/indicadores/tendencia", async (
            string? municipio,
            string? indicador,
            int? meses,
            GetIndicatorTrendHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(municipio, indicador, meses, cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithName("GetIndicatorTrend")
        .WithSummary("Retorna série mensal e anomalias (Z-score) de um indicador ISP-RJ")
        .WithDescription("Consulta a série temporal de um indicador (ex.: estelionato, roubo_celular, roubo_veiculo, roubo_carga, roubo_transeunte) para um município, destacando meses com anomalia estatística (Z-score >= 1.5).")
        .Produces<IndicatorTrendResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }
}
