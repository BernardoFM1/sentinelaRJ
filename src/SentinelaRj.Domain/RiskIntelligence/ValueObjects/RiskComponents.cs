namespace SentinelaRj.Domain.RiskIntelligence.ValueObjects;

public sealed record RiskComponents(
    double StatePercentile,
    double TrendPercentage,
    double LastMonthZScore,
    double TrendScore,
    double AnomalyScore);
