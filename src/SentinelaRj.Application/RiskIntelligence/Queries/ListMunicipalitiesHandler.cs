using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Repositories;

namespace SentinelaRj.Application.RiskIntelligence.Queries;

public sealed class ListMunicipalitiesHandler
{
    private readonly ICrimeStatisticsRepository _repository;

    public ListMunicipalitiesHandler(ICrimeStatisticsRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<Result<ListMunicipalitiesResponse>> HandleAsync(
        string? region = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var municipalities = await _repository.ListMunicipalitiesAsync(region, search, cancellationToken);
        var dtos = municipalities
            .Select(m => new MunicipalityDto(m.Code, m.Name, m.Region))
            .ToList();

        return Result<ListMunicipalitiesResponse>.Success(new ListMunicipalitiesResponse(dtos.Count, dtos));
    }
}
