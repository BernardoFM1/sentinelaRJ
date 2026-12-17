using SentinelaRj.Application.AlertSentinel.Commands;
using SentinelaRj.Application.AlertSentinel.DTOs;
using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Application.RiskIntelligence.Queries;
using SentinelaRj.Application.WhatsApp.DTOs;
using SentinelaRj.Application.WhatsApp.Ports;
using SentinelaRj.Application.WhatsApp.Services;
using SentinelaRj.Domain.AlertSentinel.Services;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.WhatsApp.Services;
using SentinelaRj.Domain.WhatsApp.ValueObjects;

namespace SentinelaRj.Application.WhatsApp.Commands;

public sealed class ProcessEvolutionWebhookHandler
{
    private const string MessagesUpsertEvent = "messages.upsert";
    private const string StatusBroadcastJid = "status@broadcast";
    private const string GroupJidSuffix = "@g.us";

    private readonly IWhatsAppCommandParser _commandParser;
    private readonly IWhatsAppMessageDeduplicator _deduplicator;
    private readonly IWhatsAppGateway _gateway;
    private readonly IPiiScrubber _piiScrubber;
    private readonly WhatsAppReplyFormatter _replyFormatter;
    private readonly EvaluateMunicipalityRiskHandler _municipalityRiskHandler;
    private readonly EvaluateCorridorRiskHandler _corridorRiskHandler;
    private readonly VerifyAlertHandler _verifyAlertHandler;
    private readonly WhatsAppBotSettings _settings;

    public ProcessEvolutionWebhookHandler(
        IWhatsAppCommandParser commandParser,
        IWhatsAppMessageDeduplicator deduplicator,
        IWhatsAppGateway gateway,
        IPiiScrubber piiScrubber,
        WhatsAppReplyFormatter replyFormatter,
        EvaluateMunicipalityRiskHandler municipalityRiskHandler,
        EvaluateCorridorRiskHandler corridorRiskHandler,
        VerifyAlertHandler verifyAlertHandler,
        WhatsAppBotSettings? settings = null)
    {
        _commandParser = commandParser ?? throw new ArgumentNullException(nameof(commandParser));
        _deduplicator = deduplicator ?? throw new ArgumentNullException(nameof(deduplicator));
        _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
        _piiScrubber = piiScrubber ?? throw new ArgumentNullException(nameof(piiScrubber));
        _replyFormatter = replyFormatter ?? throw new ArgumentNullException(nameof(replyFormatter));
        _municipalityRiskHandler = municipalityRiskHandler ?? throw new ArgumentNullException(nameof(municipalityRiskHandler));
        _corridorRiskHandler = corridorRiskHandler ?? throw new ArgumentNullException(nameof(corridorRiskHandler));
        _verifyAlertHandler = verifyAlertHandler ?? throw new ArgumentNullException(nameof(verifyAlertHandler));
        _settings = settings ?? new WhatsAppBotSettings();
    }

