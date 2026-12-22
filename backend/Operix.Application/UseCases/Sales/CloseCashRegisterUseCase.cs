using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class CloseCashRegisterUseCase(ICashRegisterRepository cashRegisterRepo, IUnitOfWork unitOfWork)
{
    public async Task<CashRegisterSessionResponse> ExecuteAsync(
        CompanyRequester requester, CloseCashRegisterRequest request, CancellationToken ct = default)
    {
        var sessionId = await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // A second close waits for the first one and then finds no open register.
            var openSessionId = await cashRegisterRepo.LockOpenSessionAsync(requester.CompanyId, ct)
                ?? throw new BusinessException("Não há caixa aberto para fechar.");
            var session = await cashRegisterRepo.GetByIdAsync(openSessionId, requester.CompanyId, ct)
                ?? throw new NotFoundException("Sessão de caixa não encontrada.");

            var closing = session.Close(requester.UserId, request.ClosingAmount, DateTime.UtcNow);
            await cashRegisterRepo.AddMovementAsync(closing, ct);
            return session.Id;
        }, ct);

        var closed = await cashRegisterRepo.GetByIdAsync(sessionId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Sessão de caixa não encontrada.");
        return SaleMapper.ToResponse(closed, requester);
    }
}
