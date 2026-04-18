using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Companies;

public class GetCompaniesUseCase(ICompanyRepository companyRepo, ICompanyMemberRepository memberRepo)
{
    public async Task<List<CompanyResponse>> ExecuteAsync(Guid userId, CancellationToken ct = default)
    {
        var companies = await companyRepo.GetByUserIdAsync(userId, ct);
        return companies.Select(CreateCompanyUseCase.ToResponse).ToList();
    }
}
