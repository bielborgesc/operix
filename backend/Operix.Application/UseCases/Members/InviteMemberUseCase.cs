using Operix.Application.DTOs.Members;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class InviteMemberUseCase(
    ICompanyMemberRepository memberRepo,
    IUserRepository userRepo,
    IEmailService emailService)
{
    public async Task ExecuteAsync(Guid requesterId, Guid companyId, InviteMemberRequest request, string baseUrl, CancellationToken ct = default)
    {
        var requester = await memberRepo.GetByUserAndCompanyAsync(requesterId, companyId, ct);
        if (requester == null || requester.Status != MemberStatus.Active || requester.Role != CompanyRole.Owner)
            throw new ForbiddenException("Apenas o Proprietário pode convidar membros.");

        var inviteToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
        var email = request.Email.Trim().ToLowerInvariant();

        var existingUser = await userRepo.GetByEmailAsync(email, ct);

        var existingMember = existingUser != null
            ? await memberRepo.GetByUserAndCompanyAsync(existingUser.Id, companyId, ct)
            : null;

        if (existingMember != null && existingMember.Status == MemberStatus.Active)
            throw new BusinessException("Este usuário já é membro da empresa.");

        if (existingMember != null && existingMember.Status == MemberStatus.Invited)
        {
            existingMember.InviteToken = inviteToken;
            existingMember.InviteExpiresAt = DateTime.UtcNow.AddHours(72);
            existingMember.Role = request.Role;
            await memberRepo.UpdateAsync(existingMember, ct);
        }
        else
        {
            var member = new CompanyMember
            {
                Id = Guid.NewGuid(),
                UserId = existingUser?.Id ?? Guid.Empty,
                CompanyId = companyId,
                Role = request.Role,
                Status = MemberStatus.Invited,
                InviteToken = inviteToken,
                InviteExpiresAt = DateTime.UtcNow.AddHours(72),
                CreatedAt = DateTime.UtcNow
            };

            if (existingUser != null)
                member.UserId = existingUser.Id;

            await memberRepo.AddAsync(member, ct);
        }

        var inviteLink = $"{baseUrl}/invite?token={inviteToken}";
        await emailService.SendInviteEmailAsync(email, inviteLink, string.Empty, ct);
    }
}
