using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class AcceptInviteUseCase(ICompanyMemberRepository memberRepo, IUserRepository userRepo, IUnitOfWork unitOfWork)
{
    public const string WrongEmailMessage =
        "Este convite foi enviado para outro e-mail. Entre com a conta do e-mail convidado para aceitá-lo.";

    public async Task ExecuteAsync(string token, Guid userId, CancellationToken ct = default)
    {
        var invite = await memberRepo.GetByInviteTokenHashAsync(SecureToken.Hash(token ?? string.Empty), ct)
            ?? throw new NotFoundException("Convite não encontrado.");

        if (invite.Status != MemberStatus.Invited)
            throw new BusinessException("Este convite já foi utilizado.");

        if (invite.InviteExpiresAt < DateTime.UtcNow)
            throw new BusinessException("Este convite expirou.");

        var user = await userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        // The token alone is not enough: a leaked or forwarded link must not let someone else join.
        if (!string.Equals(user.Email, invite.InviteEmail, StringComparison.OrdinalIgnoreCase))
            throw new ForbiddenException(WrongEmailMessage);

        var previousMembership = invite.UserId is null
            ? await memberRepo.GetByUserAndCompanyAsync(userId, invite.CompanyId, ct)
            : null;
        if (previousMembership is { IsActive: true })
            throw new BusinessException("Você já é membro desta empresa.");

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (previousMembership is not null)
                await memberRepo.DeleteAsync(previousMembership, ct);

            invite.UserId = userId;
            invite.Status = MemberStatus.Active;
            invite.JoinedAt = DateTime.UtcNow;
            invite.InviteTokenHash = null;
            invite.InviteExpiresAt = null;
            await memberRepo.UpdateAsync(invite, ct);
            return true;
        }, ct);
    }
}
