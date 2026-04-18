using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface ICompanyMemberRepository
{
    Task<List<CompanyMember>> GetByCompanyIdAsync(Guid companyId, CancellationToken ct = default);
    Task<CompanyMember?> GetByIdAsync(Guid memberId, CancellationToken ct = default);
    Task<CompanyMember?> GetByUserAndCompanyAsync(Guid userId, Guid companyId, CancellationToken ct = default);
    Task<CompanyMember?> GetByInviteTokenAsync(string token, CancellationToken ct = default);
    Task<int> CountActiveOwnersByCompanyAsync(Guid companyId, CancellationToken ct = default);
    Task AddAsync(CompanyMember member, CancellationToken ct = default);
    Task UpdateAsync(CompanyMember member, CancellationToken ct = default);
}
