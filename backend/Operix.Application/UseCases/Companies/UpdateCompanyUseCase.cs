using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;

namespace Operix.Application.UseCases.Companies;

public class UpdateCompanyUseCase(ICompanyRepository companyRepo, ICompanyMemberRepository memberRepo)
{
    public async Task<CompanyResponse> ExecuteAsync(Guid userId, Guid companyId, UpdateCompanyRequest request, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByUserAndCompanyAsync(userId, companyId, ct);
        if (member == null || member.Status != MemberStatus.Active)
            throw new ForbiddenException("Você não tem acesso a esta empresa.");

        if (member.Role != CompanyRole.Owner && member.Role != CompanyRole.Partner)
            throw new ForbiddenException("Apenas Proprietário ou Sócio podem editar a empresa.");

        var company = await companyRepo.GetByIdAsync(companyId, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        company.Name = request.Name.Trim();
        company.TradeName = request.TradeName?.Trim();
        company.Document = request.Document?.Trim();
        company.Segment = request.Segment.Trim();
        company.Phone = request.Phone.Trim();
        company.Email = request.Email?.Trim();
        company.LogoUrl = request.LogoUrl;
        if (request.BusinessType.HasValue)
            company.BusinessType = request.BusinessType.Value;
        company.Address = new Address
        {
            ZipCode = request.ZipCode,
            Street = request.Street,
            Number = request.Number,
            Complement = request.Complement,
            Neighborhood = request.Neighborhood,
            City = request.City,
            State = request.State
        };

        await companyRepo.UpdateAsync(company, ct);
        return CreateCompanyUseCase.ToResponse(company);
    }
}
