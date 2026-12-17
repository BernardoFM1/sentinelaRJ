using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Repositories;

namespace SentinelaRj.Application.RiskIntelligence.Queries;

public sealed class GetHealthStatusHandler
{
    private readonly ICrimeStatisticsRepository _repository;

    public GetHealthStatusHandler(ICrimeStatisticsRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<Result<HealthStatusResponse>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var metadata = await _repository.GetDatasetMetadataAsync(cancellationToken);

        return Result<HealthStatusResponse>.Success(new HealthStatusResponse(
            Status: metadata.TotalRecords > 0 ? "healthy" : "degraded",
            Servico: "Sentinela RJ API",
            Versao: "1.0.0",
            TotalRegistrosIsp: metadata.TotalRecords,
            TotalMunicipios: metadata.TotalMunicipalities,
            PeriodoInicial: metadata.EarliestPeriod,
            PeriodoFinal: metadata.LatestPeriod,
            FonteDados: RiskResponseMapper.DataSourceAttribution));
    }
}
