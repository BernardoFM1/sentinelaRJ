using SentinelaRj.Domain.AlertSentinel.ValueObjects;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.AlertSentinel.Rules;

public sealed class PhishingPaymentRule : IAlertRule
{
    private static readonly string[] HighRiskTerms =
    [
        "pix",
        "chave pix",
        "chave",
        "codigo",
        "clique aqui",
        "atualize seu cadastro",
        "atualizar cadastro",
        "conta bloqueada",
        "taxa",
        "transferencia",
        "confirme seu cpf",
        "informe seu cpf",
        "envie seu cpf",
        "cpf_removido",
        "senha",
        "boleto",
        "recadastramento",
        "desbloqueio",
        "resgate seu",
        "ganhou um premio"
    ];

    public IEnumerable<VerificationSignal> Evaluate(
        SanitizedText sanitizedText,
        IReadOnlyList<ExtractedUrl> extractedUrls)
    {
        var normalized = TextNormalizer.Normalize(sanitizedText.Text);
        var matched = HighRiskTerms
            .Where(term => ContainsPhrase(normalized, term))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var hasUnverifiedUrl = extractedUrls.Any(u => !OfficialDomainRule.IsOfficialHost(u.Host));
        var asksForCpfOrPayment = matched.Any(t =>
            t is "pix" or "chave pix" or "confirme seu cpf" or "informe seu cpf" or "envie seu cpf"
                or "conta bloqueada" or "atualize seu cadastro" or "atualizar cadastro" or "transferencia"
                or "taxa" or "senha" or "boleto" or "desbloqueio" or "recadastramento");

        var isPhishing = asksForCpfOrPayment
                         || matched.Count >= 2
                         || (matched.Count >= 1 && hasUnverifiedUrl);

        if (!isPhishing)
            yield break;

        var displayTerms = matched
            .Where(t => t != "cpf_removido")
            .Take(4)
            .ToList();

        var termsNote = displayTerms.Count > 0
            ? $" ({string.Join(", ", displayTerms)})"
            : string.Empty;

        yield return new VerificationSignal(
            Code: "INDICIO_GOLPE_PHISHING",
            Severity: SignalSeverity.Critica,
            ConfidenceDelta: -40,
            Description: $"Indício de golpe/phishing: mensagem combina solicitação de pagamento, dados pessoais ou ação urgente{termsNote}.",
            TriggersPhishingVerdict: true);
    }

    private static bool ContainsPhrase(string haystack, string phrase)
    {
        var index = haystack.IndexOf(phrase, StringComparison.Ordinal);
        while (index >= 0)
        {
            var leftOk = index == 0 || !char.IsLetterOrDigit(haystack[index - 1]);
            var rightIndex = index + phrase.Length;
            var rightOk = rightIndex == haystack.Length || !char.IsLetterOrDigit(haystack[rightIndex]);
            if (leftOk && rightOk)
                return true;

            index = haystack.IndexOf(phrase, index + 1, StringComparison.Ordinal);
        }

        return false;
    }
}
