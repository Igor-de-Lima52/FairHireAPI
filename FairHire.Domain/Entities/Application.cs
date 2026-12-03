using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;
using FairHire.Domain.Rules;

namespace FairHire.Domain.Entities;

public sealed class Application
{
    private readonly List<PipelineEvent> _pipelineEvents = new();
    private readonly List<CandidateEvaluation> _evaluations = new();

    private Application()
    {
    }

    public Application(Guid candidateId, Guid jobId)
    {
        if (candidateId == Guid.Empty)
        {
            throw new DomainException("Application must reference a candidate.");
        }

        if (jobId == Guid.Empty)
        {
            throw new DomainException("Application must reference a job.");
        }

        Id = Guid.NewGuid();
        CandidateId = candidateId;
        JobId = jobId;
        CurrentStage = ApplicationStage.Applied;
        Status = ApplicationStatus.Active;
        AppliedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid CandidateId { get; private set; }

    public Guid JobId { get; private set; }

    public ApplicationStage CurrentStage { get; private set; }

    public ApplicationStatus Status { get; private set; }

    public DateTime AppliedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<PipelineEvent> PipelineEvents => _pipelineEvents.AsReadOnly();

    public IReadOnlyCollection<CandidateEvaluation> Evaluations => _evaluations.AsReadOnly();

    public void AdvanceTo(ApplicationStage newStage, string? rejectionReason = null)
    {
        ApplicationStageRules.EnsureValidTransition(CurrentStage, newStage, rejectionReason);

        CurrentStage = newStage;
        Status = ApplicationStageRules.GetStatusForStage(newStage);
        UpdatedAt = DateTime.UtcNow;
    }
}
