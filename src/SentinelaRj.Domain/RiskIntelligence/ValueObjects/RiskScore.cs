namespace SentinelaRj.Domain.RiskIntelligence.ValueObjects;

public sealed record RiskScore
{
    private RiskScore(int value, RiskLevel level)
    {
        Value = value;
        Level = level;
    }

    public int Value { get; }
    public RiskLevel Level { get; }

    public static RiskScore FromValue(int rawValue)
    {
        var clamped = Math.Clamp(rawValue, 0, 100);
        var level = clamped switch
        {
            <= 34 => RiskLevel.Baixo,
            <= 59 => RiskLevel.Moderado,
            <= 79 => RiskLevel.Alto,
            _ => RiskLevel.Critico
        };

        return new RiskScore(clamped, level);
    }
}
