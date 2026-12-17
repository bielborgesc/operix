using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Companies;

public class CreateCompanyUseCase(
    ICompanyRepository companyRepo,
    ICompanyMemberRepository memberRepo,
    IUserRepository userRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<CompanyResponse> ExecuteAsync(Guid userId, CreateCompanyRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome da empresa é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Segment))
            throw new BusinessException("Segmento é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new BusinessException("Telefone é obrigatório.");

        _ = await userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        var now = DateTime.UtcNow;
        var company = new Company
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Segment = request.Segment.Trim(),
            Phone = request.Phone.Trim(),
            BusinessType = request.BusinessType,
            CreatedAt = now
        };

        return await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await companyRepo.AddAsync(company, ct);
            await memberRepo.AddAsync(new CompanyMember
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CompanyId = company.Id,
                Role = CompanyRole.Owner,
                Status = MemberStatus.Active,
                JoinedAt = now,
                CreatedAt = now
            }, ct);
            return ToResponse(company);
        }, ct);
    }

    internal static CompanyResponse ToResponse(Company c) => new(
        c.Id, c.Name, c.TradeName, c.Document, c.Segment, c.Phone, c.Email, c.LogoUrl,
        c.Address is null ? null : new AddressDto(c.Address.ZipCode, c.Address.Street, c.Address.Number,
            c.Address.Complement, c.Address.Neighborhood, c.Address.City, c.Address.State),
        c.BusinessType, c.CreatedAt);
}
