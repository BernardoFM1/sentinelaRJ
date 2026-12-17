namespace SentinelaRj.Application.WhatsApp.Ports;

public interface IWhatsAppMessageDeduplicator
{
    bool TryMarkAsProcessed(string messageId);
}
