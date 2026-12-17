using SentinelaRj.Domain.AlertSentinel.Rules;
using SentinelaRj.Domain.AlertSentinel.Services;
using SentinelaRj.Domain.AlertSentinel.ValueObjects;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.UnitTests;

public sealed class AlertVerificationServiceTests
{
    private static AlertVerificationService CreateService(params IAlertRule[] extraRules)
    {
        var rules = new List<IAlertRule>
        {
            new OfficialDomainRule(),
            new UrlShortenerRule(),
            new PhishingPaymentRule(),
            new PanicLanguageRule(),
            new MissingMetadataRule()
        };
        rules.AddRange(extraRules);

        return new AlertVerificationService(new PiiScrubber(), rules);
    }

    [Fact]
    public void Verify_ComunicadoComLinkRjGovBr_DeveRetornarFonteOficialIdentificada()
    {
        var service = CreateService();
        var texto = "Nota oficial do ISP-RJ em 15/12/2026: novos dados de segurança pública de Duque de Caxias disponíveis em https://www.ispdados.rj.gov.br/";

        var result = service.Verify(texto);

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertVerdict.FonteOficialIdentificada, result.Value.Verdict);
        Assert.True(result.Value.ReliabilityScore >= 75);
        Assert.Contains(result.Value.Signals, s => s.Code == "DOMINIO_OFICIAL_IDENTIFICADO");
    }

    [Fact]
    public void Verify_MensagemComBitLyEPixCpf_DeveRetornarAltoRiscoGolpePhishingEHigienizarPii()
    {
        var service = CreateService();
        var texto = "URGENTE! Conta bloqueada: acesse http://bit.ly/alerta-rj faça um Pix de taxa e confirme seu CPF 123.456.789-01 agora.";

        var result = service.Verify(texto);

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertVerdict.AltoRiscoGolpePhishing, result.Value.Verdict);
        Assert.True(result.Value.SanitizedText.PiiWasRemoved);
        Assert.DoesNotContain("123.456.789-01", result.Value.SanitizedText.Text);
        Assert.Contains("[CPF_REMOVIDO]", result.Value.SanitizedText.Text);
        Assert.Contains(result.Value.Signals, s => s.Code == "URL_ENCURTADA");
        Assert.Contains(result.Value.Signals, s => s.Code == "INDICIO_GOLPE_PHISHING");
    }

    [Fact]
    public void Verify_MensagemWhatsAppAlarmistaSemFonteEData_DeveRetornarIndicioDeBoatoPanico()
    {
        var service = CreateService();
        var texto = "URGENTE REPASSEM!! Um amigo da policia avisou que tem arrastão geral agora em Nova Iguaçu, não saiam de casa!! Compartilhem!";

        var result = service.Verify(texto);

        Assert.True(result.IsSuccess);
        Assert.Equal(AlertVerdict.IndicioDeBoatoPanico, result.Value.Verdict);
        Assert.True(result.Value.ReliabilityScore <= 40);
        Assert.Contains(result.Value.Signals, s => s.Code == "LINGUAGEM_PANICO");
        Assert.Contains(result.Value.Signals, s => s.Code == "AUSENCIA_METADADOS_OFICIAIS");
    }

    [Fact]
    public void Verify_TextoVazio_DeveRetornarErroValidacao()
    {
        var service = CreateService();

        var result = service.Verify("   ");

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorType.Validation, result.Error!.Type);
        Assert.Equal("TEXTO_OBRIGATORIO", result.Error.Code);
    }

    [Fact]
    public void Verify_DeveRespeitarOcpComNovaRegraSemAlterarServico()
    {
        var customRule = new CustomTestRule();
        var service = CreateService(customRule);

        var result = service.Verify("Mensagem neutra com palavra-chave especial sentinelatest.");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value.Signals, s => s.Code == "REGRA_CUSTOM_OCP");
    }

    private sealed class CustomTestRule : IAlertRule
    {
        public IEnumerable<VerificationSignal> Evaluate(SanitizedText sanitizedText, IReadOnlyList<ExtractedUrl> extractedUrls)
        {
            if (sanitizedText.Text.Contains("sentinelatest", StringComparison.OrdinalIgnoreCase))
            {
                yield return new VerificationSignal("REGRA_CUSTOM_OCP", SignalSeverity.Info, -5, "Regra OCP customizada acionada.");
            }
        }
    }
}
