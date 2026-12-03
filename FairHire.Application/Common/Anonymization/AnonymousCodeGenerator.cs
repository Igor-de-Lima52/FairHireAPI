using System.Security.Cryptography;

namespace FairHire.Application.Common.Anonymization;

public static class AnonymousCodeGenerator
{
    private const string Prefix = "ANON-";
    private const int RandomByteCount = 8;

    public static string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(RandomByteCount);
        return Prefix + Convert.ToHexString(bytes);
    }
}
