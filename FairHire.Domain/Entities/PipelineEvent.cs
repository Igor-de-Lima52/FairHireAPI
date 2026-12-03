using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class PipelineEvent
{
    private PipelineEvent()
    {
    }

    private PipelineEvent(
        Guid applicationId,
        ApplicationStage? previousStage,
        ApplicationStage newStage,
        Guid changedBy,
        string? reason,
        string? notes)
    {
        if (applicationId == Guid.Empty)
        {
            throw new DomainException("Pipeline event must reference an application.");
        }

        if (previousStage.HasValue && !Enum.IsDefined(previousStage.Value))
        {
            throw new DomainException("Previous application stage is invalid.");
        }

        if (!Enum.IsDefined(newStage))
        {
            throw new DomainException("New application stage is invalid.");
        }

        if (previousStage.HasValue && previousStage.Value == newStage)
        {
            throw new DomainException("Pipeline event must change the application stage.");
        }

        if (changedBy == Guid.Empty)
        {
            throw new DomainException("Pipeline event must identify the actor responsible for the transition.");
        }

        Id = Guid.NewGuid();
        ApplicationId = applicationId;
        PreviousStage = previousStage;
        NewStage = newStage;
        ChangedBy = changedBy;
        Reason = Normalize(reason);
        Notes = Normalize(notes);
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid ApplicationId { get; private set; }

    public ApplicationStage? PreviousStage { get; private set; }

    public ApplicationStage NewStage { get; private set; }

    public Guid ChangedBy { get; private set; }

    public string? Reason { get; private set; }

    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static PipelineEvent Create(
        Guid applicationId,
        ApplicationStage? previousStage,
        ApplicationStage newStage,
        Guid changedBy,
        string? reason = null,
        string? notes = null)
    {
        return new PipelineEvent(applicationId, previousStage, newStage, changedBy, reason, notes);
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
