namespace SentinelaRj.Domain.AlertSentinel.ValueObjects;

public sealed record SanitizedText(
    string Text,
    bool PiiWasRemoved,
    IReadOnlyList<string> RemovedPiiTypes);
