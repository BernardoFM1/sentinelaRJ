using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.Strategies;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.UnitTests;

public sealed class CorridorTests
{
    [Fact]
    public void Create_ListaVazia_DeveRetornarErroValidacao()
    {
        var result = Corridor.Create(Array.Empty<string>());

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Validation, result.Error!.Type);
        Assert.Equal("CORREDOR_VAZIO", result.Error.Code);
    }

    [Fact]
    public void Create_MaisDeOitoMunicipios_DeveRetornarErroValidacao()
    {
        var nineCities = Enumerable.Range(1, 9).Select(i => $"Cidade {i}").ToArray();

        var result = Corridor.Create(nineCities);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Validation, result.Error!.Type);
        Assert.Equal("CORREDOR_LIMITE_EXCEDIDO", result.Error.Code);
    }

    [Fact]
    public void EvaluateCorridor_DeveIdentificarTrechoMaisCriticoECalcularScoreConsolidado()
    {
        var scoringService = new RiskScoringService(
            [new EntregadorMotoStrategy()],
            new AnomalyDetector());

        static MunicipalityRiskAssessment BuildAssessment(int code, string name, int score) =>
            new(
                Municipality.Create(code, name, "Baixada Fluminense"),
                OperationalProfile.EntregadorMoto,
                6,
                "2026-06 a 2026-11",
                RiskScore.FromValue(score),
                new RiskComponents(score, 0, 0, 50, 50),
                new IndicatorTotals(10, 10, 10, 0, 0, 0, 0, 10, 0, 30, 10),
                [new RiskFactor("TEST", "Fator teste")],
                ["Orientação teste"],
                HasRecords: true);

        var segments = new[]
        {
            BuildAssessment(1, "Nova Iguaçu", 60),
            BuildAssessment(2, "Duque de Caxias", 90),
            BuildAssessment(3, "Nilópolis", 30)
        };

        var result = scoringService.EvaluateCorridor(segments);

        Assert.True(result.IsSuccess);
        Assert.Equal("Duque de Caxias", result.Value.MostCriticalSegment.Municipality.Name);
        // max = 90, avg = (60 + 90 + 30) / 3 = 60 -> round(0.60 * 90 + 0.40 * 60) = round(54 + 24) = 78
        Assert.Equal(78, result.Value.CorridorScore.Value);
        Assert.Equal(RiskLevel.Alto, result.Value.CorridorScore.Level);
    }
}
