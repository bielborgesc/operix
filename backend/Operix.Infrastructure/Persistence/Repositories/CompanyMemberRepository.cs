using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class CompanyMemberRepository(AppDbContext db) : ICompanyMemberRepository
{
    public async Task<List<CompanyMember>> GetByCompanyIdAsync(Guid companyId, CancellationToken ct = default) =>
        await db.CompanyMembers
            .Include(m => m.User)
            .Where(m => m.CompanyId == companyId && m.Status != MemberStatus.Removed)
            .ToListAsync(ct);

    public Task<CompanyMember?> GetByIdAsync(Guid memberId, CancellationToken ct = default) =>
        db.CompanyMembers.FirstOrDefaultAsync(m => m.Id == memberId, ct);

    public Task<CompanyMember?> GetByUserAndCompanyAsync(Guid userId, Guid companyId, CancellationToken ct = default) =>
        db.CompanyMembers.FirstOrDefaultAsync(m => m.UserId == userId && m.CompanyId == companyId, ct);

    public Task<CompanyMember?> GetByInviteTokenAsync(string token, CancellationToken ct = default) =>
        db.CompanyMembers.FirstOrDefaultAsync(m => m.InviteToken == token, ct);

    public Task<int> CountActiveOwnersByCompanyAsync(Guid companyId, CancellationToken ct = default) =>
        db.CompanyMembers.CountAsync(m =>
            m.CompanyId == companyId &&
            m.Role == CompanyRole.Owner &&
            m.Status == MemberStatus.Active, ct);

    public async Task AddAsync(CompanyMember member, CancellationToken ct = default)
    {
        await db.CompanyMembers.AddAsync(member, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(CompanyMember member, CancellationToken ct = default)
    {
        db.CompanyMembers.Update(member);
        await db.SaveChangesAsync(ct);
    }
}
