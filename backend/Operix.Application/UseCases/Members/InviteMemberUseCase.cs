using Operix.Application.DTOs.Members;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Members;

public class InviteMemberUseCase(
    ICompanyMemberRepository memberRepo,
    IUserRepository userRepo,
    ICompanyRepository companyRepo,
    IEmailService emailService,
    ILinkBuilder linkBuilder)
{
    public static readonly TimeSpan InviteLifetime = TimeSpan.FromHours(72);

    public async Task ExecuteAsync(Guid requesterId, Guid companyId, InviteMemberRequest request, CancellationToken ct = default)
    {
        var requester = await memberRepo.GetByUserAndCompanyAsync(requesterId, companyId, ct);
        if (requester is null || !requester.IsActive || requester.Role != CompanyRole.Owner)
            throw new ForbiddenException("Apenas o Proprietário pode convidar membros.");

        // Ownership is handed over by changing the role of an existing member, never through an e-mail link.
        if (request.Role == CompanyRole.Owner)
            throw new BusinessException("Não é possível convidar como Proprietário. Convide com outro papel e altere depois.");

        var company = await companyRepo.GetByIdAsync(companyId, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        var email = EmailNormalizer.Normalize(request.Email);
        var member = await FindExistingMemberAsync(companyId, email, ct);
        if (member is { IsActive: true })
            throw new BusinessException("Este usuário já é membro da empresa.");

        var rawToken = SecureToken.Generate();
        var now = DateTime.UtcNow;
        var isNew = member is null;
        member ??= new CompanyMember { Id = Guid.NewGuid(), CompanyId = companyId, CreatedAt = now };

        member.Role = request.Role;
        member.Status = MemberStatus.Invited;
        member.InviteEmail = email;
        member.InviteTokenHash = SecureToken.Hash(rawToken);
        member.InviteExpiresAt = now.Add(InviteLifetime);

        if (isNew)
            await memberRepo.AddAsync(member, ct);
        else
            await memberRepo.UpdateAsync(member, ct);

        await emailService.SendInviteEmailAsync(email, linkBuilder.InviteLink(rawToken), company.Name, ct);
    }

    /// <summary>
    /// Reuses the row of a previous membership or invite, so inviting a removed member
    /// or re-sending an invite does not hit the unique (user, company) index.
    /// </summary>
    private async Task<CompanyMember?> FindExistingMemberAsync(Guid companyId, string email, CancellationToken ct)
    {
        var user = await userRepo.GetByEmailAsync(email, ct);
        if (user is not null)
        {
            var membership = await memberRepo.GetByUserAndCompanyAsync(user.Id, companyId, ct);
            if (membership is not null)
                return membership;
        }

        return await memberRepo.GetPendingInviteByEmailAsync(companyId, email, ct);
    }
}
