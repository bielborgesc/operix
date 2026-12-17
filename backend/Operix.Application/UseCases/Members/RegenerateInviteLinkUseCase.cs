using Operix.Application.DTOs.Members;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class RegenerateInviteLinkUseCase(ICompanyMemberRepository memberRepo, ILinkBuilder linkBuilder)
{
    public async Task<InviteLinkResponse> ExecuteAsync(Guid requesterId, Guid companyId, Guid memberId, CancellationToken ct = default)
    {
        var requester = await memberRepo.GetByUserAndCompanyAsync(requesterId, companyId, ct);
        if (requester is null || !requester.IsActive || requester.Role != CompanyRole.Owner)
            throw new ForbiddenException("Apenas o Proprietário pode gerenciar convites.");

        var invite = await memberRepo.GetByIdAsync(memberId, ct);
        if (invite is null || invite.CompanyId != companyId)
            throw new NotFoundException("Convite não encontrado.");
        if (invite.Status != MemberStatus.Invited)
            throw new BusinessException("Este membro não tem convite pendente.");

        var rawToken = InviteToken.Renew(invite, DateTime.UtcNow);
        await memberRepo.UpdateAsync(invite, ct);

        return new InviteLinkResponse(linkBuilder.InviteLink(rawToken));
    }
}
