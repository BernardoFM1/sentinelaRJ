using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Repositories;

public interface ICrimeStatisticsRepository
{
    Task<IReadOnlyList<Municipality>> ListMunicipalitiesAsync(
        string? region = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<Municipality?> FindMunicipalityByNameAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MonthlyCrimeRecord>> GetMunicipalityRecordsAsync(
        int municipalityCode,
        int limitRecentMonths,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MonthlyCrimeRecord>> GetAllRecordsInLatestWindowAsync(
        int windowMonths,
        CancellationToken cancellationToken = default);

    Task<DatasetMetadata> GetDatasetMetadataAsync(CancellationToken cancellationToken = default);
}