    public async Task<Result<WhatsAppWebhookResponse>> HandleAsync(
        EvolutionWebhookPayload? payload,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        if (payload is null)
        {
            return Result<WhatsAppWebhookResponse>.Failure(
                DomainError.Validation("PAYLOAD_OBRIGATORIO", "Informe o payload JSON do webhook da Evolution API v2."));
        }

        var instanceName = !string.IsNullOrWhiteSpace(payload.Instance)
            ? payload.Instance.Trim()
            : _settings.DefaultInstance;

        if (!string.Equals(payload.Event?.Trim(), MessagesUpsertEvent, StringComparison.OrdinalIgnoreCase))
            return Ignored("EVENTO_IGNORADO", instanceName);

        var key = payload.Data?.Key;
        if (key is null)
            return Ignored("MENSAGEM_SEM_CHAVE", instanceName);

        if (key.FromMe)
            return Ignored("MENSAGEM_PROPRIA_IGNORADA", instanceName);

        var remoteJid = key.RemoteJid?.Trim() ?? string.Empty;

        if (string.Equals(remoteJid, StatusBroadcastJid, StringComparison.OrdinalIgnoreCase))
            return Ignored("STATUS_BROADCAST_IGNORADO", instanceName);

        if (remoteJid.EndsWith(GroupJidSuffix, StringComparison.OrdinalIgnoreCase) && !_settings.AllowGroups)
            return Ignored("GRUPO_NAO_PERMITIDO", instanceName);

        var messageId = key.Id?.Trim();
        if (!string.IsNullOrWhiteSpace(messageId) && !_deduplicator.TryMarkAsProcessed(messageId))
            return Ignored("MENSAGEM_DUPLICADA", instanceName);

        var extractedText = ExtractText(payload.Data?.Message);
        if (string.IsNullOrWhiteSpace(extractedText))
        {
            if (payload.Data?.Message is null)
                return Ignored("MENSAGEM_SEM_CONTEUDO", instanceName);

            return await DeliverReplyAsync(
                instanceName: instanceName,
                remoteJid: remoteJid,
                commandName: "midia_sem_texto",
                sanitizedText: string.Empty,
                piiRemoved: false,
                removedPiiTypes: Array.Empty<string>(),
                replyText: _replyFormatter.FormatUnsupportedMedia(),
                dryRun: dryRun,
                cancellationToken: cancellationToken);
        }

        // Scrub PII immediately so no raw PII ever reaches logs, responses or error details.
        var scrubbed = _piiScrubber.Scrub(extractedText);
        var rawParsed = _commandParser.Parse(extractedText);
        var sanitizedParsed = _commandParser.Parse(scrubbed.Text);

        string commandName;
        string replyText;
        var finalSanitizedText = scrubbed.Text;
        var piiRemoved = scrubbed.PiiWasRemoved;
        var removedPiiTypes = scrubbed.RemovedPiiTypes;

        switch (rawParsed.Type)
        {
            case WhatsAppCommandType.Help:
                commandName = "ajuda";
                replyText = _replyFormatter.FormatHelp();
                break;

            case WhatsAppCommandType.MunicipalityRisk:
                commandName = "risco";
                var muniResult = await _municipalityRiskHandler.HandleAsync(
                    sanitizedParsed.MunicipalityName,
                    sanitizedParsed.Profile ?? WhatsAppCommandParser.DefaultProfile,
                    windowMonths: null,
                    cancellationToken);

                if (muniResult.IsFailure)
                {
                    if (muniResult.Error!.Type == DomainErrorType.ServiceUnavailable)
                        return Result<WhatsAppWebhookResponse>.Failure(muniResult.Error);

                    replyText = _replyFormatter.FormatError(muniResult.Error);
                }
                else
                {
                    replyText = _replyFormatter.FormatMunicipalityRisk(muniResult.Value);
                }
                break;

            case WhatsAppCommandType.CorridorRisk:
                commandName = "corredor";
                var corridorRequest = new EvaluateCorridorRequest(
                    Municipios: sanitizedParsed.CorridorMunicipalities,
                    Perfil: sanitizedParsed.Profile ?? WhatsAppCommandParser.DefaultProfile);

                var corridorResult = await _corridorRiskHandler.HandleAsync(corridorRequest, cancellationToken);
                if (corridorResult.IsFailure)
                {
                    if (corridorResult.Error!.Type == DomainErrorType.ServiceUnavailable)
                        return Result<WhatsAppWebhookResponse>.Failure(corridorResult.Error);

                    replyText = _replyFormatter.FormatError(corridorResult.Error);
                }
                else
                {
                    replyText = _replyFormatter.FormatCorridorRisk(corridorResult.Value);
                }
                break;

            case WhatsAppCommandType.VerifyAlert:
            default:
                commandName = "verificar";
                var alertInput = rawParsed.AlertText;
                var alertResult = await _verifyAlertHandler.HandleAsync(
                    new VerifyAlertRequest(alertInput),
                    cancellationToken);

                if (alertResult.IsFailure)
                {
                    if (alertResult.Error!.Type == DomainErrorType.ServiceUnavailable)
                        return Result<WhatsAppWebhookResponse>.Failure(alertResult.Error);

                    replyText = _replyFormatter.FormatError(alertResult.Error);
                }
                else
                {
                    var verified = alertResult.Value;
                    finalSanitizedText = verified.TextoHigienizado;
                    piiRemoved = verified.PiiRemovido || scrubbed.PiiWasRemoved;
                    removedPiiTypes = verified.TiposPiiRemovidos.Count > 0
                        ? verified.TiposPiiRemovidos
                        : scrubbed.RemovedPiiTypes;
                    replyText = _replyFormatter.FormatVerifyAlert(verified);
                }
                break;
        }

        return await DeliverReplyAsync(
            instanceName: instanceName,
            remoteJid: remoteJid,
            commandName: commandName,
            sanitizedText: finalSanitizedText,
            piiRemoved: piiRemoved,
            removedPiiTypes: removedPiiTypes,
            replyText: replyText,
            dryRun: dryRun,
            cancellationToken: cancellationToken);
    }

