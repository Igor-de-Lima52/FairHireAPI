namespace FairHire.Infrastructure.Data;

public sealed class DatabaseOptions
{
    public const string ConnectionStringName = "DefaultConnection";

    public string ConnectionString { get; init; } = string.Empty;
}
