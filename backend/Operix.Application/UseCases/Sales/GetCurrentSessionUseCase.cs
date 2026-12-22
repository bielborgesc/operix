using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Sales;

public class GetCurrentSessionUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterSessionResponse?> ExecuteAsync(CompanyRequester requester, CancellationToken ct = default)
    {
        var session = await cashRegisterRepo.GetOpenSessionAsync(requester.CompanyId, ct);
        return session is null ? null : SaleMapper.ToResponse(session, requester);
    }
}
