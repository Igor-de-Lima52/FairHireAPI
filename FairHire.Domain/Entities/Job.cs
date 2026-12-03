using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class Job
{
    private readonly List<JobSelectionCriterion> _selectionCriteria = new();

    private Job()
    {
        Title = null!;
        Description = null!;
        Department = null!;
        Location = null!;
    }

    public Job(
        string title,
        string description,
        string department,
        string location,
        JobStatus status = JobStatus.Draft)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Job title is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Job description is required.");
        }

        if (string.IsNullOrWhiteSpace(department))
        {
            throw new DomainException("Job department is required.");
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            throw new DomainException("Job location is required.");
        }

        if (!Enum.IsDefined(status))
        {
            throw new DomainException("Job status is invalid.");
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Description = description.Trim();
        Department = department.Trim();
        Location = location.Trim();
        Status = status;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; }

    public string Description { get; private set; }

    public string Department { get; private set; }

    public string Location { get; private set; }

    public JobStatus Status { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public IReadOnlyCollection<JobSelectionCriterion> SelectionCriteria => _selectionCriteria.AsReadOnly();

    public void ChangeStatus(JobStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainException("Job status is invalid.");
        }

        Status = status;
        UpdatedAt = DateTime.UtcNow;
    }
}
