using System.Text.RegularExpressions;
using FairHire.Domain.Entities;

namespace FairHire.Application.Common.Anonymization;

public static partial class PiiSanitizer
{
    public static string? SanitizeText(string? summary, Candidate? candidate)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return null;
        }

        var sanitized = summary.Trim();

        if (candidate is not null)
        {
            sanitized = RedactExact(sanitized, candidate.FullName);
            sanitized = RedactExact(sanitized, candidate.Email);
            sanitized = RedactExact(sanitized, candidate.Phone);
            sanitized = RedactExact(sanitized, candidate.CPF);
        }

        sanitized = EmailPattern().Replace(sanitized, "[REDACTED]");
        sanitized = CpfPattern().Replace(sanitized, "[REDACTED]");
        sanitized = PhonePattern().Replace(sanitized, "[REDACTED]");
        sanitized = Regex.Replace(sanitized, @"\s+", " ").Trim();

        return sanitized.Length <= 4000 ? sanitized : sanitized[..4000];
    }

    private static string RedactExact(string text, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return text;
        }

        return Regex.Replace(
            text,
            Regex.Escape(value.Trim()),
            "[REDACTED]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    [GeneratedRegex(@"\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"\b\d{3}\.?\d{3}\.?\d{3}-?\d{2}\b", RegexOptions.CultureInvariant)]
    private static partial Regex CpfPattern();

    [GeneratedRegex(@"(?:\+?55[\s.-]?)?(?:\(?\d{2}\)?[\s.-]?)\d{4,5}[\s.-]?\d{4}\b", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();
}

