using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.Strategies;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.UnitTests;

public sealed class RiskScoringServiceTests
{
    private static RiskScoringService CreateService() =>
        new(
            [
                new EntregadorMotoStrategy(),
                new MotoristaAppStrategy(),
                new CargaComercioStrategy(),
                new CidadaoPedestreStrategy()
            ],
            new AnomalyDetector());

    private static MonthlyCrimeRecord BuildRecord(
        int code,
        string name,
        string region,
        int year,
        int month,
        int rouboVeiculo = 0,
        int rouboCelular = 0,
        int rouboTranseunte = 0,
        int rouboCarga = 0,
        int rouboComercio = 0,
        int estelionato = 0) =>
        new(
            MunicipalityCode: code,
            MunicipalityName: name,
            MunicipalityNormalized: TextNormalizer.Normalize(name),
            Region: region,
            Year: year,
            Month: month,
            RouboTranseunte: rouboTranseunte,
            RouboCelular: rouboCelular,
            RouboEmColetivo: 0,
            RouboRua: rouboTranseunte + rouboCelular,
            RouboVeiculo: rouboVeiculo,
            RouboCarga: rouboCarga,
            RouboComercio: rouboComercio,
            TotalRoubos: rouboVeiculo + rouboCelular + rouboTranseunte + rouboCarga + rouboComercio,
            FurtoVeiculos: 0,
            FurtoCelular: 0,
            TotalFurtos: 0,
            Estelionato: estelionato,
            Extorsao: 0,
            SequestroRelampago: 0,
            LetalidadeViolenta: 0,
            RecuperacaoVeiculos: 0,
            RegistroOcorrencias: 100);

    [Fact]
    public void EvaluateMunicipality_CalculoDeterministicoDePercentilTendenciaEScore()
    {
        var service = CreateService();
        var target = Municipality.Create(3301702, "Duque de Caxias", "Baixada Fluminense");

        // 12 months history: previous 6 months = 10/month; current 6 months = 15/month (+50% trend)
        var history = new List<MonthlyCrimeRecord>();
        for (var m = 1; m <= 6; m++)
            history.Add(BuildRecord(target.Code, target.Name, target.Region, 2025, m, rouboVeiculo: 10, rouboCelular: 10, rouboTranseunte: 10));
        for (var m = 7; m <= 12; m++)
            history.Add(BuildRecord(target.Code, target.Name, target.Region, 2025, m, rouboVeiculo: 15, rouboCelular: 15, rouboTranseunte: 15));

        // Statewide latest 6 months: 3 municipalities (target is highest -> percentile 100)
        var statewide = new List<MonthlyCrimeRecord>();
        statewide.AddRange(history.TakeLast(6));
        for (var m = 7; m <= 12; m++)
        {
            statewide.Add(BuildRecord(3300100, "Cidade Baixa", "Interior", 2025, m, rouboVeiculo: 1, rouboCelular: 1, rouboTranseunte: 1));
            statewide.Add(BuildRecord(3300200, "Cidade Media", "Interior", 2025, m, rouboVeiculo: 5, rouboCelular: 5, rouboTranseunte: 5));
        }

        var result = service.EvaluateMunicipality(
            target,
            OperationalProfile.EntregadorMoto,
            windowMonths: 6,
            history,
            statewide);

        Assert.True(result.IsSuccess);
        Assert.Equal(100.0, result.Value.Components.StatePercentile);
        Assert.Equal(50.0, result.Value.Components.TrendPercentage);
        // 0.60 * 100 + 0.25 * 100 + 0.15 * clamp(50 + 20 * 1.0, 0, 100) = 60 + 25 + 10.5 = 96
        Assert.Equal(96, result.Value.Score.Value);
        Assert.Equal(RiskLevel.Critico, result.Value.Score.Level);
    }

    [Fact]
    public void EvaluateMunicipality_PerfisDiferentesDevemGerarScoresDiferentesParaMesmosDados()
    {
        var service = CreateService();
        var cityA = Municipality.Create(1, "Cidade Polo Moto", "Baixada Fluminense");
        var cityB = Municipality.Create(2, "Cidade Polo Carga", "Interior");

        // City A has very high rouboVeiculo/rouboCelular, almost zero rouboCarga/estelionato
        // City B has very high rouboCarga/estelionato, almost zero rouboVeiculo/rouboCelular
        var historyA = Enumerable.Range(1, 12)
            .Select(m => BuildRecord(1, cityA.Name, cityA.Region, 2026, m, rouboVeiculo: 100, rouboCelular: 120, rouboTranseunte: 80, rouboCarga: 0, rouboComercio: 1, estelionato: 2))
            .ToList();

        var historyB = Enumerable.Range(1, 12)
            .Select(m => BuildRecord(2, cityB.Name, cityB.Region, 2026, m, rouboVeiculo: 1, rouboCelular: 2, rouboTranseunte: 1, rouboCarga: 90, rouboComercio: 60, estelionato: 200))
            .ToList();

        var statewide = historyA.TakeLast(6).Concat(historyB.TakeLast(6)).ToList();

        var motoScoreA = service.EvaluateMunicipality(cityA, OperationalProfile.EntregadorMoto, 6, historyA, statewide).Value;
        var cargaScoreA = service.EvaluateMunicipality(cityA, OperationalProfile.CargaComercio, 6, historyA, statewide).Value;

        Assert.True(motoScoreA.Score.Value > cargaScoreA.Score.Value,
            $"Esperado entregador_moto ({motoScoreA.Score.Value}) > carga_comercio ({cargaScoreA.Score.Value}).");
    }

    [Fact]
    public void AnomalyDetector_DeveDetectarPicoEstatisticoComZScoreMaiorOuIgualA1Ponto5()
    {
        var detector = new AnomalyDetector();
        var points = new List<(int Year, int Month, int Value)>
        {
            (2025, 1, 100),
            (2025, 2, 102),
            (2025, 3, 98),
            (2025, 4, 101),
            (2025, 5, 99),
            (2025, 6, 100),
            (2025, 7, 103),
            (2025, 8, 97),
            (2025, 9, 100),
            (2025, 10, 101),
            (2025, 11, 99),
            (2025, 12, 220) // clear statistical spike
        };

        var analyzed = detector.AnalyzeSeries(points);

        Assert.Equal(12, analyzed.Count);
        Assert.True(analyzed[^1].IsAnomaly);
        Assert.True(analyzed[^1].ZScore >= 1.5);
        Assert.False(analyzed[0].IsAnomaly);
    }

    [Fact]
    public void EvaluateMunicipality_JanelaForaDoIntervalo_DeveRetornarErroValidacao()
    {
        var service = CreateService();
        var target = Municipality.Create(3301702, "Duque de Caxias", "Baixada Fluminense");

        var result = service.EvaluateMunicipality(
            target,
            OperationalProfile.EntregadorMoto,
            windowMonths: 2,
            Array.Empty<MonthlyCrimeRecord>(),
            Array.Empty<MonthlyCrimeRecord>());

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Validation, result.Error!.Type);
        Assert.Equal("JANELA_INVALIDA", result.Error.Code);
    }
}
