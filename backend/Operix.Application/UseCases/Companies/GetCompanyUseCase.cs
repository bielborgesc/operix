using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Companies;

public class GetCompanyUseCase(ICompanyRepository companyRepo, ICompanyMemberRepository memberRepo)
{
    public async Task<CompanyResponse> ExecuteAsync(Guid userId, Guid companyId, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByUserAndCompanyAsync(userId, companyId, ct);
        if (member == null || member.Status != Domain.Enums.MemberStatus.Active)
            throw new ForbiddenException("Você não tem acesso a esta empresa.");

        var company = await companyRepo.GetByIdAsync(companyId, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        return CreateCompanyUseCase.ToResponse(company);
    }
}
