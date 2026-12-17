using SentinelaRj.Application.AlertSentinel.Commands;
using SentinelaRj.Application.AlertSentinel.DTOs;

namespace SentinelaRj.Api.Endpoints;

public static class AlertEndpoints
{
    public static IEndpointRouteBuilder MapAlertEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/comunicados/verificar", async (
            VerifyAlertRequest? request,
            VerifyAlertHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(request, cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithTags("Sentinela de Comunicados (Anti-Boato & Anti-Golpe)")
        .WithName("VerifyAlert")
        .WithSummary("Analisa comunicado de segurança, higieniza PII e cruza com dados do ISP-RJ")
        .WithDescription("Remove automaticamente CPF, telefone, e-mail e placa veicular (LGPD), avalia sinais determinísticos de fonte oficial, boato/pânico ou phishing e enriquece com contexto oficial do ISP-RJ para cidades mencionadas.")
        .Produces<VerifyAlertResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }
}
