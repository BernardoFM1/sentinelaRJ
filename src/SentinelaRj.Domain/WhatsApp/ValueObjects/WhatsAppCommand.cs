namespace SentinelaRj.Domain.WhatsApp.ValueObjects;

public enum WhatsAppCommandType
{
    Help,
    MunicipalityRisk,
    CorridorRisk,
    VerifyAlert
}

public sealed record ParsedWhatsAppCommand(
    WhatsAppCommandType Type,
    string? MunicipalityName = null,
    IReadOnlyList<string>? CorridorMunicipalities = null,
    string? Profile = null,
    string? AlertText = null);
