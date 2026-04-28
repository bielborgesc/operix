using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IWaitlistRepository
{
    Task AddAsync(Waitlist entry, CancellationToken ct = default);
}
