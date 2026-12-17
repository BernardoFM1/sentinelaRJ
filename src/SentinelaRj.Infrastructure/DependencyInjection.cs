using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Infrastructure.Ingestion;
using SentinelaRj.Infrastructure.Persistence;
using SentinelaRj.Infrastructure.ReferenceData;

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

        return services;
    }
}
