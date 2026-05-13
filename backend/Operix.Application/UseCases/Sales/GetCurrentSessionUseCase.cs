using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.Sales;

public class GetCurrentSessionUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterSessionResponse?> ExecuteAsync(
        Guid companyId, CancellationToken ct = default)
    {
        var session = await cashRegisterRepo.GetOpenSessionAsync(companyId, ct);
        if (session is null)
            return null;

        return CloseCashRegisterUseCase.MapToResponse(session);
    }
}
