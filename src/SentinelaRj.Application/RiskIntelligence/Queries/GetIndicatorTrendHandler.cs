using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Application.RiskIntelligence.Queries;

public sealed class GetIndicatorTrendHandler
{
    public const int MinMonths = 3;
    public const int MaxMonths = 60;
    public const int DefaultMonths = 12;

    private readonly ICrimeStatisticsRepository _repository;
    private readonly AnomalyDetector _anomalyDetector;

    public GetIndicatorTrendHandler(
        ICrimeStatisticsRepository repository,
        AnomalyDetector anomalyDetector)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _anomalyDetector = anomalyDetector ?? throw new ArgumentNullException(nameof(anomalyDetector));
    }

    public async Task<Result<IndicatorTrendResponse>> HandleAsync(
        string? municipalityName,
        string? indicatorRaw,
        int? windowMonths = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(municipalityName))
        {
            return Result<IndicatorTrendResponse>.Failure(
                DomainError.Validation("MUNICIPIO_OBRIGATORIO", "O parâmetro 'municipio' é obrigatório."));
        }

        var indicatorResult = CrimeIndicator.TryParse(indicatorRaw);
        if (indicatorResult.IsFailure)
            return Result<IndicatorTrendResponse>.Failure(indicatorResult.Error!);

        var months = windowMonths ?? DefaultMonths;
        if (months is < MinMonths or > MaxMonths)
        {
            return Result<IndicatorTrendResponse>.Failure(
                DomainError.Validation(
                    "JANELA_INVALIDA",
                    $"O parâmetro 'meses' deve estar entre {MinMonths} e {MaxMonths}."));
        }

        var municipality = await _repository.FindMunicipalityByNameAsync(municipalityName, cancellationToken);
        if (municipality is null)
        {
            return Result<IndicatorTrendResponse>.Failure(
                DomainError.NotFound(
                    "MUNICIPIO_NAO_ENCONTRADO",
                    $"Município '{municipalityName}' não encontrado na base oficial do ISP-RJ. Consulte GET /api/v1/municipios."));
        }

        var records = await _repository.GetMunicipalityRecordsAsync(municipality.Code, months, cancellationToken);
        var indicator = indicatorResult.Value;
        var rawPoints = records
            .OrderBy(r => r.YearMonthKey)
            .Select(r => (r.Year, r.Month, indicator.Selector(r)))
            .ToList();

        var analyzed = _anomalyDetector.AnalyzeSeries(rawPoints);
        var series = analyzed
            .Select(p => new IndicatorTrendPointDto(
                p.Year,
                p.Month,
                $"{p.Year:D4}-{p.Month:D2}",
                p.Value,
                p.ZScore,
                p.IsAnomaly))
            .ToList();

        return Result<IndicatorTrendResponse>.Success(new IndicatorTrendResponse(
            Municipio: municipality.Name,
            Regiao: municipality.Region,
            Indicador: indicator.Key,
            IndicadorDescricao: indicator.DisplayName,
            JanelaMeses: series.Count,
            TotalNoPeriodo: series.Sum(s => s.Valor),
            MesesComAnomalia: series.Count(s => s.Anomalia),
            Serie: series,
            FonteDados: RiskResponseMapper.DataSourceAttribution));
    }
}
