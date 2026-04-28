using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class WaitlistRepository(AppDbContext db) : IWaitlistRepository
{
    public async Task AddAsync(Waitlist entry, CancellationToken ct = default)
    {
        db.Waitlist.Add(entry);
        await db.SaveChangesAsync(ct);
    }
}
