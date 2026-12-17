using System.Text.RegularExpressions;
using SentinelaRj.Domain.AlertSentinel.ValueObjects;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.AlertSentinel.Rules;

public sealed partial class MissingMetadataRule : IAlertRule
{
    private static readonly string[] UrgentEventTerms =
    [
        "arrastao",
        "tiroteio",
        "bloqueio",
        "toque de recolher",
        "assalto",
        "urgente",
        "alerta",
        "fechamento",
        "operacao",
        "golpe",
        "perigo"
    ];

    private static readonly string[] OfficialAgencyKeywords =
    [
        "pcerj",
        "pmerj",
        "policia civil",
        "policia militar",
        "isp-rj",
        "isp rj",
        "instituto de seguranca publica",
        "defesa civil",
        "disque denuncia",
        "banco central",
        "detran",
        "prefeitura",
        "governo do estado",
        "secretaria de seguranca",
        "sepm"
    ];

    [GeneratedRegex(@"\b(?:\d{1,2}/\d{1,2}(?:/\d{2,4})?|\d{1,2}h(?:\d{2})?|\d{1,2}:\d{2}|20\d{2})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex DateTimeRegex();

    public IEnumerable<VerificationSignal> Evaluate(
        SanitizedText sanitizedText,
        IReadOnlyList<ExtractedUrl> extractedUrls)
    {
        var normalized = TextNormalizer.Normalize(sanitizedText.Text);
        var claimsUrgentEvent = UrgentEventTerms.Any(t => normalized.Contains(t, StringComparison.Ordinal));
        if (!claimsUrgentEvent)
            yield break;

        var hasDateOrTime = DateTimeRegex().IsMatch(sanitizedText.Text);
        var hasOfficialAgency = OfficialAgencyKeywords.Any(a => normalized.Contains(a, StringComparison.Ordinal))
                                || extractedUrls.Any(u => OfficialDomainRule.IsOfficialHost(u.Host));

        if (hasDateOrTime && hasOfficialAgency)
            yield break;

        var missing = new List<string>();
        if (!hasOfficialAgency)
            missing.Add("órgão oficial identificável");
        if (!hasDateOrTime)
            missing.Add("data ou horário verificável");

        yield return new VerificationSignal(
            Code: "AUSENCIA_METADADOS_OFICIAIS",
            Severity: SignalSeverity.Baixa,
            ConfidenceDelta: -15,
            Description: $"Comunicado alarmante sem {string.Join(" nem ", missing)}, dificultando a verificação da origem.");
    }
}
