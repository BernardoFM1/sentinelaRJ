namespace SentinelaRj.Domain.AlertSentinel.ValueObjects;

public enum SignalSeverity
{
    Info,
    Baixa,
    Media,
    Alta,
    Critica
}

public static class SignalSeverityExtensions
{
    public static string ToApiString(this SignalSeverity severity) => severity switch
    {
        SignalSeverity.Info => "INFO",
        SignalSeverity.Baixa => "BAIXA",
        SignalSeverity.Media => "MEDIA",
        SignalSeverity.Alta => "ALTA",
        SignalSeverity.Critica => "CRITICA",
        _ => "INFO"
    };
}

public sealed record VerificationSignal(
    string Code,
    SignalSeverity Severity,
    int ConfidenceDelta,
    string Description,
    bool IsPositiveOfficialSource = false,
    bool TriggersPhishingVerdict = false);
