using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class CloseCashRegisterUseCase(ICashRegisterRepository cashRegisterRepo)
{
    public async Task<CashRegisterSessionResponse> ExecuteAsync(
        Guid companyId, Guid userId, CloseCashRegisterRequest request, CancellationToken ct = default)
    {
        var session = await cashRegisterRepo.GetOpenSessionAsync(companyId, ct)
            ?? throw new BusinessException("Não há caixa aberto para fechar.");

        session.Status = CashRegisterStatus.Closed;
        session.ClosingAmount = request.ClosingAmount;
        session.ClosedAt = DateTime.UtcNow;
        session.ClosedByUserId = userId;

        var closingMovement = new CashRegisterMovement
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            CreatedByUserId = userId,
            Type = CashRegisterMovementType.Closing,
            Amount = request.ClosingAmount,
            Notes = "Fechamento de caixa",
            CreatedAt = DateTime.UtcNow
        };

        await cashRegisterRepo.AddMovementAsync(closingMovement, ct);
        await cashRegisterRepo.UpdateSessionAsync(session, ct);

        // Reload to get all movements
        var fullSession = await cashRegisterRepo.GetByIdAsync(session.Id, companyId, ct) ?? session;

        return MapToResponse(fullSession);
    }

    internal static CashRegisterSessionResponse MapToResponse(CashRegisterSession session) => new()
    {
        Id = session.Id,
        CompanyId = session.CompanyId,
        OpenedByUserId = session.OpenedByUserId,
        ClosedByUserId = session.ClosedByUserId,
        OpeningAmount = session.OpeningAmount,
        ClosingAmount = session.ClosingAmount,
        Status = session.Status.ToString(),
        OpenedAt = session.OpenedAt,
        ClosedAt = session.ClosedAt,
        Movements = session.Movements.Select(m => new CashRegisterMovementResponse
        {
            Id = m.Id,
            Type = m.Type.ToString(),
            Amount = m.Amount,
            Notes = m.Notes,
            CreatedAt = m.CreatedAt
        }).ToList(),
        TotalSales = session.Sales.Where(s => s.Status == SaleStatus.Completed).Sum(s => s.TotalAmount),
        SaleCount = session.Sales.Count(s => s.Status == SaleStatus.Completed)
    };
}
