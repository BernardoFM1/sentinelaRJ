using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Application.RiskIntelligence.Queries;

public sealed class EvaluateCorridorRiskHandler
{
    private readonly ICrimeStatisticsRepository _repository;
    private readonly IRiskScoringService _scoringService;
    private readonly IOfficialChannelsProvider _channelsProvider;

    public EvaluateCorridorRiskHandler(
        ICrimeStatisticsRepository repository,
        IRiskScoringService scoringService,
        IOfficialChannelsProvider channelsProvider)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _scoringService = scoringService ?? throw new ArgumentNullException(nameof(scoringService));
        _channelsProvider = channelsProvider ?? throw new ArgumentNullException(nameof(channelsProvider));
    }

    public async Task<Result<CorridorRiskResponse>> HandleAsync(
        EvaluateCorridorRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return Result<CorridorRiskResponse>.Failure(
                DomainError.Validation("CORPO_OBRIGATORIO", "Informe o payload JSON com municípios e perfil operacional."));
        }

        var corridorResult = Corridor.Create(request.Municipios);
        if (corridorResult.IsFailure)
            return Result<CorridorRiskResponse>.Failure(corridorResult.Error!);

        var profileResult = OperationalProfile.TryParse(request.Perfil);
        if (profileResult.IsFailure)
            return Result<CorridorRiskResponse>.Failure(profileResult.Error!);

        var months = request.Meses ?? RiskScoringService.DefaultWindowMonths;
        if (months is < RiskScoringService.MinWindowMonths or > RiskScoringService.MaxWindowMonths)
        {
            return Result<CorridorRiskResponse>.Failure(
                DomainError.Validation(
                    "JANELA_INVALIDA",
                    $"O parâmetro 'meses' deve estar entre {RiskScoringService.MinWindowMonths} e {RiskScoringService.MaxWindowMonths}."));
        }

        var statewideRecords = await _repository.GetAllRecordsInLatestWindowAsync(months, cancellationToken);
        var historyLimit = Math.Max(24, months * 2);
        var assessments = new List<MunicipalityRiskAssessment>(corridorResult.Value.MunicipalityNames.Count);

        foreach (var rawName in corridorResult.Value.MunicipalityNames)
        {
            var municipality = await _repository.FindMunicipalityByNameAsync(rawName, cancellationToken);
            if (municipality is null)
            {
                return Result<CorridorRiskResponse>.Failure(
                    DomainError.NotFound(
                        "MUNICIPIO_NAO_ENCONTRADO",
                        $"Município '{rawName}' do corredor não foi encontrado na base oficial do ISP-RJ. Consulte GET /api/v1/municipios."));
            }

            var history = await _repository.GetMunicipalityRecordsAsync(municipality.Code, historyLimit, cancellationToken);
            var segmentResult = _scoringService.EvaluateMunicipality(
                municipality,
                profileResult.Value,
                months,
                history,
                statewideRecords);

            if (segmentResult.IsFailure)
                return Result<CorridorRiskResponse>.Failure(segmentResult.Error!);

            assessments.Add(segmentResult.Value);
        }

        var corridorAssessmentResult = _scoringService.EvaluateCorridor(assessments);
        if (corridorAssessmentResult.IsFailure)
            return Result<CorridorRiskResponse>.Failure(corridorAssessmentResult.Error!);

        var channels = _channelsProvider.GetRiskChannels();
        var corridorAssessment = corridorAssessmentResult.Value;

        var response = new CorridorRiskResponse(
            Perfil: profileResult.Value.Value,
            JanelaMeses: months,
            ScoreCorredor: corridorAssessment.CorridorScore.Value,
            NivelCorredor: corridorAssessment.CorridorScore.Level.ToApiString(),
            TrechoMaisCritico: corridorAssessment.MostCriticalSegment.Municipality.Name,
            Trechos: corridorAssessment.Segments.Select(s => RiskResponseMapper.ToDto(s, channels)).ToList(),
            Recomendacoes: corridorAssessment.Recommendations,
            CanaisOficiais: channels.Select(RiskResponseMapper.ToDto).ToList(),
            FonteDados: RiskResponseMapper.DataSourceAttribution);

        return Result<CorridorRiskResponse>.Success(response);
    }
}
