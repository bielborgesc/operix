using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Companies;

public class GetCompaniesUseCase(ICompanyRepository companyRepo)
{
    public async Task<List<UserCompanyResponse>> ExecuteAsync(Guid userId, CancellationToken ct = default)
    {
        var memberships = await companyRepo.GetByUserIdAsync(userId, ct);
        return memberships.Select(m => new UserCompanyResponse(
            CreateCompanyUseCase.ToResponse(m.Company),
            m.Role.ToString())).ToList();
    }
}
