using System.Globalization;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Strategies;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Services;

public sealed class RiskScoringService : IRiskScoringService
{
    public const int MinWindowMonths = 3;
    public const int MaxWindowMonths = 24;
    public const int DefaultWindowMonths = 6;

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private readonly IReadOnlyDictionary<string, IRiskWeightStrategy> _strategies;
    private readonly AnomalyDetector _anomalyDetector;

    public RiskScoringService(
        IEnumerable<IRiskWeightStrategy> strategies,
        AnomalyDetector anomalyDetector)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        _anomalyDetector = anomalyDetector ?? throw new ArgumentNullException(nameof(anomalyDetector));
        _strategies = strategies.ToDictionary(s => s.Profile.Value, StringComparer.OrdinalIgnoreCase);
    }

    public Result<MunicipalityRiskAssessment> EvaluateMunicipality(
        Municipality municipality,
        OperationalProfile profile,
        int windowMonths,
        IReadOnlyList<MonthlyCrimeRecord> municipalityHistory,
        IReadOnlyList<MonthlyCrimeRecord> statewideWindowRecords)
    {
        if (windowMonths < MinWindowMonths || windowMonths > MaxWindowMonths)
        {
            return Result<MunicipalityRiskAssessment>.Failure(
                DomainError.Validation(
                    "JANELA_INVALIDA",
                    $"A janela de análise ('meses') deve estar entre {MinWindowMonths} e {MaxWindowMonths}. Valor recebido: {windowMonths}."));
        }

        if (!_strategies.TryGetValue(profile.Value, out var strategy))
        {
            return Result<MunicipalityRiskAssessment>.Failure(
                DomainError.Validation(
                    "ESTRATEGIA_PERFIL_NAO_ENCONTRADA",
                    $"Nenhuma estratégia de risco registrada para o perfil '{profile.Value}'."));
        }

        var orderedHistory = municipalityHistory
            .OrderBy(r => r.YearMonthKey)
            .ToList();

        if (orderedHistory.Count == 0)
        {
            var emptyComponents = new RiskComponents(0, 0, 0, 50, 50);
            var emptyIndicators = new IndicatorTotals(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            var emptyAssessment = new MunicipalityRiskAssessment(
                municipality,
                profile,
                windowMonths,
                "Sem registros no período",
                RiskScore.FromValue(0),
                emptyComponents,
                emptyIndicators,
                [new RiskFactor("SEM_REGISTROS", "Não há registros oficiais do ISP-RJ disponíveis para o período solicitado.")],
                strategy.GetPreventiveGuidance(RiskLevel.Baixo),
                HasRecords: false);

            return Result<MunicipalityRiskAssessment>.Success(emptyAssessment);
        }

        var currentWindow = orderedHistory.TakeLast(windowMonths).ToList();
        var previousWindow = orderedHistory
            .Take(Math.Max(0, orderedHistory.Count - currentWindow.Count))
            .TakeLast(windowMonths)
            .ToList();

        var baseline24 = orderedHistory.TakeLast(24).ToList();

        var currentSum = currentWindow.Sum(strategy.CalculateMonthlyIndex);
        var previousSum = previousWindow.Sum(strategy.CalculateMonthlyIndex);

        // Component 1: Statewide Percentile (60%)
        var statewideSums = statewideWindowRecords
            .GroupBy(r => r.MunicipalityCode)
            .Select(g => (Code: g.Key, Sum: g.Sum(strategy.CalculateMonthlyIndex)))
            .ToList();

        var statePercentile = CalculatePercentile(municipality.Code, currentSum, statewideSums);

        // Component 2: Trend / Momentum (25%)
        double trendPercentage;
        if (previousWindow.Count == 0)
        {
            trendPercentage = 0.0;
        }
        else if (previousSum <= 0.0 && currentSum <= 0.0)
        {
            trendPercentage = 0.0;
        }
        else
        {
            trendPercentage = ((currentSum - previousSum) / Math.Max(previousSum, 1.0)) * 100.0;
        }

        var trendScore = Math.Clamp(50.0 + trendPercentage, 0.0, 100.0);

        // Component 3: Anomaly Z-Score (15%)
        var baselineIndices = baseline24.Select(strategy.CalculateMonthlyIndex).ToList();
        var latestIndex = baselineIndices[^1];
        var rawZScore = baselineIndices.Count <= 1
            ? 0.0
            : _anomalyDetector.CalculateZScore(baselineIndices, latestIndex);

        // When all baseline months are identical (stdDev == 0), z-score is 0
        if (baselineIndices.All(v => Math.Abs(v - latestIndex) < 0.0001))
        {
            rawZScore = 0.0;
        }

        var anomalyScore = Math.Clamp(50.0 + 20.0 * rawZScore, 0.0, 100.0);

        // Final score
        var finalScoreValue = (int)Math.Round(
            0.60 * statePercentile + 0.25 * trendScore + 0.15 * anomalyScore,
            MidpointRounding.AwayFromZero);

        var riskScore = RiskScore.FromValue(finalScoreValue);

        var components = new RiskComponents(
            Math.Round(statePercentile, 1, MidpointRounding.AwayFromZero),
            Math.Round(trendPercentage, 1, MidpointRounding.AwayFromZero),
            Math.Round(rawZScore, 2, MidpointRounding.AwayFromZero),
            Math.Round(trendScore, 1, MidpointRounding.AwayFromZero),
            Math.Round(anomalyScore, 1, MidpointRounding.AwayFromZero));

        var indicators = new IndicatorTotals(
            RouboVeiculo: currentWindow.Sum(r => r.RouboVeiculo),
            RouboCelular: currentWindow.Sum(r => r.RouboCelular),
            RouboTranseunte: currentWindow.Sum(r => r.RouboTranseunte),
            RouboEmColetivo: currentWindow.Sum(r => r.RouboEmColetivo),
            RouboCarga: currentWindow.Sum(r => r.RouboCarga),
            RouboComercio: currentWindow.Sum(r => r.RouboComercio),
            FurtoCelular: currentWindow.Sum(r => r.FurtoCelular),
            Estelionato: currentWindow.Sum(r => r.Estelionato),
            SequestroRelampago: currentWindow.Sum(r => r.SequestroRelampago),
            TotalRoubos: currentWindow.Sum(r => r.TotalRoubos),
            TotalFurtos: currentWindow.Sum(r => r.TotalFurtos));

        var analyzedPeriod = $"{currentWindow[0].PeriodLabel} a {currentWindow[^1].PeriodLabel}";
        var factors = BuildExplanatoryFactors(profile, strategy, currentWindow, previousWindow.Count > 0, components);

        var assessment = new MunicipalityRiskAssessment(
            municipality,
            profile,
            currentWindow.Count,
            analyzedPeriod,
            riskScore,
            components,
            indicators,
            factors,
            strategy.GetPreventiveGuidance(riskScore.Level),
            HasRecords: true);

        return Result<MunicipalityRiskAssessment>.Success(assessment);
    }

    public Result<CorridorRiskAssessment> EvaluateCorridor(
        IReadOnlyList<MunicipalityRiskAssessment> segments)
    {
        if (segments is null || segments.Count == 0)
        {
            return Result<CorridorRiskAssessment>.Failure(
                DomainError.Validation("CORREDOR_VAZIO", "Não há trechos válidos para consolidar o corredor."));
        }

        var mostCritical = segments
            .OrderByDescending(s => s.Score.Value)
            .ThenByDescending(s => s.Components.StatePercentile)
            .First();

        var maxScore = segments.Max(s => s.Score.Value);
        var avgScore = segments.Average(s => s.Score.Value);
        var consolidated = (int)Math.Round(0.60 * maxScore + 0.40 * avgScore, MidpointRounding.AwayFromZero);
        var corridorScore = RiskScore.FromValue(consolidated);

        var recommendations = new List<string>
        {
            $"Trecho mais crítico do trajeto: {mostCritical.Municipality.Name} (score {mostCritical.Score.Value} — {mostCritical.Score.Level.ToApiString()})."
        };

        foreach (var tip in mostCritical.PreventiveGuidance.Take(2))
        {
            recommendations.Add(tip);
        }

        if (segments.Any(s => s.Components.LastMonthZScore >= AnomalyDetector.DefaultAnomalyThreshold))
        {
            var anomalousCities = string.Join(", ",
                segments.Where(s => s.Components.LastMonthZScore >= AnomalyDetector.DefaultAnomalyThreshold)
                    .Select(s => s.Municipality.Name)
                    .Distinct());
            recommendations.Add($"Atenção redobrada: alta estatística fora do padrão recente detectada em {anomalousCities}.");
        }

        return Result<CorridorRiskAssessment>.Success(new CorridorRiskAssessment(
            corridorScore,
            mostCritical,
            segments,
            recommendations));
    }

    private static double CalculatePercentile(
        int targetCode,
        double targetSum,
        IReadOnlyList<(int Code, double Sum)> statewideSums)
    {
        if (statewideSums.Count <= 1)
            return 50.0;

        var others = statewideSums.Where(x => x.Code != targetCode).ToList();
        var totalOthers = others.Count;
        if (totalOthers == 0)
            return 50.0;

        var countLess = others.Count(x => x.Sum < targetSum - 0.0001);
        var countEqual = others.Count(x => Math.Abs(x.Sum - targetSum) <= 0.0001);

        var percentile = ((countLess + 0.5 * countEqual) / totalOthers) * 100.0;
        return Math.Clamp(percentile, 0.0, 100.0);
    }

    private static IReadOnlyList<RiskFactor> BuildExplanatoryFactors(
        OperationalProfile profile,
        IRiskWeightStrategy strategy,
        IReadOnlyList<MonthlyCrimeRecord> currentWindow,
        bool hasPreviousWindow,
        RiskComponents components)
    {
        var factors = new List<RiskFactor>
        {
            new(
                "PERCENTIL_ESTADUAL",
                $"Município no percentil {components.StatePercentile.ToString("0.0", PtBr)} do estado para o perfil {profile.Value} nos últimos {currentWindow.Count} meses.")
        };

        if (hasPreviousWindow)
        {
            var sign = components.TrendPercentage > 0 ? "+" : string.Empty;
            var trendWord = components.TrendPercentage switch
            {
                >= 5.0 => "Alta",
                <= -5.0 => "Queda",
                _ => "Estabilidade"
            };

            factors.Add(new RiskFactor(
                "TENDENCIA_RECENTE",
                $"{trendWord} de {sign}{components.TrendPercentage.ToString("0.0", PtBr)}% no índice ponderado em relação aos {currentWindow.Count} meses anteriores."));
        }

        if (components.LastMonthZScore >= AnomalyDetector.DefaultAnomalyThreshold)
        {
            factors.Add(new RiskFactor(
                "ANOMALIA_ESTATISTICA",
                $"Último mês com anomalia estatística acima da média histórica de 24 meses (Z-score {components.LastMonthZScore.ToString("0.00", PtBr)})."));
        }

        var topContributor = strategy.WeightedIndicators
            .Select(ind => (
                ind.Label,
                Total: currentWindow.Sum(ind.Selector),
                Weighted: currentWindow.Sum(ind.Selector) * ind.Weight))
            .OrderByDescending(x => x.Weighted)
            .FirstOrDefault();

        if (topContributor.Total > 0)
        {
            factors.Add(new RiskFactor(
                "PRINCIPAL_INDICADOR",
                $"Principal vetor de exposição do perfil: {topContributor.Label} ({topContributor.Total.ToString("N0", PtBr)} ocorrências no período)."));
        }

        return factors;
    }
}
