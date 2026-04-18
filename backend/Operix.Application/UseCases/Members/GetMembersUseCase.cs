using Operix.Application.DTOs.Members;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class GetMembersUseCase(ICompanyMemberRepository memberRepo)
{
    public async Task<List<MemberResponse>> ExecuteAsync(Guid userId, Guid companyId, CancellationToken ct = default)
    {
        var requester = await memberRepo.GetByUserAndCompanyAsync(userId, companyId, ct);
        if (requester == null || requester.Status != Domain.Enums.MemberStatus.Active)
            throw new ForbiddenException("Você não tem acesso a esta empresa.");

        var members = await memberRepo.GetByCompanyIdAsync(companyId, ct);
        return members.Select(m => new MemberResponse(
            m.Id, m.UserId,
            m.User?.Name ?? string.Empty,
            m.User?.Email ?? string.Empty,
            m.Role, m.Status, m.JoinedAt, m.CreatedAt
        )).ToList();
    }
}
