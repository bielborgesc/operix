using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Sales;

public class GetCurrentSessionUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterSessionResponse?> ExecuteAsync(Guid companyId, CancellationToken ct = default)
    {
        var session = await cashRegisterRepo.GetOpenSessionAsync(companyId, ct);
        return session is null ? null : SaleMapper.ToResponse(session);
    }
}
