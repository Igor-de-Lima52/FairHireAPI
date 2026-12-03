using FairHire.Application.Interfaces.Repositories;
using FairHire.Infrastructure.Data;

namespace FairHire.Infrastructure.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly FairHireDbContext _context;

    public UnitOfWork(FairHireDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