    private async Task<Result<WhatsAppWebhookResponse>> DeliverReplyAsync(
        string instanceName,
        string remoteJid,
        string commandName,
        string sanitizedText,
        bool piiRemoved,
        IReadOnlyList<string> removedPiiTypes,
        string replyText,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        if (!dryRun && _gateway.IsEnabled)
        {
            if (string.IsNullOrWhiteSpace(remoteJid))
            {
                return Result<WhatsAppWebhookResponse>.Failure(
                    DomainError.Validation(
                        "DESTINATARIO_OBRIGATORIO",
                        "O campo data.key.remoteJid é obrigatório para envio real pela Evolution API."));
            }

            var sendResult = await _gateway.SendTextAsync(
                instanceName,
                remoteJid,
                replyText,
                cancellationToken);

            if (sendResult.IsFailure)
                return Result<WhatsAppWebhookResponse>.Failure(sendResult.Error!);

            return Result<WhatsAppWebhookResponse>.Success(new WhatsAppWebhookResponse(
                Processado: true,
                Ignorado: false,
                Motivo: null,
                ModoEntrega: "sent",
                Comando: commandName,
                TextoHigienizado: sanitizedText,
                PiiRemovido: piiRemoved,
                TiposPiiRemovidos: removedPiiTypes,
                RespostaFormatada: replyText,
                Instancia: sendResult.Value.Instance,
                MensagemIdEnviada: sendResult.Value.ExternalMessageId));
        }

        var reason = dryRun ? "MODO_DRY_RUN" : "EVOLUTION_DESATIVADA_MODO_SIMULADO";
        return Result<WhatsAppWebhookResponse>.Success(new WhatsAppWebhookResponse(
            Processado: true,
            Ignorado: false,
            Motivo: reason,
            ModoEntrega: "simulated",
            Comando: commandName,
            TextoHigienizado: sanitizedText,
            PiiRemovido: piiRemoved,
            TiposPiiRemovidos: removedPiiTypes,
            RespostaFormatada: replyText,
            Instancia: instanceName,
            MensagemIdEnviada: null));
    }

    private static Result<WhatsAppWebhookResponse> Ignored(string reason, string instanceName) =>
        Result<WhatsAppWebhookResponse>.Success(new WhatsAppWebhookResponse(
            Processado: false,
            Ignorado: true,
            Motivo: reason,
            ModoEntrega: "ignored",
            Comando: null,
            TextoHigienizado: null,
            PiiRemovido: false,
            TiposPiiRemovidos: Array.Empty<string>(),
            RespostaFormatada: null,
            Instancia: instanceName,
            MensagemIdEnviada: null));

    private static string? ExtractText(EvolutionMessageContent? message)
    {
        if (message is null)
            return null;

        if (!string.IsNullOrWhiteSpace(message.Conversation))
            return message.Conversation;

        if (!string.IsNullOrWhiteSpace(message.ExtendedTextMessage?.Text))
            return message.ExtendedTextMessage.Text;

        if (!string.IsNullOrWhiteSpace(message.ImageMessage?.Caption))
            return message.ImageMessage.Caption;

        if (!string.IsNullOrWhiteSpace(message.VideoMessage?.Caption))
            return message.VideoMessage.Caption;

        return null;
    }
}
