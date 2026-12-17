using SentinelaRj.Domain.AlertSentinel.ValueObjects;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.AlertSentinel.Rules;

public sealed class PanicLanguageRule : IAlertRule
{
    private static readonly string[] PanicTriggers =
    [
        "repassem",
        "repasse",
        "urgente",
        "compartilhe",
        "compartilhem",
        "divulguem",
        "um amigo da policia",
        "amigo da policia",
        "amigo policial",
        "toque de recolher",
        "arrastao geral",
        "arrastao agora",
        "audio vazado",
        "confirmado no grupo",
        "avise a familia",
        "nao saiam de casa",
        "estao fechando tudo"
    ];

    public IEnumerable<VerificationSignal> Evaluate(
        SanitizedText sanitizedText,
        IReadOnlyList<ExtractedUrl> extractedUrls)
    {
        var text = sanitizedText.Text;
        var normalized = TextNormalizer.Normalize(text);

        var matchedTriggers = PanicTriggers
            .Where(t => normalized.Contains(t, StringComparison.Ordinal))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var letters = text.Where(char.IsLetter).ToList();
        var upperRatio = letters.Count >= 20
            ? (double)letters.Count(char.IsUpper) / letters.Count
            : 0.0;
        var excessiveCaps = upperRatio >= 0.45;
        var excessiveExclamations = text.Contains("!!") || text.Count(c => c == '!') >= 3;

        if (matchedTriggers.Count == 0 && !excessiveCaps && !excessiveExclamations)
            yield break;

        var reasons = new List<string>();
        if (matchedTriggers.Count > 0)
            reasons.Add($"termos típicos de corrente/pânico ({string.Join(", ", matchedTriggers.Take(3))})");
        if (excessiveCaps)
            reasons.Add("excesso de caixa alta");
        if (excessiveExclamations)
            reasons.Add("uso excessivo de exclamações");

        yield return new VerificationSignal(
            Code: "LINGUAGEM_PANICO",
            Severity: SignalSeverity.Media,
            ConfidenceDelta: -25,
            Description: $"Uso de gatilhos de urgência/repasse associados a boatos: {string.Join("; ", reasons)}.");
    }
}
