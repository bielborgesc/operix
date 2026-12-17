using Operix.Application.DTOs.Companies;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;

namespace Operix.Application.UseCases.Companies;

public class UpdateCompanyUseCase(ICompanyRepository companyRepo, ICompanyMemberRepository memberRepo)
{
    private const string LogoPrefix = "data:image/";

    public async Task<CompanyResponse> ExecuteAsync(Guid userId, Guid companyId, UpdateCompanyRequest request, CancellationToken ct = default)
    {
        var member = await memberRepo.GetByUserAndCompanyAsync(userId, companyId, ct);
        if (member is null || !member.IsActive)
            throw new ForbiddenException("Você não tem acesso a esta empresa.");

        if (member.Role != CompanyRole.Owner && member.Role != CompanyRole.Partner)
            throw new ForbiddenException("Apenas Proprietário ou Sócio podem editar a empresa.");

        Validate(request);

        var company = await companyRepo.GetByIdAsync(companyId, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        company.Name = request.Name.Trim();
        company.TradeName = request.TradeName?.Trim();
        company.Document = string.IsNullOrWhiteSpace(request.Document) ? null : request.Document.Trim();
        company.Segment = request.Segment.Trim();
        company.Phone = request.Phone.Trim();
        company.Email = string.IsNullOrWhiteSpace(request.Email) ? null : EmailNormalizer.Normalize(request.Email);
        company.LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl;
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

    private static void Validate(UpdateCompanyRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome da empresa é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Segment))
            throw new BusinessException("Segmento é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new BusinessException("Telefone é obrigatório.");
        if (!string.IsNullOrWhiteSpace(request.Document)
            && !DocumentValidator.IsValidCnpj(request.Document)
            && !DocumentValidator.IsValidCpf(request.Document))
            throw new BusinessException("CPF ou CNPJ inválido.");
        // The logo is stored inline as an image data URL; anything else (like a remote URL) is rejected.
        if (!string.IsNullOrWhiteSpace(request.LogoUrl) && !request.LogoUrl.StartsWith(LogoPrefix, StringComparison.Ordinal))
            throw new BusinessException("Logo deve ser uma imagem.");
    }
}
