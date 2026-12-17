using SentinelaRj.Domain.AlertSentinel.ValueObjects;

namespace SentinelaRj.Domain.AlertSentinel.Rules;

public interface IAlertRule
{
    IEnumerable<VerificationSignal> Evaluate(
        SanitizedText sanitizedText,
        IReadOnlyList<ExtractedUrl> extractedUrls);
}
