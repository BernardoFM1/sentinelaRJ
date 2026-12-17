using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;
using SentinelaRj.Domain.WhatsApp.ValueObjects;

namespace SentinelaRj.Domain.WhatsApp.Services;

public sealed class WhatsAppCommandParser : IWhatsAppCommandParser
{
    public const string DefaultProfile = "entregador_moto";

    private static readonly HashSet<string> HelpKeywords = new(StringComparer.Ordinal)
    {
        "ajuda",
        "menu",
        "oi",
        "ola",
        "start",
        "/start",
        "/ajuda",
        "?"
    };

    private static readonly Dictionary<string, string> ProfileAliases = new(StringComparer.Ordinal)
    {
        ["moto"] = OperationalProfile.EntregadorMoto.Value,
        ["motoboy"] = OperationalProfile.EntregadorMoto.Value,
        ["entregador"] = OperationalProfile.EntregadorMoto.Value,
        ["entregador_moto"] = OperationalProfile.EntregadorMoto.Value,

        ["app"] = OperationalProfile.MotoristaApp.Value,
        ["motorista"] = OperationalProfile.MotoristaApp.Value,
        ["uber"] = OperationalProfile.MotoristaApp.Value,
        ["motorista_app"] = OperationalProfile.MotoristaApp.Value,

        ["carga"] = OperationalProfile.CargaComercio.Value,
        ["comercio"] = OperationalProfile.CargaComercio.Value,
        ["carga_comercio"] = OperationalProfile.CargaComercio.Value,

        ["pedestre"] = OperationalProfile.CidadaoPedestre.Value,
        ["cidadao"] = OperationalProfile.CidadaoPedestre.Value,
        ["cidadao_pedestre"] = OperationalProfile.CidadaoPedestre.Value
    };

    private static readonly string[] CorridorSeparators = ["->", ",", ";"];

    public ParsedWhatsAppCommand Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new ParsedWhatsAppCommand(WhatsAppCommandType.Help);

        var trimmed = text.Trim();
        var normalized = TextNormalizer.Normalize(trimmed);
        var normalizedWithoutPunctuation = normalized.TrimEnd('!', '.', '?');

        if (HelpKeywords.Contains(normalized)
            || (!string.IsNullOrEmpty(normalizedWithoutPunctuation)
                && HelpKeywords.Contains(normalizedWithoutPunctuation)))
        {
            return new ParsedWhatsAppCommand(WhatsAppCommandType.Help);
        }

        var (firstToken, remainder) = SplitFirstToken(trimmed);
        var normalizedCommand = TextNormalizer.Normalize(firstToken);

        if (normalizedCommand is "risco" or "/risco")
            return ParseMunicipalityRisk(remainder);

        if (normalizedCommand is "corredor" or "/corredor")
            return ParseCorridorRisk(remainder);

        if (normalizedCommand is "verificar" or "/verificar" or "checar" or "/checar")
            return new ParsedWhatsAppCommand(
                WhatsAppCommandType.VerifyAlert,
                AlertText: string.IsNullOrWhiteSpace(remainder) ? string.Empty : remainder.Trim());

        return new ParsedWhatsAppCommand(
            WhatsAppCommandType.VerifyAlert,
            AlertText: trimmed);
    }

    private static ParsedWhatsAppCommand ParseMunicipalityRisk(string remainder)
    {
        if (string.IsNullOrWhiteSpace(remainder))
        {
            return new ParsedWhatsAppCommand(
                WhatsAppCommandType.MunicipalityRisk,
                MunicipalityName: null,
                Profile: DefaultProfile);
        }

        var trimmed = remainder.Trim();

        // Support optional pipe syntax: "risco Duque de Caxias | moto"
        var pipeIdx = trimmed.LastIndexOf('|');
        if (pipeIdx >= 0)
        {
            var cityPart = trimmed[..pipeIdx].Trim();
            var profilePart = trimmed[(pipeIdx + 1)..].Trim();
            var resolvedProfile = ResolveProfileOrKeep(profilePart);

            return new ParsedWhatsAppCommand(
                WhatsAppCommandType.MunicipalityRisk,
                MunicipalityName: string.IsNullOrWhiteSpace(cityPart) ? null : cityPart,
                Profile: resolvedProfile);
        }

        var tokens = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length >= 2 && TryResolveProfileAlias(tokens[^1], out var aliasProfile))
        {
            var cityName = string.Join(' ', tokens[..^1]);
            return new ParsedWhatsAppCommand(
                WhatsAppCommandType.MunicipalityRisk,
                MunicipalityName: cityName,
                Profile: aliasProfile);
        }

        return new ParsedWhatsAppCommand(
            WhatsAppCommandType.MunicipalityRisk,
            MunicipalityName: trimmed,
            Profile: DefaultProfile);
    }

    private static ParsedWhatsAppCommand ParseCorridorRisk(string remainder)
    {
        if (string.IsNullOrWhiteSpace(remainder))
        {
            return new ParsedWhatsAppCommand(
                WhatsAppCommandType.CorridorRisk,
                CorridorMunicipalities: Array.Empty<string>(),
                Profile: DefaultProfile);
        }

        var trimmed = remainder.Trim();
        var citiesPart = trimmed;
        var profile = DefaultProfile;

        var pipeIdx = trimmed.LastIndexOf('|');
        if (pipeIdx >= 0)
        {
            citiesPart = trimmed[..pipeIdx].Trim();
            var rawProfile = trimmed[(pipeIdx + 1)..].Trim();
            profile = ResolveProfileOrKeep(rawProfile);
        }

        var cities = citiesPart
            .Split(CorridorSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .ToList();

        return new ParsedWhatsAppCommand(
            WhatsAppCommandType.CorridorRisk,
            CorridorMunicipalities: cities,
            Profile: profile);
    }

    private static string ResolveProfileOrKeep(string rawProfile)
    {
        if (string.IsNullOrWhiteSpace(rawProfile))
            return DefaultProfile;

        return TryResolveProfileAlias(rawProfile, out var resolved)
            ? resolved
            : rawProfile;
    }

    private static bool TryResolveProfileAlias(string token, out string resolvedProfile)
    {
        var key = TextNormalizer.Normalize(token).Replace(' ', '_').Replace('-', '_');
        return ProfileAliases.TryGetValue(key, out resolvedProfile!);
    }

    private static (string FirstToken, string Remainder) SplitFirstToken(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                return (text[..i], text[(i + 1)..].TrimStart());
            }
        }

        return (text, string.Empty);
    }
}
