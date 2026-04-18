using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class UpdateMemberRoleUseCase(ICompanyMemberRepository memberRepo)
{
    public async Task ExecuteAsync(Guid requesterId, Guid companyId, Guid memberId, CompanyRole newRole, CancellationToken ct = default)
    {
        var requester = await memberRepo.GetByUserAndCompanyAsync(requesterId, companyId, ct);
        if (requester == null || requester.Status != MemberStatus.Active || requester.Role != CompanyRole.Owner)
            throw new ForbiddenException("Apenas o Proprietário pode alterar papéis.");

        var member = await memberRepo.GetByIdAsync(memberId, ct)
            ?? throw new NotFoundException("Membro não encontrado.");

        if (member.CompanyId != companyId)
            throw new ForbiddenException("Membro não pertence a esta empresa.");

        if (member.Role == CompanyRole.Owner && newRole != CompanyRole.Owner)
        {
            var ownerCount = await memberRepo.CountActiveOwnersByCompanyAsync(companyId, ct);
            if (ownerCount <= 1)
                throw new BusinessException("A empresa deve ter ao menos um Proprietário.");
        }

        member.Role = newRole;
        await memberRepo.UpdateAsync(member, ct);
    }
}
