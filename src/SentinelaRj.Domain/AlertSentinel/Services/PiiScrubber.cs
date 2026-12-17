using System.Text.RegularExpressions;
using SentinelaRj.Domain.AlertSentinel.ValueObjects;

namespace SentinelaRj.Domain.AlertSentinel.Services;

public sealed partial class PiiScrubber : IPiiScrubber
{
    public const string CpfPlaceholder = "[CPF_REMOVIDO]";
    public const string EmailPlaceholder = "[EMAIL_REMOVIDO]";
    public const string PhonePlaceholder = "[TELEFONE_REMOVIDO]";
    public const string PlatePlaceholder = "[PLACA_REMOVIDA]";

    [GeneratedRegex(@"\b\d{3}\.?\d{3}\.?\d{3}-?\d{2}\b", RegexOptions.Compiled)]
    private static partial Regex CpfRegex();

    [GeneratedRegex(@"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(
        @"(?<![\d/\.-])(?!(?:19|20)\d{2}[-\s](?:19|20)\d{2}\b)(?:(?:\+?55\s?(?:\([1-9]\d\)|[1-9]\d)\s?|\([1-9]\d\)\s?|[1-9]\d\s)(?:9\d{4}|[2-5]\d{3})[-\s]?\d{4}|9\d{4}[-\s]?\d{4}|[2-5]\d{3}-\d{4})(?![\d-])",
        RegexOptions.Compiled)]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(
        @"(?<![/\.\w-])(?:[A-Za-z]{3}-\d{4}(?![-\w])|[A-Za-z]{3}-?\d[A-Za-z]\d{2}|[A-Z]{3}\d{4}|(?!(?:RFC|ISO|NBR|CEP|LEI|ART|ANO|JAN|FEV|MAR|ABR|MAI|JUN|JUL|AGO|SET|OUT|NOV|DEZ)\b)[A-Z]{3}\s(?!(?:19|20)\d{2}\b)\d{4})(?![/\.\w])",
        RegexOptions.Compiled)]
    private static partial Regex LicensePlateRegex();

    public SanitizedText Scrub(string rawText)
    {
        if (string.IsNullOrEmpty(rawText))
            return new SanitizedText(string.Empty, false, Array.Empty<string>());

        var removedTypes = new List<string>();
        var current = rawText;

        current = ReplaceIfMatched(current, CpfRegex(), CpfPlaceholder, "CPF", removedTypes);
        current = ReplaceIfMatched(current, EmailRegex(), EmailPlaceholder, "EMAIL", removedTypes);
        current = ReplaceIfMatched(current, PhoneRegex(), PhonePlaceholder, "TELEFONE", removedTypes);
        current = ReplaceIfMatched(current, LicensePlateRegex(), PlatePlaceholder, "PLACA_VEICULAR", removedTypes);

        return new SanitizedText(current, removedTypes.Count > 0, removedTypes);
    }

    private static string ReplaceIfMatched(
        string text,
        Regex regex,
        string placeholder,
        string piiType,
        List<string> removedTypes)
    {
        if (!regex.IsMatch(text))
            return text;

        removedTypes.Add(piiType);
        return regex.Replace(text, placeholder);
    }
}
