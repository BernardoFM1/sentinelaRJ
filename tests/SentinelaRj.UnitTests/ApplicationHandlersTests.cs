using SentinelaRj.Application.AlertSentinel.Commands;
using SentinelaRj.Application.AlertSentinel.DTOs;
using SentinelaRj.Application.RiskIntelligence.Queries;
using SentinelaRj.Domain.AlertSentinel.Rules;
using SentinelaRj.Domain.AlertSentinel.Services;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.Strategies;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.UnitTests;

public sealed class ApplicationHandlersTests
{
    [Fact]
    public async Task EvaluateMunicipalityRiskHandler_MunicipioInexistente_DeveRetornarNotFound()
    {
        var repo = new InMemoryCrimeRepository();
        var scoring = new RiskScoringService([new EntregadorMotoStrategy()], new AnomalyDetector());
        var handler = new EvaluateMunicipalityRiskHandler(repo, scoring, new StubChannelsProvider());

        var result = await handler.HandleAsync("Atlantis", "entregador_moto", 6);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.NotFound, result.Error!.Type);
        Assert.Equal("MUNICIPIO_NAO_ENCONTRADO", result.Error.Code);
    }

    [Fact]
    public async Task VerifyAlertHandler_DeveDetectarMunicipioECruzarComContextoIsp()
    {
        var repo = new InMemoryCrimeRepository();
        var scoring = new RiskScoringService(
            [
                new EntregadorMotoStrategy(),
                new MotoristaAppStrategy(),
                new CargaComercioStrategy(),
                new CidadaoPedestreStrategy()
            ],
            new AnomalyDetector());
        var channels = new StubChannelsProvider();
        var muniHandler = new EvaluateMunicipalityRiskHandler(repo, scoring, channels);
        var alertService = new AlertVerificationService(
            new PiiScrubber(),
            [
                new OfficialDomainRule(),
                new UrlShortenerRule(),
                new PhishingPaymentRule(),
                new PanicLanguageRule(),
                new MissingMetadataRule()
            ]);

        var verifyHandler = new VerifyAlertHandler(alertService, repo, muniHandler, channels);

        var result = await verifyHandler.HandleAsync(new VerifyAlertRequest(
            "URGENTE REPASSEM!! Arrastão agora em Duque de Caxias, veja em http://bit.ly/alerta-rj e confirme seu CPF 111.222.333-44"));

        Assert.True(result.IsSuccess);
        Assert.Equal("ALTO_RISCO_GOLPE_PHISHING", result.Value.Veredito);
        Assert.True(result.Value.PiiRemovido);
        Assert.DoesNotContain("111.222.333-44", result.Value.TextoHigienizado);
        Assert.Contains("Duque de Caxias", result.Value.MunicipiosMencionados);
        Assert.NotNull(result.Value.ContextoRegionalIsp);
        Assert.Equal("Duque de Caxias", result.Value.ContextoRegionalIsp!.Municipio);
    }

    private sealed class StubChannelsProvider : IOfficialChannelsProvider
    {
        private static readonly IReadOnlyList<OfficialChannel> Channels =
        [
            new("Delegacia Online PCERJ", "Registro", "https://dedic.pcivil.rj.gov.br/")
        ];

        public IReadOnlyList<OfficialChannel> GetRiskChannels() => Channels;
        public IReadOnlyList<OfficialChannel> GetAlertConfirmationChannels() => Channels;
        public IReadOnlyList<OfficialChannel> GetAllChannels() => Channels;
    }

    private sealed class InMemoryCrimeRepository : ICrimeStatisticsRepository
    {
        private readonly List<MonthlyCrimeRecord> _records;

        public InMemoryCrimeRepository()
        {
            _records = new List<MonthlyCrimeRecord>();
            for (var month = 1; month <= 12; month++)
            {
                _records.Add(new MonthlyCrimeRecord(
                    3301702, "Duque de Caxias", "duque de caxias", "Baixada Fluminense",
                    2026, month, 50, 80, 20, 150, 60, 15, 25, 250, 30, 40, 120, 400, 5, 2, 10, 15, 1000));
                _records.Add(new MonthlyCrimeRecord(
                    3300159, "Aperibé", "aperibe", "Interior",
                    2026, month, 1, 1, 0, 2, 0, 0, 0, 2, 0, 1, 2, 3, 0, 0, 0, 0, 20));
            }
        }

        public Task<IReadOnlyList<Municipality>> ListMunicipalitiesAsync(string? region = null, string? search = null, CancellationToken cancellationToken = default)
        {
            var munis = _records
                .DistinctBy(r => r.MunicipalityCode)
                .Select(r => new Municipality(r.MunicipalityCode, r.MunicipalityName, r.MunicipalityNormalized, r.Region))
                .ToList();
            return Task.FromResult<IReadOnlyList<Municipality>>(munis);
        }

        public Task<Municipality?> FindMunicipalityByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var norm = TextNormalizer.Normalize(name);
            var rec = _records.FirstOrDefault(r => r.MunicipalityNormalized == norm);
            var result = rec is null ? null : new Municipality(rec.MunicipalityCode, rec.MunicipalityName, rec.MunicipalityNormalized, rec.Region);
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<MonthlyCrimeRecord>> GetMunicipalityRecordsAsync(int municipalityCode, int limitRecentMonths, CancellationToken cancellationToken = default)
        {
            var res = _records.Where(r => r.MunicipalityCode == municipalityCode).TakeLast(limitRecentMonths).ToList();
            return Task.FromResult<IReadOnlyList<MonthlyCrimeRecord>>(res);
        }

        public Task<IReadOnlyList<MonthlyCrimeRecord>> GetAllRecordsInLatestWindowAsync(int windowMonths, CancellationToken cancellationToken = default)
        {
            var latestMonths = _records.Select(r => r.YearMonthKey).Distinct().OrderByDescending(x => x).Take(windowMonths).ToHashSet();
            var res = _records.Where(r => latestMonths.Contains(r.YearMonthKey)).ToList();
            return Task.FromResult<IReadOnlyList<MonthlyCrimeRecord>>(res);
        }

        public Task<DatasetMetadata> GetDatasetMetadataAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new DatasetMetadata(_records.Count, 2, "2026-01", "2026-12"));
    }
}
