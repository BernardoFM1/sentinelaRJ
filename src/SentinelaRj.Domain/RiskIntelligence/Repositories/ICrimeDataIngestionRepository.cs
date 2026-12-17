using SentinelaRj.Domain.RiskIntelligence.Entities;

namespace SentinelaRj.Domain.RiskIntelligence.Repositories;

public interface ICrimeDataIngestionRepository
{
    Task<int> CountRecordsAsync(CancellationToken cancellationToken = default);

    Task<int> BulkInsertAsync(
        IEnumerable<MonthlyCrimeRecord> records,
        bool clearExisting = false,
        CancellationToken cancellationToken = default);
}
