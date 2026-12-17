namespace SentinelaRj.Domain.AlertSentinel.ValueObjects;

public sealed record AlertVerificationResult(
    AlertVerdict Verdict,
    int ReliabilityScore,
    SanitizedText SanitizedText,
    IReadOnlyList<VerificationSignal> Signals,
    IReadOnlyList<ExtractedUrl> ExtractedUrls);
