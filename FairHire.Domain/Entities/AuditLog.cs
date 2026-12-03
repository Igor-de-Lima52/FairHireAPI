using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class AuditLog
{
    private AuditLog()
    {
        Action = null!;
        EntityType = null!;
    }

    private AuditLog(
        Guid actorId,
        string action,
        string entityType,
        Guid entityId,
        string? details)
    {
        if (actorId == Guid.Empty)
        {
            throw new DomainException("Audit log must identify an actor.");
        }

        if (string.IsNullOrWhiteSpace(action))
        {
            throw new DomainException("Audit log action is required.");
        }

        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new DomainException("Audit log entity type is required.");
        }

        if (entityId == Guid.Empty)
        {
            throw new DomainException("Audit log must reference an entity.");
        }

        Id = Guid.NewGuid();
        ActorId = actorId;
        Action = action.Trim();
        EntityType = entityType.Trim();
        EntityId = entityId;
        Timestamp = DateTime.UtcNow;
        Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim();
    }

    public Guid Id { get; private set; }

    public Guid ActorId { get; private set; }

    public string Action { get; private set; }

    public string EntityType { get; private set; }

    public Guid EntityId { get; private set; }

    public DateTime Timestamp { get; private set; }

    public string? Details { get; private set; }

    public static AuditLog Create(
        Guid actorId,
        string action,
        string entityType,
        Guid entityId,
        string? details = null)
    {
        return new AuditLog(actorId, action, entityType, entityId, details);
    }
}
