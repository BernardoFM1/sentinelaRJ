using SentinelaRj.Domain.AlertSentinel.ValueObjects;

namespace SentinelaRj.Domain.AlertSentinel.Services;

public interface IPiiScrubber
{
    SanitizedText Scrub(string rawText);
}
