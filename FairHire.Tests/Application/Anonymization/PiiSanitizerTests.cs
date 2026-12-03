using FairHire.Application.Common.Anonymization;
using FairHire.Domain.Entities;

namespace FairHire.Tests.Application.Anonymization;

public sealed class PiiSanitizerTests
{
    [Fact]
    public void SanitizeText_RemovesCandidateIdentifiersAndPatterns()
    {
        var candidate = new Candidate(
            "Alice Silva",
            "alice@example.com",
            "+55 11 99999-9999",
            "123.456.789-00");
        var text = "Alice Silva alice@example.com +55 11 99999-9999 123.456.789-00 builds C# services.";

        var sanitized = PiiSanitizer.SanitizeText(text, candidate);

        Assert.NotNull(sanitized);
        Assert.DoesNotContain("Alice Silva", sanitized);
        Assert.DoesNotContain("alice@example.com", sanitized);
        Assert.DoesNotContain("+55 11 99999-9999", sanitized);
        Assert.DoesNotContain("123.456.789-00", sanitized);
        Assert.Contains("[REDACTED]", sanitized);
        Assert.Contains("C#", sanitized);
    }

    [Fact]
    public void SanitizeText_WithNull_ReturnsNull()
    {
        Assert.Null(PiiSanitizer.SanitizeText(null, null));
    }

    [Fact]
    public void SanitizeText_WithNormalText_NormalizesWhitespace()
    {
        var sanitized = PiiSanitizer.SanitizeText("  Backend   developer  ", null);

        Assert.Equal("Backend developer", sanitized);
    }
}
