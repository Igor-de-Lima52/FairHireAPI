using FairHire.Application.Common.Anonymization;

namespace FairHire.Tests.Application.Anonymization;

public sealed class AnonymousCodeGeneratorTests
{
    [Fact]
    public void Generate_ReturnsPrefixedCode()
    {
        var code = AnonymousCodeGenerator.Generate();

        Assert.StartsWith("ANON-", code);
        Assert.True(code.Length > "ANON-".Length);
    }

    [Fact]
    public void Generate_ReturnsDifferentValues()
    {
        var first = AnonymousCodeGenerator.Generate();
        var second = AnonymousCodeGenerator.Generate();

        Assert.NotEqual(first, second);
    }
}
