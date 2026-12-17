using System.Text.Json.Serialization;

namespace SentinelaRj.Application.WhatsApp.DTOs;

/// <summary>
/// Payload oficial da Evolution API v2 (evento messages.upsert).
/// Campos de identificação pessoal como pushName não são mapeados nem expostos (LGPD).
/// </summary>
public sealed record EvolutionWebhookPayload
{
    [JsonPropertyName("event")]
    public string? Event { get; init; }

    [JsonPropertyName("instance")]
    public string? Instance { get; init; }

    [JsonPropertyName("data")]
    public EvolutionMessageData? Data { get; init; }
}

public sealed record EvolutionMessageData
{
    [JsonPropertyName("key")]
    public EvolutionMessageKey? Key { get; init; }

    [JsonPropertyName("message")]
    public EvolutionMessageContent? Message { get; init; }

    [JsonPropertyName("messageType")]
    public string? MessageType { get; init; }
}

public sealed record EvolutionMessageKey
{
    [JsonPropertyName("remoteJid")]
    public string? RemoteJid { get; init; }

    [JsonPropertyName("fromMe")]
    public bool FromMe { get; init; }

    [JsonPropertyName("id")]
    public string? Id { get; init; }
}

public sealed record EvolutionMessageContent
{
    [JsonPropertyName("conversation")]
    public string? Conversation { get; init; }

    [JsonPropertyName("extendedTextMessage")]
    public EvolutionExtendedTextMessage? ExtendedTextMessage { get; init; }

    [JsonPropertyName("imageMessage")]
    public EvolutionMediaMessage? ImageMessage { get; init; }

    [JsonPropertyName("videoMessage")]
    public EvolutionMediaMessage? VideoMessage { get; init; }
}

public sealed record EvolutionExtendedTextMessage
{
    [JsonPropertyName("text")]
    public string? Text { get; init; }
}

public sealed record EvolutionMediaMessage
{
    [JsonPropertyName("caption")]
    public string? Caption { get; init; }
}

/// <summary>
/// Resposta sanitizada do webhook WhatsApp (LGPD: nunca contém remoteJid, pushName ou PII bruto).
/// </summary>
public sealed record WhatsAppWebhookResponse(
    bool Processado,
    bool Ignorado,
    string? Motivo,
    string ModoEntrega,
    string? Comando,
    string? TextoHigienizado,
    bool PiiRemovido,
    IReadOnlyList<string> TiposPiiRemovidos,
    string? RespostaFormatada,
    string? Instancia,
    string? MensagemIdEnviada);

/// <summary>
/// Diagnóstico seguro da integração Evolution API (sem expor segredos ou chaves).
/// </summary>
public sealed record WhatsAppStatusResponse(
    bool IntegracaoEvolutionAtiva,
    string ModoAtual,
    string InstanciaConfigurada,
    bool GruposPermitidos,
    bool WebhookSecretConfigurado,
    string EndpointWebhook,
    IReadOnlyList<string> ComandosSuportados);
