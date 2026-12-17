using SentinelaRj.Domain.AlertSentinel.ValueObjects;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.AlertSentinel.Services;

public interface IAlertVerificationService
{
    Result<AlertVerificationResult> Verify(string rawText);
}
