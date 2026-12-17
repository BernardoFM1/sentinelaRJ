using System.Text.RegularExpressions;
using SentinelaRj.Domain.AlertSentinel.ValueObjects;

namespace SentinelaRj.Domain.AlertSentinel.Services;

public static partial class UrlExtractor
{
    [GeneratedRegex(@"(?:https?://|www\.)[^\s<>""'\)\]]+|\b(?:bit\.ly|tinyurl\.com|t\.co|cutt\.ly|shorturl\.at|is\.gd|rebrand\.ly|rb\.gy|ow\.ly)/[^\s<>""'\)\]]+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex UrlRegex();

    public static IReadOnlyList<ExtractedUrl> Extract(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<ExtractedUrl>();

        var results = new List<ExtractedUrl>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in UrlRegex().Matches(text))
        {
            var raw = match.Value.TrimEnd('.', ',', ';', '!', '?', ':', ')', ']');
            if (string.IsNullOrWhiteSpace(raw) || !seen.Add(raw))
                continue;

            var candidate = raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? raw
                : $"https://{raw}";

            if (Uri.TryCreate(candidate, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host))
            {
                results.Add(new ExtractedUrl(raw, uri.Host.ToLowerInvariant()));
            }
        }

        return results;
    }
}
