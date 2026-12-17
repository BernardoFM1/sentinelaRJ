using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using SentinelaRj.Application.WhatsApp.Commands;
using SentinelaRj.Application.WhatsApp.DTOs;
using SentinelaRj.Infrastructure.WhatsApp;

namespace SentinelaRj.Api.Endpoints;

public static class WhatsAppEndpoints
{
    public const string WebhookSecretHeaderName = "x-sentinela-webhook-secret";

    private static readonly IReadOnlyList<string> SupportedCommands =
    [
        "ajuda",
        "risco <municipio> [perfil]",
        "corredor <c1>, <c2>... [| perfil]",
        "verificar <texto> (ou texto livre)"
    ];

    public static IEndpointRouteBuilder MapWhatsAppEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/whatsapp/webhook", async (
            EvolutionWebhookPayload? payload,
            [FromQuery] bool? dryRun,
            ProcessEvolutionWebhookHandler handler,
            EvolutionApiOptions options,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            if (!string.IsNullOrWhiteSpace(options.WebhookSecret))
            {
                var providedSecret = httpContext.Request.Headers[WebhookSecretHeaderName].FirstOrDefault();
                if (!IsSecretValid(providedSecret, options.WebhookSecret))
                {
                    return Results.Problem(
                        detail: $"Header '{WebhookSecretHeaderName}' ausente ou inválido.",
                        instance: httpContext.Request.Path,
                        statusCode: StatusCodes.Status401Unauthorized,
                        title: "Webhook não autorizado",
                        type: "https://httpstatuses.com/401",
                        extensions: new Dictionary<string, object?>
                        {
                            ["code"] = "WEBHOOK_SECRET_INVALIDO"
                        });
                }
            }

            var result = await handler.HandleAsync(payload, dryRun ?? false, cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .WithTags("WhatsApp Bot (Evolution API v2)")
        .WithName("ProcessEvolutionWebhook")
        .WithSummary("Recebe webhook messages.upsert da Evolution API v2 e responde sem armazenar PII")
        .WithDescription("Processa comandos de risco ISP-RJ (risco, corredor, ajuda) e verificação anti-boato/anti-golpe com PiiScrubber (LGPD). Use ?dryRun=true para simular entrega sem enviar à Evolution API.")
        .Produces<WhatsAppWebhookResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        app.MapGet("/api/v1/whatsapp/status", (EvolutionApiOptions options) =>
        {
            var response = new WhatsAppStatusResponse(
                IntegracaoEvolutionAtiva: options.Enabled,
                ModoAtual: options.Enabled ? "evolution_live" : "simulated",
                InstanciaConfigurada: options.Instance,
                GruposPermitidos: options.AllowGroups,
                WebhookSecretConfigurado: !string.IsNullOrWhiteSpace(options.WebhookSecret),
                EndpointWebhook: "/api/v1/whatsapp/webhook",
                ComandosSuportados: SupportedCommands);

            return Results.Ok(response);
        })
        .WithTags("WhatsApp Bot (Evolution API v2)")
        .WithName("GetWhatsAppStatus")
        .WithSummary("Consulta o status da integração Evolution API v2 (sem expor segredos)")
        .WithDescription("Retorna o modo atual (simulated ou evolution_live), instância configurada, permissão de grupos e comandos suportados.")
        .Produces<WhatsAppStatusResponse>(StatusCodes.Status200OK);

        return app;
    }

    private static bool IsSecretValid(string? providedSecret, string expectedSecret)
    {
        if (string.IsNullOrEmpty(providedSecret))
            return false;

        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedSecret));
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expectedSecret));
        return CryptographicOperations.FixedTimeEquals(providedHash, expectedHash);
    }
}
