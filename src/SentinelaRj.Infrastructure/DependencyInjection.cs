using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SentinelaRj.Application.WhatsApp.Ports;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Infrastructure.Ingestion;
using SentinelaRj.Infrastructure.Persistence;
using SentinelaRj.Infrastructure.ReferenceData;
using SentinelaRj.Infrastructure.WhatsApp;

namespace SentinelaRj.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(SentinelaStorageOptions.SectionName);
        var envDbPath = Environment.GetEnvironmentVariable("SENTINELA_DB_PATH");
        var envCsvPath = Environment.GetEnvironmentVariable("SENTINELA_CSV_PATH");

        var options = new SentinelaStorageOptions
        {
            DatabasePath = !string.IsNullOrWhiteSpace(envDbPath)
                ? envDbPath
                : section["DatabasePath"] ?? "data/sentinela.db",
            CsvPath = !string.IsNullOrWhiteSpace(envCsvPath)
                ? envCsvPath
                : section["CsvPath"] ?? "data/BaseMunicipioMensal.csv"
        };

        services.AddSingleton(options);
        services.AddSingleton<ISqliteConnectionFactory, SqliteConnectionFactory>();
        services.AddSingleton<SqliteSchemaInitializer>();
        services.AddSingleton<ICrimeStatisticsRepository, SqliteCrimeStatisticsRepository>();
        services.AddSingleton<ICrimeDataIngestionRepository, SqliteCrimeDataIngestionRepository>();
        services.AddSingleton<IspRjCsvImporter>();
        services.AddSingleton<IOfficialChannelsProvider, OfficialChannelsCatalog>();

        // WhatsApp / Evolution API v2 Integration
        var evolutionOptions = EvolutionApiOptions.FromConfiguration(configuration);
        services.AddSingleton(evolutionOptions);
        services.AddSingleton(new WhatsAppBotSettings(
            AllowGroups: evolutionOptions.AllowGroups,
            DefaultInstance: evolutionOptions.Instance));
        services.AddSingleton<IWhatsAppMessageDeduplicator, InMemoryWhatsAppMessageDeduplicator>();
        services.AddHttpClient<IWhatsAppGateway, EvolutionApiWhatsAppGateway>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        return services;
    }
}
