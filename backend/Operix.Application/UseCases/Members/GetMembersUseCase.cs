using Operix.Application.DTOs.Members;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class GetMembersUseCase(ICompanyMemberRepository memberRepo)
{
    public async Task<List<MemberResponse>> ExecuteAsync(Guid userId, Guid companyId, CancellationToken ct = default)
    {
        var requester = await memberRepo.GetByUserAndCompanyAsync(userId, companyId, ct);
        if (requester is null || !requester.IsActive)
            throw new ForbiddenException("Você não tem acesso a esta empresa.");
        // The list carries e-mails; technicians never assign orders, so they do not need it.
        if (requester.Role == CompanyRole.Technician)
            throw new ForbiddenException("Seu papel na empresa não permite ver os membros.");

        var members = await memberRepo.GetByCompanyIdAsync(companyId, ct);
        return members.Select(m => new MemberResponse(
            m.Id, m.UserId,
            m.User?.Name ?? string.Empty,
            m.User?.Email ?? m.InviteEmail ?? string.Empty,
            m.Role, m.Status, m.JoinedAt, m.CreatedAt
        )).ToList();
    }
}
