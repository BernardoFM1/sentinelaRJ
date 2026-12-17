using SentinelaRj.Domain.AlertSentinel.Rules;
using SentinelaRj.Domain.AlertSentinel.ValueObjects;
using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.AlertSentinel.Services;

public sealed class AlertVerificationService : IAlertVerificationService
{
    public const int BaseScore = 60;
    public const int MaxTextLength = 4000;

    private static readonly string[] CallToActionTerms =
    [
        "clique",
        "acesse",
        "confirme",
        "cadastre",
        "informe",
        "baixe",
        "envie",
        "atualize",
        "pague"
    ];

    private readonly IPiiScrubber _piiScrubber;
    private readonly IReadOnlyList<IAlertRule> _rules;

    public AlertVerificationService(
        IPiiScrubber piiScrubber,
        IEnumerable<IAlertRule> rules)
    {
        _piiScrubber = piiScrubber ?? throw new ArgumentNullException(nameof(piiScrubber));
        _rules = (rules ?? throw new ArgumentNullException(nameof(rules))).ToList();
    }

    public Result<AlertVerificationResult> Verify(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return Result<AlertVerificationResult>.Failure(
                DomainError.Validation(
                    "TEXTO_OBRIGATORIO",
                    "Informe o texto do comunicado para verificação."));
        }

        if (rawText.Length > MaxTextLength)
        {
            return Result<AlertVerificationResult>.Failure(
                DomainError.Validation(
                    "TEXTO_MUITO_LONGO",
                    $"O texto excede o limite de {MaxTextLength} caracteres (recebidos: {rawText.Length})."));
        }

        // 1. Always scrub PII before any rule runs
        var sanitized = _piiScrubber.Scrub(rawText);

        // 2. Extract URLs from sanitized text
        var urls = UrlExtractor.Extract(sanitized.Text);

        // 3. Execute all registered IAlertRule implementations (OCP)
        var signals = new List<VerificationSignal>();
        foreach (var rule in _rules)
        {
            signals.AddRange(rule.Evaluate(sanitized, urls));
        }

        // 4. Compute reliability score (0..100)
        var score = Math.Clamp(BaseScore + signals.Sum(s => s.ConfidenceDelta), 0, 100);

        // 5. Determine verdict
        var normalizedText = TextNormalizer.Normalize(sanitized.Text);
        var hasSuspiciousUrl = urls.Any(u => !OfficialDomainRule.IsOfficialHost(u.Host));
        var hasCallToAction = CallToActionTerms.Any(t => normalizedText.Contains(t, StringComparison.Ordinal));

        var verdict = DetermineVerdict(signals, score, hasSuspiciousUrl, hasCallToAction);

        return Result<AlertVerificationResult>.Success(new AlertVerificationResult(
            verdict,
            score,
            sanitized,
            signals,
            urls));
    }

    private static AlertVerdict DetermineVerdict(
        IReadOnlyList<VerificationSignal> signals,
        int score,
        bool hasSuspiciousUrl,
        bool hasCallToAction)
    {
        if (signals.Any(s => s.TriggersPhishingVerdict) || (hasSuspiciousUrl && hasCallToAction))
            return AlertVerdict.AltoRiscoGolpePhishing;

        if (signals.Any(s => s.IsPositiveOfficialSource) && score >= 75)
            return AlertVerdict.FonteOficialIdentificada;

        if (score <= 40)
            return AlertVerdict.IndicioDeBoatoPanico;

        return AlertVerdict.NaoVerificadoConfirmarOficial;
    }
}
