using SentinelaRj.Domain.WhatsApp.ValueObjects;

namespace SentinelaRj.Domain.WhatsApp.Services;

public interface IWhatsAppCommandParser
{
    ParsedWhatsAppCommand Parse(string? text);
}
