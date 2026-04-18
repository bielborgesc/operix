using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class AcceptInviteUseCase(ICompanyMemberRepository memberRepo, IUserRepository userRepo)
{
    public async Task ExecuteAsync(string token, Guid userId, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByInviteTokenAsync(token, ct)
            ?? throw new NotFoundException("Convite não encontrado.");

        if (member.Status != MemberStatus.Invited)
            throw new BusinessException("Este convite já foi utilizado.");

        if (member.InviteExpiresAt < DateTime.UtcNow)
            throw new BusinessException("Este convite expirou.");

        var user = await userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        member.UserId = userId;
        member.Status = MemberStatus.Active;
        member.JoinedAt = DateTime.UtcNow;
        member.InviteToken = null;
        member.InviteExpiresAt = null;

        await memberRepo.UpdateAsync(member, ct);
    }
}
