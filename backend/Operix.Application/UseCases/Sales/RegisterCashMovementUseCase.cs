using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class RegisterCashMovementUseCase(ICashRegisterRepository cashRegisterRepo, IUnitOfWork unitOfWork)
{
    public async Task<CashRegisterMovementResponse> ExecuteAsync(
        CompanyRequester requester, Guid sessionId, CashRegisterMovementRequest request, CancellationToken ct = default)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // With the register locked, the balance checked for a withdrawal cannot change
            // before the withdrawal is saved (two withdrawals cannot both use the same cash).
            var openSessionId = await cashRegisterRepo.LockOpenSessionAsync(requester.CompanyId, ct);
            var session = await cashRegisterRepo.GetByIdAsync(sessionId, requester.CompanyId, ct)
                ?? throw new NotFoundException("Sessão de caixa não encontrada.");
            if (openSessionId != session.Id)
                throw new BusinessException("Somente é possível registrar movimentações em um caixa aberto.");

            var movement = session.RegisterMovement(request.Type, request.Amount, request.Notes, requester.UserId, DateTime.UtcNow);
            await cashRegisterRepo.AddMovementAsync(movement, ct);
            return SaleMapper.ToResponse(movement);
        }, ct);
    }
}
