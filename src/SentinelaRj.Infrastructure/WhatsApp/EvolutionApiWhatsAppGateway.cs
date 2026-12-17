using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using SentinelaRj.Application.WhatsApp.Ports;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.Infrastructure.WhatsApp;

public sealed class EvolutionApiWhatsAppGateway : IWhatsAppGateway
{
    private const string WhatsAppUserSuffix = "@s.whatsapp.net";
    private const string WhatsAppLidSuffix = "@lid";

    private readonly HttpClient _httpClient;
    private readonly EvolutionApiOptions _options;
    private readonly ILogger<EvolutionApiWhatsAppGateway> _logger;

    public EvolutionApiWhatsAppGateway(
        HttpClient httpClient,
        EvolutionApiOptions options,
        ILogger<EvolutionApiWhatsAppGateway> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public bool IsEnabled => _options.Enabled;

    public async Task<Result<WhatsAppSendReceipt>> SendTextAsync(
        string instanceName,
        string remoteJid,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return Result<WhatsAppSendReceipt>.Failure(
                DomainError.ServiceUnavailable(
                    "EVOLUTION_API_INDISPONIVEL",
                    "A integração ativa com a Evolution API está desabilitada neste ambiente."));
        }

        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            return Result<WhatsAppSendReceipt>.Failure(
                DomainError.ServiceUnavailable(
                    "EVOLUTION_API_INDISPONIVEL",
                    "Endereço base da Evolution API não configurado."));
        }

        var targetInstance = string.IsNullOrWhiteSpace(instanceName)
            ? _options.Instance
            : instanceName.Trim();

        var recipient = NormalizeRecipient(remoteJid);
        if (string.IsNullOrWhiteSpace(recipient))
        {
            return Result<WhatsAppSendReceipt>.Failure(
                DomainError.Validation(
                    "DESTINATARIO_INVALIDO",
                    "Não foi possível identificar o destinatário da mensagem WhatsApp."));
        }

        var endpoint = $"{_options.BaseUrl.TrimEnd('/')}/message/sendText/{Uri.EscapeDataString(targetInstance)}";

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new EvolutionSendTextRequest(
                Number: recipient,
                Text: message,
                LinkPreview: false))
        };

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.TryAddWithoutValidation("apikey", _options.ApiKey);
        }

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                _logger.LogWarning(
                    "Falha ao enviar mensagem via Evolution API na instância {Instance}. HTTP {StatusCode}.",
                    targetInstance,
                    statusCode);

                return Result<WhatsAppSendReceipt>.Failure(
                    DomainError.ServiceUnavailable(
                        "EVOLUTION_API_INDISPONIVEL",
                        $"A Evolution API retornou erro HTTP {statusCode} ao tentar enviar a resposta."));
            }

            var externalId = await TryReadMessageIdAsync(response, cancellationToken);
            return Result<WhatsAppSendReceipt>.Success(new WhatsAppSendReceipt(externalId, targetInstance));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Timeout ao enviar mensagem via Evolution API na instância {Instance}.",
                targetInstance);

            return Result<WhatsAppSendReceipt>.Failure(
                DomainError.ServiceUnavailable(
                    "EVOLUTION_API_INDISPONIVEL",
                    "Tempo limite excedido ao comunicar com a Evolution API."));
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning(
                "Erro de rede ao comunicar com a Evolution API na instância {Instance}.",
                targetInstance);

            return Result<WhatsAppSendReceipt>.Failure(
                DomainError.ServiceUnavailable(
                    "EVOLUTION_API_INDISPONIVEL",
                    "Não foi possível conectar à Evolution API para enviar a resposta."));
        }
    }

    internal static string NormalizeRecipient(string? remoteJid)
    {
        if (string.IsNullOrWhiteSpace(remoteJid))
            return string.Empty;

        var trimmed = remoteJid.Trim();

        if (trimmed.EndsWith(WhatsAppLidSuffix, StringComparison.OrdinalIgnoreCase))
            return trimmed;

        if (trimmed.EndsWith(WhatsAppUserSuffix, StringComparison.OrdinalIgnoreCase))
        {
            var beforeAt = trimmed[..^WhatsAppUserSuffix.Length];
            var colonIdx = beforeAt.IndexOf(':');
            if (colonIdx >= 0)
                beforeAt = beforeAt[..colonIdx];

            return new string(beforeAt.Where(char.IsDigit).ToArray());
        }

        return trimmed;
    }

    private static async Task<string?> TryReadMessageIdAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return null;

            if (doc.RootElement.TryGetProperty("key", out var keyElement)
                && keyElement.ValueKind == JsonValueKind.Object
                && keyElement.TryGetProperty("id", out var keyId)
                && keyId.ValueKind == JsonValueKind.String)
            {
                return keyId.GetString();
            }

            if (doc.RootElement.TryGetProperty("id", out var rootId)
                && rootId.ValueKind == JsonValueKind.String)
            {
                return rootId.GetString();
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private sealed record EvolutionSendTextRequest(
        [property: JsonPropertyName("number")] string Number,
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("linkPreview")] bool LinkPreview);
}
