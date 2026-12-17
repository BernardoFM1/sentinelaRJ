using SentinelaRj.Domain.AlertSentinel.ValueObjects;

namespace SentinelaRj.Domain.AlertSentinel.Rules;

public sealed class OfficialDomainRule : IAlertRule
{
    private static readonly string[] OfficialDomainSuffixes =
    [
        ".rj.gov.br",
        ".gov.br",
        "disquedenuncia.org.br"
    ];

    public static bool IsOfficialHost(string host)
    {
        var normalized = host.Trim().ToLowerInvariant();
        foreach (var suffix in OfficialDomainSuffixes)
        {
            if (suffix.StartsWith('.'))
            {
                if (normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                    || normalized.Equals(suffix[1..], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            else if (normalized.Equals(suffix, StringComparison.OrdinalIgnoreCase)
                     || normalized.EndsWith($".{suffix}", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public IEnumerable<VerificationSignal> Evaluate(
        SanitizedText sanitizedText,
        IReadOnlyList<ExtractedUrl> extractedUrls)
    {
        if (extractedUrls.Count == 0)
            yield break;

        var officialHosts = extractedUrls
            .Where(u => IsOfficialHost(u.Host))
            .Select(u => u.Host)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var externalNonOfficialHosts = extractedUrls
            .Where(u => !IsOfficialHost(u.Host) && !UrlShortenerRule.IsShortenerHost(u.Host))
            .Select(u => u.Host)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (officialHosts.Count > 0)
        {
            yield return new VerificationSignal(
                Code: "DOMINIO_OFICIAL_IDENTIFICADO",
                Severity: SignalSeverity.Info,
                ConfidenceDelta: 30,
                Description: $"Link aponta para domínio oficial verificado ({string.Join(", ", officialHosts)}).",
                IsPositiveOfficialSource: true);
        }

        if (externalNonOfficialHosts.Count > 0)
        {
            yield return new VerificationSignal(
                Code: "DOMINIO_NAO_OFICIAL",
                Severity: SignalSeverity.Media,
                ConfidenceDelta: -25,
                Description: $"Link aponta para domínio externo fora da lista oficial .gov.br/.rj.gov.br ({string.Join(", ", externalNonOfficialHosts)}).");
        }
    }
}
