using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Services;

public sealed class AnomalyDetector
{
    public const double DefaultAnomalyThreshold = 1.5;

    public double CalculateZScore(IReadOnlyList<double> baselineSeries, double targetValue)
    {
        if (baselineSeries is null || baselineSeries.Count == 0)
            return 0.0;

        var mean = baselineSeries.Average();
        var variance = baselineSeries.Sum(v => Math.Pow(v - mean, 2)) / baselineSeries.Count;
        var stdDev = Math.Sqrt(variance);

        return (targetValue - mean) / Math.Max(stdDev, 0.001);
    }

    public IReadOnlyList<IndicatorTrendPoint> AnalyzeSeries(
        IReadOnlyList<(int Year, int Month, int Value)> orderedPoints,
        double anomalyThreshold = DefaultAnomalyThreshold)
    {
        if (orderedPoints is null || orderedPoints.Count == 0)
            return Array.Empty<IndicatorTrendPoint>();

        var values = orderedPoints.Select(p => (double)p.Value).ToList();
        var mean = values.Average();
        var variance = values.Sum(v => Math.Pow(v - mean, 2)) / values.Count;
        var stdDev = Math.Sqrt(variance);
        var denominator = Math.Max(stdDev, 0.001);

        var result = new List<IndicatorTrendPoint>(orderedPoints.Count);
        foreach (var point in orderedPoints)
        {
            var zScore = stdDev < 0.0001 && Math.Abs(point.Value - mean) < 0.0001
                ? 0.0
                : Math.Round((point.Value - mean) / denominator, 2, MidpointRounding.AwayFromZero);

            result.Add(new IndicatorTrendPoint(
                point.Year,
                point.Month,
                point.Value,
                zScore,
                zScore >= anomalyThreshold));
        }

        return result;
    }
}
