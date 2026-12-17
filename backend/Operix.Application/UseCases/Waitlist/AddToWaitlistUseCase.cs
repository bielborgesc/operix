using Operix.Application.DTOs.Waitlist;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using WaitlistEntity = Operix.Domain.Entities.Waitlist;

namespace Operix.Application.UseCases.Waitlist;

public class AddToWaitlistUseCase(IWaitlistRepository waitlistRepo)
{
    public async Task ExecuteAsync(Guid companyId, AddToWaitlistRequest request, CancellationToken ct = default)
    {
        await waitlistRepo.AddAsync(new WaitlistEntity
        {
            Id = Guid.NewGuid(),
            Email = EmailNormalizer.Normalize(request.Email),
            CompanyId = companyId,
            CreatedAt = DateTime.UtcNow,
        }, ct);
    }
}
