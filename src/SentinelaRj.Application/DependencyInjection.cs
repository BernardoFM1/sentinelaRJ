using Microsoft.Extensions.DependencyInjection;
using SentinelaRj.Application.AlertSentinel.Commands;
using SentinelaRj.Application.RiskIntelligence.Queries;
using SentinelaRj.Application.WhatsApp.Commands;
using SentinelaRj.Application.WhatsApp.Services;
using SentinelaRj.Domain.AlertSentinel.Rules;
using SentinelaRj.Domain.AlertSentinel.Services;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.Strategies;
using SentinelaRj.Domain.WhatsApp.Services;

namespace SentinelaRj.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // RiskIntelligence Domain Services & Strategies (OCP)
        services.AddSingleton<IRiskWeightStrategy, EntregadorMotoStrategy>();
        services.AddSingleton<IRiskWeightStrategy, MotoristaAppStrategy>();
        services.AddSingleton<IRiskWeightStrategy, CargaComercioStrategy>();
        services.AddSingleton<IRiskWeightStrategy, CidadaoPedestreStrategy>();
        services.AddSingleton<AnomalyDetector>();
        services.AddSingleton<IRiskScoringService, RiskScoringService>();

        // AlertSentinel Domain Services & Rules (OCP)
        services.AddSingleton<IPiiScrubber, PiiScrubber>();
        services.AddSingleton<IAlertRule, OfficialDomainRule>();
        services.AddSingleton<IAlertRule, UrlShortenerRule>();
        services.AddSingleton<IAlertRule, PhishingPaymentRule>();
        services.AddSingleton<IAlertRule, PanicLanguageRule>();
        services.AddSingleton<IAlertRule, MissingMetadataRule>();
        services.AddSingleton<IAlertVerificationService, AlertVerificationService>();

        // WhatsApp Bot Services
        services.AddSingleton<IWhatsAppCommandParser, WhatsAppCommandParser>();
        services.AddSingleton<WhatsAppReplyFormatter>();

        // Application Use Case Handlers
        services.AddScoped<GetHealthStatusHandler>();
        services.AddScoped<ListMunicipalitiesHandler>();
        services.AddScoped<EvaluateMunicipalityRiskHandler>();
        services.AddScoped<EvaluateCorridorRiskHandler>();
        services.AddScoped<GetIndicatorTrendHandler>();
        services.AddScoped<VerifyAlertHandler>();
        services.AddScoped<ProcessEvolutionWebhookHandler>();

        return services;
    }
}
