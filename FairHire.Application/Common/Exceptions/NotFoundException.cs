namespace FairHire.Application.Common.Exceptions;

public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string entityName, Guid entityId)
        : base($"{entityName} with identifier '{entityId}' was not found.")
    {
    }
}
