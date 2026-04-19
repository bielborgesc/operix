using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class CompanySettingsRepository(AppDbContext db) : ICompanySettingsRepository
{
    public Task<CompanySettings?> GetByCompanyIdAsync(Guid companyId, CancellationToken ct = default) =>
        db.CompanySettings.FirstOrDefaultAsync(s => s.CompanyId == companyId, ct);

    public async Task AddAsync(CompanySettings settings, CancellationToken ct = default)
    {
        await db.CompanySettings.AddAsync(settings, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(CompanySettings settings, CancellationToken ct = default)
    {
        db.CompanySettings.Update(settings);
        await db.SaveChangesAsync(ct);
    }
}
