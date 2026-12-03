using FairHire.Domain.Exceptions;
using FairHire.Domain.Rules;

namespace FairHire.Domain.Entities;

public sealed class JobSelectionCriterion
{
    private JobSelectionCriterion()
    {
        Name = null!;
    }

    public JobSelectionCriterion(
        Guid jobId,
        string name,
        decimal weight,
        string? description = null,
        bool isActive = true)
    {
        if (jobId == Guid.Empty)
        {
            throw new DomainException("Selection criterion must reference a job.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Selection criterion name is required.");
        }

        SelectionCriteriaRules.EnsureValidWeight(weight);

        Id = Guid.NewGuid();
        JobId = jobId;
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Weight = weight;
        IsActive = isActive;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public Guid JobId { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public decimal Weight { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public void UpdateWeight(decimal weight)
    {
        SelectionCriteriaRules.EnsureValidWeight(weight);
        Weight = weight;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(string name, decimal weight, string? description, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Selection criterion name is required.");
        }

        SelectionCriteriaRules.EnsureValidWeight(weight);

        Name = name.Trim();
        Weight = weight;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public static void EnsureActiveWeightsTotalOneHundred(IEnumerable<JobSelectionCriterion> criteria)
    {
        SelectionCriteriaRules.EnsureActiveWeightsTotalOneHundred(criteria);
    }
}
