namespace SentinelaRj.Domain.RiskIntelligence.ValueObjects;

public enum RiskLevel
{
    Baixo,
    Moderado,
    Alto,
    Critico
}

public static class RiskLevelExtensions
{
    public static string ToApiString(this RiskLevel level) => level switch
    {
        RiskLevel.Baixo => "BAIXO",
        RiskLevel.Moderado => "MODERADO",
        RiskLevel.Alto => "ALTO",
        RiskLevel.Critico => "CRITICO",
        _ => "MODERADO"
    };
}
