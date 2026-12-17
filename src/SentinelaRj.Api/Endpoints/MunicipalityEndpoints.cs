using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Application.RiskIntelligence.Queries;

namespace SentinelaRj.Api.Endpoints;

public static class MunicipalityEndpoints
{
    public static IEndpointRouteBuilder MapMunicipalityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/municipios", async (
            string? regiao,
            string? busca,
            ListMunicipalitiesHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(regiao, busca, cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithTags("Inteligência de Risco (ISP-RJ)")
        .WithName("ListMunicipalities")
        .WithSummary("Lista os municípios do Estado do RJ disponíveis na base ISP-RJ")
        .WithDescription("Permite filtrar por região (ex.: Baixada, Capital, Grande Niterói, Interior) e buscar por nome sem necessidade de acentos.")
        .Produces<ListMunicipalitiesResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }
}
