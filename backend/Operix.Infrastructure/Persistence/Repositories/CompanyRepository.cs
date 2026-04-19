using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class CompanyRepository(AppDbContext db) : ICompanyRepository
{
    public async Task<List<(Company Company, CompanyRole Role)>> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        await db.CompanyMembers
            .Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
            .Include(m => m.Company)
            .Select(m => new ValueTuple<Company, CompanyRole>(m.Company, m.Role))
            .ToListAsync(ct);

    public Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Companies.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(Company company, CancellationToken ct = default)
    {
        await db.Companies.AddAsync(company, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Company company, CancellationToken ct = default)
    {
        db.Companies.Update(company);
        await db.SaveChangesAsync(ct);
    }
}
