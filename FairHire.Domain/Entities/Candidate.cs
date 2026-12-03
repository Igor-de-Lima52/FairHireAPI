using FairHire.Domain.Exceptions;

namespace FairHire.Domain.Entities;

public sealed class Candidate
{
    private Candidate()
    {
        FullName = null!;
        Email = null!;
    }

    public Candidate(
        string fullName,
        string email,
        string? phone = null,
        string? cpf = null,
        string? address = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException("Candidate full name is required.");
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Contains(' '))
        {
            throw new DomainException("Candidate email is invalid.");
        }

        Id = Guid.NewGuid();
        FullName = fullName.Trim();
        Email = email.Trim();
        Phone = Normalize(phone);
        CPF = Normalize(cpf);
        Address = Normalize(address);
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public string FullName { get; private set; }

    public string Email { get; private set; }

    public string? Phone { get; private set; }

    public string? CPF { get; private set; }

    public string? Address { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
