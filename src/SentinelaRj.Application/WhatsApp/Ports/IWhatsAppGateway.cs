using SentinelaRj.Domain.Common;

namespace SentinelaRj.Application.WhatsApp.Ports;

public sealed record WhatsAppSendReceipt(
    string? ExternalMessageId,
    string Instance);

public sealed record WhatsAppBotSettings(
    bool AllowGroups = false,
    string DefaultInstance = "sentinela");

public interface IWhatsAppGateway
{
    bool IsEnabled { get; }

    Task<Result<WhatsAppSendReceipt>> SendTextAsync(
        string instanceName,
        string remoteJid,
        string message,
        CancellationToken cancellationToken = default);
}
