using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Strategies;

public interface IRiskWeightStrategy
{
    OperationalProfile Profile { get; }

    double CalculateMonthlyIndex(MonthlyCrimeRecord record);

    IReadOnlyList<(string Label, Func<MonthlyCrimeRecord, int> Selector, double Weight)> WeightedIndicators { get; }

    IReadOnlyList<string> GetPreventiveGuidance(RiskLevel level);
}
