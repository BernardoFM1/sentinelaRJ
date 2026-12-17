namespace SentinelaRj.Domain.Common;

public sealed record OfficialChannel(
    string Name,
    string Type,
    string? Url = null,
    string? Contact = null,
    string? Description = null);

public interface IOfficialChannelsProvider
{
    IReadOnlyList<OfficialChannel> GetRiskChannels();

    IReadOnlyList<OfficialChannel> GetAlertConfirmationChannels();

    IReadOnlyList<OfficialChannel> GetAllChannels();
}
