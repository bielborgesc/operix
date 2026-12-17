using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface ICompanyMemberRepository
{
    Task<List<CompanyMember>> GetByCompanyIdAsync(Guid companyId, CancellationToken ct = default);
    Task<CompanyMember?> GetByIdAsync(Guid memberId, CancellationToken ct = default);
    Task<CompanyMember?> GetByUserAndCompanyAsync(Guid userId, Guid companyId, CancellationToken ct = default);
    Task<bool> IsActiveMemberAsync(Guid userId, Guid companyId, CancellationToken ct = default);
    Task<CompanyMember?> GetByInviteTokenHashAsync(string tokenHash, CancellationToken ct = default);
    Task<CompanyMember?> GetPendingInviteByEmailAsync(Guid companyId, string email, CancellationToken ct = default);
    Task<int> CountActiveOwnersByCompanyAsync(Guid companyId, CancellationToken ct = default);
    Task AddAsync(CompanyMember member, CancellationToken ct = default);
    Task UpdateAsync(CompanyMember member, CancellationToken ct = default);
    Task DeleteAsync(CompanyMember member, CancellationToken ct = default);
}
