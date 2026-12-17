using SentinelaRj.Application.AlertSentinel.DTOs;
using SentinelaRj.Application.RiskIntelligence;
using SentinelaRj.Application.RiskIntelligence.Queries;
using SentinelaRj.Domain.AlertSentinel.Services;
using SentinelaRj.Domain.AlertSentinel.ValueObjects;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Application.AlertSentinel.Commands;

public sealed class VerifyAlertHandler
{
    private readonly IAlertVerificationService _verificationService;
    private readonly ICrimeStatisticsRepository _crimeRepository;
    private readonly EvaluateMunicipalityRiskHandler _municipalityRiskHandler;
    private readonly IOfficialChannelsProvider _channelsProvider;

    public VerifyAlertHandler(
        IAlertVerificationService verificationService,
        ICrimeStatisticsRepository crimeRepository,
        EvaluateMunicipalityRiskHandler municipalityRiskHandler,
        IOfficialChannelsProvider channelsProvider)
    {
        _verificationService = verificationService ?? throw new ArgumentNullException(nameof(verificationService));
        _crimeRepository = crimeRepository ?? throw new ArgumentNullException(nameof(crimeRepository));
        _municipalityRiskHandler = municipalityRiskHandler ?? throw new ArgumentNullException(nameof(municipalityRiskHandler));
        _channelsProvider = channelsProvider ?? throw new ArgumentNullException(nameof(channelsProvider));
    }

    public async Task<Result<VerifyAlertResponse>> HandleAsync(
        VerifyAlertRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Texto))
        {
            return Result<VerifyAlertResponse>.Failure(
                DomainError.Validation("TEXTO_OBRIGATORIO", "Informe o campo 'texto' com o comunicado a verificar."));
        }

        var verificationResult = _verificationService.Verify(request.Texto);
        if (verificationResult.IsFailure)
            return Result<VerifyAlertResponse>.Failure(verificationResult.Error!);

        var result = verificationResult.Value;

        // Detect RJ municipalities mentioned in the sanitized text (never raw text)
        var allMunicipalities = await _crimeRepository.ListMunicipalitiesAsync(cancellationToken: cancellationToken);
        var mentioned = DetectMentionedMunicipalities(result.SanitizedText.Text, allMunicipalities);

        var regionalContexts = new List<RegionalIspContextDto>();
        foreach (var muni in mentioned.Take(3))
        {
            var riskResult = await _municipalityRiskHandler.HandleAsync(
                muni.Name,
                OperationalProfile.CidadaoPedestre.Value,
                windowMonths: 6,
                cancellationToken);

            if (riskResult.IsSuccess)
            {
                var r = riskResult.Value;
                regionalContexts.Add(new RegionalIspContextDto(
                    Municipio: r.Municipio,
                    Regiao: r.Regiao,
                    NivelGeral: r.Nivel,
                    Score: r.Score,
                    Periodo: r.PeriodoAnalisado,
                    EstelionatoNoPeriodo: r.PrincipaisIndicadores.Estelionato,
                    RouboCelularNoPeriodo: r.PrincipaisIndicadores.RouboCelular));
            }
        }

        var response = new VerifyAlertResponse(
            Veredito: result.Verdict.ToApiString(),
            Confiabilidade: result.ReliabilityScore,
            PiiRemovido: result.SanitizedText.PiiWasRemoved,
            TiposPiiRemovidos: result.SanitizedText.RemovedPiiTypes,
            TextoHigienizado: result.SanitizedText.Text,
            Sinais: result.Signals
                .Select(s => new VerificationSignalDto(s.Code, s.Severity.ToApiString(), s.Description))
                .ToList(),
            MunicipiosMencionados: mentioned.Select(m => m.Name).ToList(),
            ContextoRegionalIsp: regionalContexts.FirstOrDefault(),
            ContextosRegionaisIsp: regionalContexts,
            CanaisOficiaisConfirmacao: _channelsProvider.GetAlertConfirmationChannels()
                .Select(RiskResponseMapper.ToDto)
                .ToList());

        return Result<VerifyAlertResponse>.Success(response);
    }

    private static IReadOnlyList<Municipality> DetectMentionedMunicipalities(
        string sanitizedText,
        IReadOnlyList<Municipality> allMunicipalities)
    {
        if (allMunicipalities.Count == 0 || string.IsNullOrWhiteSpace(sanitizedText))
            return Array.Empty<Municipality>();

        var normalizedText = TextNormalizer.Normalize(sanitizedText);
        var matches = new List<(int Position, Municipality Municipality)>();

        // Sort longest names first so multi-word names match accurately
        foreach (var muni in allMunicipalities.OrderByDescending(m => m.NormalizedName.Length))
        {
            if (string.IsNullOrWhiteSpace(muni.NormalizedName) || muni.NormalizedName.Length < 4)
                continue;

            var pos = FindWholePhraseIndex(normalizedText, muni.NormalizedName);
            if (pos >= 0)
            {
                matches.Add((pos, muni));
            }
        }

        return matches
            .OrderBy(m => m.Position)
            .Select(m => m.Municipality)
            .DistinctBy(m => m.Code)
            .ToList();
    }

    private static int FindWholePhraseIndex(string haystack, string phrase)
    {
        var index = haystack.IndexOf(phrase, StringComparison.Ordinal);
        while (index >= 0)
        {
            var leftOk = index == 0 || !char.IsLetterOrDigit(haystack[index - 1]);
            var rightIdx = index + phrase.Length;
            var rightOk = rightIdx == haystack.Length || !char.IsLetterOrDigit(haystack[rightIdx]);
            if (leftOk && rightOk)
                return index;

            index = haystack.IndexOf(phrase, index + 1, StringComparison.Ordinal);
        }

        return -1;
    }
}
