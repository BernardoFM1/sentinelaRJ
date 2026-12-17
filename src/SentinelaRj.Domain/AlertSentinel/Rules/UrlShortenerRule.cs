using SentinelaRj.Domain.AlertSentinel.ValueObjects;

namespace SentinelaRj.Domain.AlertSentinel.Rules;

public sealed class UrlShortenerRule : IAlertRule
{
    public static readonly IReadOnlySet<string> ShortenerHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "bit.ly",
        "tinyurl.com",
        "t.co",
        "cutt.ly",
        "shorturl.at",
        "is.gd",
        "rebrand.ly",
        "rb.gy",
        "ow.ly"
    };

    public static bool IsShortenerHost(string host) =>
        ShortenerHosts.Contains(host) || ShortenerHosts.Any(s => host.EndsWith($".{s}", StringComparison.OrdinalIgnoreCase));

    public IEnumerable<VerificationSignal> Evaluate(
        SanitizedText sanitizedText,
        IReadOnlyList<ExtractedUrl> extractedUrls)
    {
        var shorteners = extractedUrls
            .Where(u => IsShortenerHost(u.Host))
            .Select(u => u.Host)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (shorteners.Count == 0)
            yield break;

        yield return new VerificationSignal(
            Code: "URL_ENCURTADA",
            Severity: SignalSeverity.Alta,
            ConfidenceDelta: -25,
            Description: $"Link encurtado detectado ({string.Join(", ", shorteners)}), o que oculta o destino real e impede confirmar se o site é oficial.");
    }
}
