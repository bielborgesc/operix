using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface ICompanySettingsRepository
{
    Task<CompanySettings?> GetByCompanyIdAsync(Guid companyId, CancellationToken ct = default);
    Task AddAsync(CompanySettings settings, CancellationToken ct = default);
    Task UpdateAsync(CompanySettings settings, CancellationToken ct = default);
}
