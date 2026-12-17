using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Application.RiskIntelligence.Queries;

public sealed class EvaluateMunicipalityRiskHandler
{
    private readonly ICrimeStatisticsRepository _repository;
    private readonly IRiskScoringService _scoringService;
    private readonly IOfficialChannelsProvider _channelsProvider;

    public EvaluateMunicipalityRiskHandler(
        ICrimeStatisticsRepository repository,
        IRiskScoringService scoringService,
        IOfficialChannelsProvider channelsProvider)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _scoringService = scoringService ?? throw new ArgumentNullException(nameof(scoringService));
        _channelsProvider = channelsProvider ?? throw new ArgumentNullException(nameof(channelsProvider));
    }

    public async Task<Result<MunicipalityRiskResponse>> HandleAsync(
        string? municipalityName,
        string? profileRaw,
        int? windowMonths = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(municipalityName))
        {
            return Result<MunicipalityRiskResponse>.Failure(
                DomainError.Validation(
                    "MUNICIPIO_OBRIGATORIO",
                    "O parâmetro 'municipio' é obrigatório. Consulte GET /api/v1/municipios para listar os municípios do RJ."));
        }

        var profileResult = OperationalProfile.TryParse(profileRaw);
        if (profileResult.IsFailure)
            return Result<MunicipalityRiskResponse>.Failure(profileResult.Error!);

        var months = windowMonths ?? RiskScoringService.DefaultWindowMonths;
        if (months is < RiskScoringService.MinWindowMonths or > RiskScoringService.MaxWindowMonths)
        {
            return Result<MunicipalityRiskResponse>.Failure(
                DomainError.Validation(
                    "JANELA_INVALIDA",
                    $"O parâmetro 'meses' deve estar entre {RiskScoringService.MinWindowMonths} e {RiskScoringService.MaxWindowMonths}."));
        }

        var municipality = await _repository.FindMunicipalityByNameAsync(municipalityName, cancellationToken);
        if (municipality is null)
        {
            return Result<MunicipalityRiskResponse>.Failure(
                DomainError.NotFound(
                    "MUNICIPIO_NAO_ENCONTRADO",
                    $"Município '{municipalityName}' não encontrado na base oficial do ISP-RJ. Consulte GET /api/v1/municipios para ver os 92 municípios disponíveis."));
        }

        var historyLimit = Math.Max(24, months * 2);
        var history = await _repository.GetMunicipalityRecordsAsync(municipality.Code, historyLimit, cancellationToken);
        var statewideRecords = await _repository.GetAllRecordsInLatestWindowAsync(months, cancellationToken);

        var assessmentResult = _scoringService.EvaluateMunicipality(
            municipality,
            profileResult.Value,
            months,
            history,
            statewideRecords);

        if (assessmentResult.IsFailure)
            return Result<MunicipalityRiskResponse>.Failure(assessmentResult.Error!);

        var dto = RiskResponseMapper.ToDto(assessmentResult.Value, _channelsProvider.GetRiskChannels());
        return Result<MunicipalityRiskResponse>.Success(dto);
    }
}
