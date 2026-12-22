using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class OpenCashRegisterUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterSessionResponse> ExecuteAsync(
        CompanyRequester requester, OpenCashRegisterRequest request, CancellationToken ct = default)
    {
        // RN-PDV-002. The repository repeats the check with a unique index for simultaneous openings.
        if (await cashRegisterRepo.GetOpenSessionAsync(requester.CompanyId, ct) is not null)
            throw new ConflictException(CashRegisterSession.AlreadyOpenMessage);

        var session = CashRegisterSession.Open(requester.CompanyId, requester.UserId, request.OpeningAmount, DateTime.UtcNow);
        await cashRegisterRepo.AddSessionAsync(session, ct);
        return SaleMapper.ToResponse(session, requester);
    }
}
