using System.Text.Json;
using SentinelaRj.Application.AlertSentinel.Commands;
using SentinelaRj.Application.RiskIntelligence.Queries;
using SentinelaRj.Application.WhatsApp.Commands;
using SentinelaRj.Application.WhatsApp.DTOs;
using SentinelaRj.Application.WhatsApp.Ports;
using SentinelaRj.Application.WhatsApp.Services;
using SentinelaRj.Domain.AlertSentinel.Rules;
using SentinelaRj.Domain.AlertSentinel.Services;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.Repositories;
using SentinelaRj.Domain.RiskIntelligence.Services;
using SentinelaRj.Domain.RiskIntelligence.Strategies;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;
using SentinelaRj.Domain.WhatsApp.Services;

namespace SentinelaRj.UnitTests;

public sealed class ProcessEvolutionWebhookHandlerTests
{
    [Fact]
    public async Task HandleAsync_EventoDiferenteDeMessagesUpsert_DeveIgnorarSemChamarGateway()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: true);
        var handler = CreateHandler(gateway);
        var payload = new EvolutionWebhookPayload
        {
            Event = "connection.update",
            Instance = "sentinela",
            Data = new EvolutionMessageData
            {
                Key = new EvolutionMessageKey { RemoteJid = "5521999990000@s.whatsapp.net", FromMe = false, Id = "EVT-1" },
                Message = new EvolutionMessageContent { Conversation = "ajuda" }
            }
        };

        var result = await handler.HandleAsync(payload);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Ignorado);
        Assert.False(result.Value.Processado);
        Assert.Equal("ignored", result.Value.ModoEntrega);
        Assert.Equal(0, gateway.SendCalls);
    }

    [Fact]
    public async Task HandleAsync_MensagemPropriaFromMeTrue_DeveIgnorarAntiLoop()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: true);
        var handler = CreateHandler(gateway);
        var payload = BuildPayload("ajuda", fromMe: true, messageId: "SELF-1");

        var result = await handler.HandleAsync(payload);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Ignorado);
        Assert.Equal("MENSAGEM_PROPRIA_IGNORADA", result.Value.Motivo);
        Assert.Equal(0, gateway.SendCalls);
    }

    [Fact]
    public async Task HandleAsync_MensagemDeGrupoComAllowGroupsFalse_DeveIgnorar()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: true);
        var handler = CreateHandler(gateway, allowGroups: false);
        var payload = BuildPayload("ajuda", remoteJid: "120363000000000000@g.us", messageId: "GRP-1");

        var result = await handler.HandleAsync(payload);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Ignorado);
        Assert.Equal("GRUPO_NAO_PERMITIDO", result.Value.Motivo);
        Assert.Equal(0, gateway.SendCalls);
    }

    [Fact]
    public async Task HandleAsync_StatusBroadcast_DeveIgnorar()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: true);
        var handler = CreateHandler(gateway);
        var payload = BuildPayload("ajuda", remoteJid: "status@broadcast", messageId: "STAT-1");

        var result = await handler.HandleAsync(payload);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Ignorado);
        Assert.Equal("STATUS_BROADCAST_IGNORADO", result.Value.Motivo);
        Assert.Equal(0, gateway.SendCalls);
    }

    [Fact]
    public async Task HandleAsync_MessageIdDuplicado_DeveProcessarApenasPrimeiraVez()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: false);
        var handler = CreateHandler(gateway);
        var payload = BuildPayload("ajuda", messageId: "DUP-123");

        var first = await handler.HandleAsync(payload);
        var second = await handler.HandleAsync(payload);

        Assert.True(first.IsSuccess);
        Assert.True(first.Value.Processado);
        Assert.False(first.Value.Ignorado);

        Assert.True(second.IsSuccess);
        Assert.False(second.Value.Processado);
        Assert.True(second.Value.Ignorado);
        Assert.Equal("MENSAGEM_DUPLICADA", second.Value.Motivo);
    }

    [Fact]
    public async Task HandleAsync_ExtraiTextoDeConversationExtendedTextImageEVideoCaption()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: false);
        var handler = CreateHandler(gateway);

        var r1 = await handler.HandleAsync(new EvolutionWebhookPayload
        {
            Event = "messages.upsert",
            Instance = "sentinela",
            Data = new EvolutionMessageData
            {
                Key = new EvolutionMessageKey { RemoteJid = "5521999990001@s.whatsapp.net", Id = "TXT-1" },
                Message = new EvolutionMessageContent { Conversation = "risco Duque de Caxias moto" }
            }
        });

        var r2 = await handler.HandleAsync(new EvolutionWebhookPayload
        {
            Event = "messages.upsert",
            Instance = "sentinela",
            Data = new EvolutionMessageData
            {
                Key = new EvolutionMessageKey { RemoteJid = "5521999990001@s.whatsapp.net", Id = "TXT-2" },
                Message = new EvolutionMessageContent
                {
                    ExtendedTextMessage = new EvolutionExtendedTextMessage { Text = "ajuda" }
                }
            }
        });

        var r3 = await handler.HandleAsync(new EvolutionWebhookPayload
        {
            Event = "messages.upsert",
            Instance = "sentinela",
            Data = new EvolutionMessageData
            {
                Key = new EvolutionMessageKey { RemoteJid = "5521999990001@s.whatsapp.net", Id = "TXT-3" },
                Message = new EvolutionMessageContent
                {
                    ImageMessage = new EvolutionMediaMessage { Caption = "risco Duque de Caxias app" }
                }
            }
        });

        var r4 = await handler.HandleAsync(new EvolutionWebhookPayload
        {
            Event = "messages.upsert",
            Instance = "sentinela",
            Data = new EvolutionMessageData
            {
                Key = new EvolutionMessageKey { RemoteJid = "5521999990001@s.whatsapp.net", Id = "TXT-4" },
                Message = new EvolutionMessageContent
                {
                    VideoMessage = new EvolutionMediaMessage { Caption = "ajuda" }
                }
            }
        });

        Assert.True(r1.IsSuccess && r1.Value.Comando == "risco" && r1.Value.RespostaFormatada!.Contains("Duque de Caxias"));
        Assert.True(r2.IsSuccess && r2.Value.Comando == "ajuda");
        Assert.True(r3.IsSuccess && r3.Value.Comando == "risco" && r3.Value.RespostaFormatada!.Contains("Duque de Caxias"));
        Assert.True(r4.IsSuccess && r4.Value.Comando == "ajuda");
    }

    [Fact]
    public async Task HandleAsync_MidiaSemTexto_DeveResponderComOrientacaoAmigavel()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: false);
        var handler = CreateHandler(gateway);
        var payload = new EvolutionWebhookPayload
        {
            Event = "messages.upsert",
            Instance = "sentinela",
            Data = new EvolutionMessageData
            {
                Key = new EvolutionMessageKey { RemoteJid = "5521999990001@s.whatsapp.net", Id = "MEDIA-1" },
                Message = new EvolutionMessageContent { ImageMessage = new EvolutionMediaMessage { Caption = null } }
            }
        };

        var result = await handler.HandleAsync(payload);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Processado);
        Assert.Equal("midia_sem_texto", result.Value.Comando);
        Assert.Contains("legenda", result.Value.RespostaFormatada, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HandleAsync_BoatoComPii_DeveMascararPiiENuncaVazarRemoteJidNaResposta()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: false);
        var handler = CreateHandler(gateway);
        const string secretPhoneJid = "5521988887777@s.whatsapp.net";
        var payload = BuildPayload(
            "URGENTE REPASSEM!! Arrastão em Duque de Caxias, veja http://bit.ly/alerta-rj e confirme CPF 123.456.789-01 ou telefone (21) 99876-5432 via Pix",
            remoteJid: secretPhoneJid,
            messageId: "PII-1");

        var result = await handler.HandleAsync(payload);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.PiiRemovido);
        Assert.Contains("CPF", result.Value.TiposPiiRemovidos);
        Assert.Contains("[CPF_REMOVIDO]", result.Value.TextoHigienizado);
        Assert.DoesNotContain("123.456.789-01", result.Value.TextoHigienizado);

        var serialized = JsonSerializer.Serialize(result.Value);
        Assert.DoesNotContain("5521988887777", serialized);
        Assert.DoesNotContain("remoteJid", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pushName", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("123.456.789-01", serialized);
    }

    [Fact]
    public async Task HandleAsync_MunicipioInexistente_DeveResponderExplicitamenteSemScoreZero()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: false);
        var handler = CreateHandler(gateway);
        var payload = BuildPayload("risco Atlantis moto", messageId: "NOTFOUND-1");

        var result = await handler.HandleAsync(payload);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Processado);
        Assert.Contains("não encontrado", result.Value.RespostaFormatada, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Score: 0/100", result.Value.RespostaFormatada, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HandleAsync_QuandoGatewayAtivoFalha_DeveRetornarServiceUnavailable503()
    {
        var gateway = new FakeWhatsAppGateway(
            isEnabled: true,
            forcedFailure: DomainError.ServiceUnavailable("EVOLUTION_API_INDISPONIVEL", "Evolution offline"));
        var handler = CreateHandler(gateway);
        var payload = BuildPayload("ajuda", messageId: "ERR-503");

        var result = await handler.HandleAsync(payload, dryRun: false);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.ServiceUnavailable, result.Error!.Type);
        Assert.Equal("EVOLUTION_API_INDISPONIVEL", result.Error.Code);
        Assert.Equal(1, gateway.SendCalls);
    }

    [Fact]
    public async Task HandleAsync_ComDryRunTrueMesmoComGatewayAtivo_NaoDeveChamarGateway()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: true);
        var handler = CreateHandler(gateway);
        var payload = BuildPayload("risco Duque de Caxias moto", messageId: "DRY-1");

        var result = await handler.HandleAsync(payload, dryRun: true);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Processado);
        Assert.Equal("simulated", result.Value.ModoEntrega);
        Assert.Equal(0, gateway.SendCalls);
    }

    [Fact]
    public async Task HandleAsync_ComGatewayAtivoEDryRunFalse_DeveEnviarERetornarModoSent()
    {
        var gateway = new FakeWhatsAppGateway(isEnabled: true);
        var handler = CreateHandler(gateway);
        var payload = BuildPayload("ajuda", messageId: "LIVE-1");

        var result = await handler.HandleAsync(payload, dryRun: false);

        Assert.True(result.IsSuccess);
        Assert.Equal("sent", result.Value.ModoEntrega);
        Assert.Equal("EVO-MSG-999", result.Value.MensagemIdEnviada);
        Assert.Equal(1, gateway.SendCalls);
    }

    private static EvolutionWebhookPayload BuildPayload(
        string text,
        string remoteJid = "5521999990000@s.whatsapp.net",
        bool fromMe = false,
        string messageId = "MSG-1") =>
        new()
        {
            Event = "messages.upsert",
            Instance = "sentinela",
            Data = new EvolutionMessageData
            {
                Key = new EvolutionMessageKey
                {
                    RemoteJid = remoteJid,
                    FromMe = fromMe,
                    Id = messageId
                },
                Message = new EvolutionMessageContent
                {
                    Conversation = text
                }
            }
        };

    private static ProcessEvolutionWebhookHandler CreateHandler(
        IWhatsAppGateway gateway,
        bool allowGroups = false)
    {
        var repo = new InMemoryCrimeRepository();
        var scoring = new RiskScoringService(
            [
                new EntregadorMotoStrategy(),
                new MotoristaAppStrategy(),
                new CargaComercioStrategy(),
                new CidadaoPedestreStrategy()
            ],
            new AnomalyDetector());
        var channels = new StubChannelsProvider();
        var muniHandler = new EvaluateMunicipalityRiskHandler(repo, scoring, channels);
        var corridorHandler = new EvaluateCorridorRiskHandler(repo, scoring, channels);
        var scrubber = new PiiScrubber();
        var alertService = new AlertVerificationService(
            scrubber,
            [
                new OfficialDomainRule(),
                new UrlShortenerRule(),
                new PhishingPaymentRule(),
                new PanicLanguageRule(),
                new MissingMetadataRule()
            ]);
        var verifyHandler = new VerifyAlertHandler(alertService, repo, muniHandler, channels);

        return new ProcessEvolutionWebhookHandler(
            new WhatsAppCommandParser(),
            new InMemoryDeduplicatorStub(),
            gateway,
            scrubber,
            new WhatsAppReplyFormatter(),
            muniHandler,
            corridorHandler,
            verifyHandler,
            new WhatsAppBotSettings(AllowGroups: allowGroups, DefaultInstance: "sentinela"));
    }

    private sealed class FakeWhatsAppGateway : IWhatsAppGateway
    {
        private readonly DomainError? _forcedFailure;

        public FakeWhatsAppGateway(bool isEnabled, DomainError? forcedFailure = null)
        {
            IsEnabled = isEnabled;
            _forcedFailure = forcedFailure;
        }

        public bool IsEnabled { get; }
        public int SendCalls { get; private set; }

        public Task<Result<WhatsAppSendReceipt>> SendTextAsync(
            string instanceName,
            string remoteJid,
            string message,
            CancellationToken cancellationToken = default)
        {
            SendCalls++;
            if (_forcedFailure is not null)
                return Task.FromResult(Result<WhatsAppSendReceipt>.Failure(_forcedFailure));

            return Task.FromResult(Result<WhatsAppSendReceipt>.Success(
                new WhatsAppSendReceipt("EVO-MSG-999", instanceName)));
        }
    }

    private sealed class InMemoryDeduplicatorStub : IWhatsAppMessageDeduplicator
    {
        private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
        public bool TryMarkAsProcessed(string messageId) => _seen.Add(messageId);
    }

    private sealed class StubChannelsProvider : IOfficialChannelsProvider
    {
        private static readonly IReadOnlyList<OfficialChannel> Channels =
        [
            new("Delegacia Online PCERJ", "Registro", "https://delegaciaonline.pcivil.rj.gov.br/")
        ];

        public IReadOnlyList<OfficialChannel> GetRiskChannels() => Channels;
        public IReadOnlyList<OfficialChannel> GetAlertConfirmationChannels() => Channels;
        public IReadOnlyList<OfficialChannel> GetAllChannels() => Channels;
    }

    private sealed class InMemoryCrimeRepository : ICrimeStatisticsRepository
    {
        private readonly List<MonthlyCrimeRecord> _records = [];

        public InMemoryCrimeRepository()
        {
            for (var month = 1; month <= 12; month++)
            {
                _records.Add(new MonthlyCrimeRecord(
                    3301702, "Duque de Caxias", "duque de caxias", "Baixada Fluminense",
                    2026, month, 50, 80, 20, 150, 60, 15, 25, 250, 30, 40, 120, 400, 5, 2, 10, 15, 1000));
                _records.Add(new MonthlyCrimeRecord(
                    3303500, "Nova Iguaçu", "nova iguacu", "Baixada Fluminense",
                    2026, month, 40, 70, 15, 120, 50, 12, 20, 210, 25, 35, 100, 350, 4, 1, 8, 12, 850));
            }
        }

        public Task<IReadOnlyList<Municipality>> ListMunicipalitiesAsync(
            string? region = null,
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            var munis = _records
                .DistinctBy(r => r.MunicipalityCode)
                .Select(r => new Municipality(r.MunicipalityCode, r.MunicipalityName, r.MunicipalityNormalized, r.Region))
                .ToList();
            return Task.FromResult<IReadOnlyList<Municipality>>(munis);
        }

        public Task<Municipality?> FindMunicipalityByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var norm = TextNormalizer.Normalize(name);
            var rec = _records.FirstOrDefault(r => r.MunicipalityNormalized == norm);
            var result = rec is null
                ? null
                : new Municipality(rec.MunicipalityCode, rec.MunicipalityName, rec.MunicipalityNormalized, rec.Region);
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<MonthlyCrimeRecord>> GetMunicipalityRecordsAsync(
            int municipalityCode,
            int limitRecentMonths,
            CancellationToken cancellationToken = default)
        {
            var res = _records.Where(r => r.MunicipalityCode == municipalityCode).TakeLast(limitRecentMonths).ToList();
            return Task.FromResult<IReadOnlyList<MonthlyCrimeRecord>>(res);
        }

        public Task<IReadOnlyList<MonthlyCrimeRecord>> GetAllRecordsInLatestWindowAsync(
            int windowMonths,
            CancellationToken cancellationToken = default)
        {
            var latestMonths = _records.Select(r => r.YearMonthKey).Distinct().OrderByDescending(x => x).Take(windowMonths).ToHashSet();
            var res = _records.Where(r => latestMonths.Contains(r.YearMonthKey)).ToList();
            return Task.FromResult<IReadOnlyList<MonthlyCrimeRecord>>(res);
        }

        public Task<DatasetMetadata> GetDatasetMetadataAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new DatasetMetadata(_records.Count, 2, "2026-01", "2026-12"));
    }
}
