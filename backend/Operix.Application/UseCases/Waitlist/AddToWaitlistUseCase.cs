using Operix.Application.DTOs.Waitlist;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;
using WaitlistEntity = Operix.Domain.Entities.Waitlist;

namespace Operix.Application.UseCases.Waitlist;

public class AddToWaitlistUseCase(IWaitlistRepository waitlistRepo, ICompanyRepository companyRepo)
{
    public async Task ExecuteAsync(Guid companyId, AddToWaitlistRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new BusinessException("E-mail é obrigatório.");

        var company = await companyRepo.GetByIdAsync(companyId, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        await waitlistRepo.AddAsync(new WaitlistEntity
        {
            Id = Guid.NewGuid(),
            Email = request.Email.Trim().ToLowerInvariant(),
            CompanyId = companyId,
            CreatedAt = DateTime.UtcNow,
        }, ct);
    }
}
