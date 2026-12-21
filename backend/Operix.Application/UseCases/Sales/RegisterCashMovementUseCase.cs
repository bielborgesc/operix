using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class RegisterCashMovementUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterMovementResponse> ExecuteAsync(
        Guid companyId, Guid userId, Guid sessionId,
        CashRegisterMovementRequest request, CancellationToken ct = default)
    {
        if (!Enum.TryParse<CashRegisterMovementType>(request.Type, true, out var movementType)
            || (movementType != CashRegisterMovementType.Withdrawal && movementType != CashRegisterMovementType.Deposit))
            throw new BusinessException("Tipo de movimentação inválido. Use 'Withdrawal' ou 'Deposit'.");

        if (request.Amount <= 0)
            throw new BusinessException("O valor deve ser maior que zero.");

        var session = await cashRegisterRepo.GetByIdAsync(sessionId, companyId, ct)
            ?? throw new NotFoundException("Sessão de caixa não encontrada.");

        if (session.Status != CashRegisterStatus.Open)
            throw new BusinessException("Somente é possível registrar movimentações em um caixa aberto.");

        if (movementType == CashRegisterMovementType.Withdrawal)
        {
            // Calculate current cash balance
            var cashSales = session.Sales
                .Where(s => s.Status == SaleStatus.Completed)
                .SelectMany(s => s.Payments)
                .Where(p => p.Method == PaymentMethod.Cash)
                .Sum(p => p.Amount);

            var deposits = session.Movements
                .Where(m => m.Type == CashRegisterMovementType.Deposit)
                .Sum(m => m.Amount);

            var withdrawals = session.Movements
                .Where(m => m.Type == CashRegisterMovementType.Withdrawal)
                .Sum(m => m.Amount);

            var currentBalance = session.OpeningAmount + cashSales + deposits - withdrawals;

            if (request.Amount > currentBalance)
                throw new BusinessException($"Saldo insuficiente em caixa. Saldo atual: R$ {currentBalance:F2}.");
        }

        var movement = new CashRegisterMovement
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            CreatedByUserId = userId,
            Type = movementType,
            Amount = request.Amount,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };

        await cashRegisterRepo.AddMovementAsync(movement, ct);

        return new CashRegisterMovementResponse
        {
            Id = movement.Id,
            Type = movement.Type.ToString(),
            Amount = movement.Amount,
            Notes = movement.Notes,
            CreatedAt = movement.CreatedAt
        };
    }
}
