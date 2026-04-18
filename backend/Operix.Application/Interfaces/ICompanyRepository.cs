using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface ICompanyRepository
{
    Task<List<Company>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Company company, CancellationToken ct = default);
    Task UpdateAsync(Company company, CancellationToken ct = default);
}
